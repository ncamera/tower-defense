using System.Numerics;

namespace Defense;

public enum Stage { Day, Night, Won, Lost }
public enum Gear { Empty, Repeater, Lance, Flame, Mill }
public readonly record struct Volley(int Pad, Vector2 From, Vector2 To, Gear Kind, bool Bounce = false);

public sealed class Grunt
{
    public Vector2 Position { get; internal set; }
    public bool Heavy { get; internal init; }
    public int HitTicks { get; internal set; }
    public int BurnTicks { get; internal set; }
    internal int BurnPulse;
    internal int Killer;
    internal float Health;
    internal float Speed;
    internal float Lane;
}

public sealed partial class Siege
{
    public const int MaxHp = 45, StrikeDelay = 420, Income = 110, MillBonus = 45;
    public const float SweepAngle = .35f, StrikeRadius = 2.65f;
    public const float DangerLine = 7;
    private const float Entry = -13, Gate = 12;
    private const int FirstCount = 260, SecondCount = 600, FinalCount = 1100, StartingGold = 180;

    public static float Center(float x) => -1.15f * MathF.Sin(x * .33f);

    public static float Width(float x)
    {
        float t = Math.Min(1, MathF.Abs(x) / 7);
        return 1.25f + 1.7f * t * t * (3 - 2 * t);
    }

    public static readonly Vector2[] Pads = Enumerable.Range(0, 10).Select(i =>
    {
        float x = (i % 5 - 2) * 4.5f;
        return new Vector2(x, Center(x) + (i < 5 ? -1 : 1) * (Width(x) + 1.35f));
    }).ToArray();

    private readonly record struct Weapon(int Cost, float Range, float Radius, int Interval, float Damage);
    private static Weapon Stats(Gear gear) => gear switch
    {
        Gear.Repeater => new(50, 9, .29f, 6, 12),
        Gear.Lance => new(80, 15, .43f, 46, 18),
        Gear.Flame => new(65, 6, .88f, 15, 5),
        Gear.Mill => new(50, 0, 0, 0, 0),
        _ => default
    };
    public static int Cost(Gear kind) => Stats(kind).Cost;
    public static float Range(Gear kind) => Stats(kind).Range;
    public static float Radius(Gear kind) => Stats(kind).Radius;

    public Stage Phase { get; private set; } = Stage.Day;
    public int Night { get; private set; } = 1;
    public int Gold { get; private set; }
    public int Hp { get; private set; } = MaxHp;
    public int Kills { get; private set; }
    public int Escaped { get; private set; }
    public int Tick { get; private set; }
    public int Spawned { get; private set; }
    public int Count => Night switch { 1 => FirstCount, 2 => SecondCount, _ => FinalCount };
    public int StrikeLeft { get; private set; }
    public int StrikeTicks => StrikeDelay - (Has(12) ? 60 : 0) - (Proof == 3 ? 180 : 0);
    public int Reward => (Kills + 74) / 75 + (Phase != Stage.Won ? 0 :
        (Escaped == 0 ? 6 : 3) + PrintTree.WinBonus(Edition));
    public int Edition { get; }
    public int Plates { get; }
    public int Proof { get; private set; }
    public int GateDanger
    {
        get
        {
            int damage = 0;
            foreach (var unit in Horde)
                if (unit.Health > 0 && unit.Position.X >= DangerLine) damage += BreachDamage(unit);
            return damage;
        }
    }
    public int[] KillCounts { get; } = new int[5];
    public List<Vector2> Bursts { get; } = new(16);
    // One representative burn or splash death per step. A manual stamp's
    // delayed cleanup must never be mistaken for a second impact.
    public Vector2? IndirectDeath { get; private set; }
    public Vector2? SealEcho { get; private set; }
    public Vector2 Rider { get; private set; } = new(8, 0);
    public Gear[] Buildings { get; } = new Gear[Pads.Length];
    public float[] Aim { get; } = new float[Pads.Length];
    public bool[] Sweep { get; } = new bool[Pads.Length];
    public List<Grunt> Horde { get; } = new(FinalCount);
    public List<Volley> Shots { get; } = new(Pads.Length + 1);
    public List<Vector2> Deaths { get; } = new(128);

    // A successful manual strike can arrive between ticks. Each operation owns
    // its own contact batch. Presentation consumes it before the next operation.
    public enum Source { Type, Shears, Wax, Seal, Rider }
    public readonly record struct Contact(Vector2 Position, Vector2 Approach, Source Tool, bool Heavy, bool Lethal);
    public const int ContactLimit = 80;
    public List<Contact> Contacts { get; } = new(ContactLimit);

    private readonly int[] _ready = new int[Pads.Length];
    private readonly int[] _shots = new int[Pads.Length], _repeat = new int[Pads.Length];
    private readonly float[] _repeatAngle = new float[Pads.Length];
    private int _nextArrow, _echo;
    private Vector2 _stamp;
    private bool Has(int node) => (Plates & (1 << node)) != 0;

    public Siege(int plates = 0, int edition = 1)
    {
        if (!PrintTree.Valid(plates)) throw new ArgumentOutOfRangeException(nameof(plates));
        if (edition is < 1 or > PrintTree.MaxEdition) throw new ArgumentOutOfRangeException(nameof(edition));
        Plates = plates;
        Edition = edition;
        Gold = StartingGold;
    }

    public bool SetProof(int proof)
    {
        if (Phase != Stage.Day || Night == 1 || (uint)proof >= PrintTree.ProofNames.Length) return false;
        Proof = proof;
        return true;
    }

    public bool Build(int pad, Gear kind, float angle, bool sweep)
    {
        if (Phase != Stage.Day || (uint)pad >= Pads.Length || !float.IsFinite(angle) || Cost(kind) == 0)
            return false;
        if (Buildings[pad] == Gear.Empty)
        {
            if (Gold < Cost(kind)) return false;
            Gold -= Cost(kind);
        }
        else if (Buildings[pad] != kind) return false;
        Buildings[pad] = kind;
        Aim[pad] = angle;
        Sweep[pad] = sweep && kind != Gear.Mill;
        return true;
    }

    public bool Sell(int pad)
    {
        if (Phase != Stage.Day || (uint)pad >= Pads.Length || Buildings[pad] == Gear.Empty) return false;
        Gold += Cost(Buildings[pad]);
        Buildings[pad] = Gear.Empty;
        Aim[pad] = 0;
        Sweep[pad] = false;
        return true;
    }

    public bool StartNight()
    {
        if (Phase != Stage.Day) return false;
        Phase = Stage.Night;
        Tick = Spawned = StrikeLeft = _nextArrow = _echo = 0;
        Contacts.Clear();
        Shots.Clear();
        Deaths.Clear();
        IndirectDeath = null;
        Bursts.Clear();
        SealEcho = null;
        Array.Clear(_ready);
        Array.Clear(_repeat);
        Array.Clear(_shots);
        return true;
    }

    public float Facing(int pad) => Aim[pad] +
        (Sweep[pad] && Phase == Stage.Night ? SweepAngle * MathF.Sin(Tick * .043f) : 0);

    private static int BreachDamage(Grunt unit) => unit.Heavy ? 3 : 1;

    public int HeaviesAt(Vector2 position)
    {
        int count = 0;
        foreach (var unit in Horde)
            if (unit.Heavy && unit.Health > 0 && Vector2.DistanceSquared(unit.Position, position) <= StrikeRadius * StrikeRadius)
                count++;
        return count;
    }

    public int BonusTicks(int heavyCount) => Math.Clamp(heavyCount, 0, 2) * (Has(14) ? 60 : 30);

    public bool Strike(Vector2 position)
    {
        if (Phase != Stage.Night || StrikeLeft > 0 || !float.IsFinite(position.LengthSquared())) return false;
        StrikeLeft = StrikeTicks - BonusTicks(HeaviesAt(position));
        Contacts.Clear();
        _stamp = position;
        if (Has(15)) _echo = Tick + 36;
        Stamp(position);
        return true;
    }

    private void Stamp(Vector2 position)
    {
        foreach (var unit in Horde)
        {
            var delta = unit.Position - position;
            if (delta.LengthSquared() > StrikeRadius * StrikeRadius) continue;
            Hit(unit, Has(13) ? 105 : 55, Source.Seal, delta);
            if (unit.Health > 0)
            {
                float x = Math.Max(Entry, unit.Position.X - 1.75f);
                unit.Position = OnRoad(x, unit.Position.Y + .4f * delta.Y);
            }
        }
    }

    public void Step(Vector2 move)
    {
        Contacts.Clear();
        if (Phase != Stage.Night) return;
        Tick++;
        Shots.Clear();
        Deaths.Clear();
        IndirectDeath = null;
        Bursts.Clear();
        SealEcho = null;
        if (StrikeLeft > 0) StrikeLeft--;
        Spawn();
        Advance();
        if (_echo == Tick)
        {
            Stamp(_stamp);
            SealEcho = _stamp;
        }
        FireRider(move);
        for (int pad = 0; pad < Buildings.Length; pad++)
        {
            if (_repeat[pad] == Tick) FireTower(pad, true);
            if (Tick >= _ready[pad] && Range(Buildings[pad]) > 0) FireTower(pad);
        }

        // A stable compaction keeps deterministic spawn order even after a large blast.
        int alive = 0;
        for (int i = 0; i < Horde.Count; i++)
        {
            Grunt unit = Horde[i];
            if (unit.Health <= 0)
            {
                Deaths.Add(unit.Position);
                KillCounts[unit.Killer]++;
                Kills++;
            }
            else if (unit.Position.X >= Gate)
            {
                Escaped++;
                Hp = Math.Max(0, Hp - BreachDamage(unit));
            }
            else Horde[alive++] = unit;
        }
        Horde.RemoveRange(alive, Horde.Count - alive);
        if (Hp == 0) Phase = Stage.Lost;
        else if (Spawned == Count && alive == 0)
        {
            if (Night == 3) Phase = Stage.Won;
            else
            {
                Gold += Income + Buildings.Count(kind => kind == Gear.Mill) * MillBonus;
                Night++;
                Proof = 0;
                Spawned = 0;
                Phase = Stage.Day;
            }
        }
    }

    private void Spawn()
    {
        // Two-second pulses with a short lull at the tail of each pack.
        int duration = Night switch { 1 => 1200, 2 => 1440, _ => 1800 };
        int progress = Tick / 120 * 120 + Math.Min(120, Tick % 120 * 3 / 2);
        int target = Math.Min(Count, progress * Count / duration);
        while (Spawned < target)
        {
            int n = ++Spawned;
            bool heavy = n % (20 - Night * 3) == 0;
            float lane = ((n * 137 % 223) / 111f - 1) * .93f;
            Horde.Add(new Grunt
            {
                Heavy = heavy, Lane = lane,
                Health = (heavy ? 40 + Night * 14 : 8 + Night * 2) * (100 + PrintTree.HealthBonus(Edition)) / 100f,
                Speed = (2.3f + .15f * Night + .045f * (n % 8)) * (heavy ? .78f : 1),
                Position = new Vector2(Entry, Center(Entry) + lane * Width(Entry))
            });
        }
    }

    // Half-unit spatial buckets restrict crowd collisions to immediate neighbors.
    // One forward pass lets the front rank hold back the pack at the bottleneck.
    private const int Columns = 56;
    private readonly int[] _heads = new int[Columns * 24], _links = new int[FinalCount];

    private static Vector2 OnRoad(float x, float y)
    {
        float center = Center(x), width = Width(x);
        return new(x, Math.Clamp(y, center - width, center + width));
    }

    private void Advance()
    {
        Array.Fill(_heads, -1);
        for (int i = 0; i < Horde.Count; i++)
        {
            Grunt unit = Horde[i];
            if (unit.Health <= 0) continue;
            if (unit.HitTicks > 0) unit.HitTicks--;
            if (unit.BurnTicks > 0)
            {
                unit.BurnTicks--;
                if (--unit.BurnPulse == 0)
                {
                    unit.BurnPulse = 15;
                    Hit(unit, Has(10) ? 4 : 2, Source.Wax);
                    if (unit.Health <= 0) continue;
                }
            }
            Vector2 p = unit.Position;
            float x = p.X + unit.Speed / 60 * (unit.BurnTicks > 0 && Has(9) ? .75f : 1);
            float desiredY = Center(x) + Width(x) * unit.Lane;
            float y = p.Y + .07f * (desiredY - p.Y);
            int cell = (int)((x + 14) * 2) + Columns * (int)((y + 6) * 2);
            Vector2 push = default;
            for (int row = cell - Columns; row <= cell + Columns; row += Columns)
            for (int k = row - 1; k <= row + 1; k++)
            for (int j = _heads[k]; j >= 0; j = _links[j])
            {
                Grunt other = Horde[j];
                var diff = new Vector2(x, y) - other.Position;
                float gap = unit.Heavy || other.Heavy ? .42f : .32f;
                float d2 = diff.LengthSquared();
                if (d2 >= gap * gap || d2 < .000001f) continue;
                push += diff * (gap / MathF.Sqrt(d2) - 1) * .65f;
            }
            // Soft compression ensures a crowded lane still advances.
            x = Math.Max(Entry, x + Math.Clamp(push.X, -.033f, .01f));
            y += Math.Clamp(push.Y, -.06f, .06f);
            unit.Position = OnRoad(x, y);
            _links[i] = _heads[cell];
            _heads[cell] = i;
        }
    }

    private void Hit(Grunt unit, float damage, Source source, Vector2? approach = null)
    {
        if (unit.Health <= 0) return;
        unit.Health -= damage * (Proof == 2 && unit.Heavy ? 1.75f : 1);
        if (unit.Health <= 0)
        {
            unit.Killer = (int)source;
            if (approach == null) IndirectDeath ??= unit.Position;
        }
        unit.HitTicks = 5;
        // Burn ticks and area splash already have separate cues. Reserve the
        // tail of dense volleys for armored targets and sample before knockback.
        if (approach is Vector2 direction && Contacts.Count < (unit.Heavy ? ContactLimit : ContactLimit - 12))
            Contacts.Add(new(unit.Position, direction, source, unit.Heavy, unit.Health <= 0));
    }

    private void FireRider(Vector2 move)
    {
        if (move.LengthSquared() > 0)
            Rider = Vector2.Clamp(Rider + Vector2.Normalize(move) * .105f, new(-12, -5.8f), new(12, 5.8f));
        if (Tick < _nextArrow) return;
        Grunt? target = null;
        foreach (var unit in Horde)
            if (unit.Health > 0 && (target == null || unit.Position.X > target.Position.X)
                && Vector2.DistanceSquared(unit.Position, Rider) <= 4.5f * 4.5f) target = unit;
        if (target == null) return;
        Hit(target, 14, Source.Rider, target.Position - Rider);
        Shots.Add(new(-1, Rider, target.Position, Gear.Repeater));
        _nextArrow = Tick + 13;
    }

    private void FireTower(int pad, bool repeat = false)
    {
        Gear gear = Buildings[pad];
        Weapon weapon = Stats(gear);
        float angle = repeat ? _repeatAngle[pad] : Facing(pad);
        Vector2 from = Pads[pad], dir = new(MathF.Cos(angle), MathF.Sin(angle));
        float length = weapon.Range;
        Grunt? target = null;
        foreach (var unit in Horde)
        {
            if (unit.Health <= 0) continue;
            var delta = unit.Position - from;
            float along = Vector2.Dot(delta, dir);
            if (along <= 0 || along > length || Math.Abs(delta.X * dir.Y - delta.Y * dir.X) > weapon.Radius) continue;
            target = unit;
            if (gear == Gear.Repeater) length = along;
            else if (gear == Gear.Lance)
            {
                Hit(unit, weapon.Damage + (Has(4) ? 6 : 0), Source.Shears, dir);
                if (unit.BurnTicks > 0)
                {
                    unit.BurnTicks = 0;
                    Burst(unit.Position, Source.Shears);
                }
                if (unit.Heavy && unit.Health > 0)
                    unit.Position = OnRoad(Math.Max(Entry, unit.Position.X - (Has(5) ? 1f : .5f)), unit.Position.Y);
            }
            else
            {
                Hit(unit, weapon.Damage, Source.Wax, dir);
                if (unit.BurnTicks == 0) unit.BurnPulse = 15;
                unit.BurnTicks = Has(8) ? 90 : 60;
            }
        }
        if (target == null && !repeat) return;
        Shots.Add(new(pad, from, gear == Gear.Repeater ? target!.Position : from + length * dir, gear));
        if (repeat) return;

        int sequence = ++_shots[pad];
        if (gear == Gear.Repeater)
            TypeHit(pad, target!, weapon.Damage + (Has(0) ? 4 : 0), sequence);
        else if (gear == Gear.Lance && (Has(7) || (Has(6) && sequence % 3 == 0)))
        {
            _repeat[pad] = Tick + 12;
            _repeatAngle[pad] = angle;
        }
        else if (gear == Gear.Flame && Has(11) && sequence % 3 == 0)
            Burst(target!.Position, Source.Wax);
        _ready[pad] = Tick + (Proof == 1 ? (int)MathF.Round(weapon.Interval * .8f) : weapon.Interval);
    }

    private void TypeHit(int pad, Grunt target, float damage, int sequence)
    {
        int jumps = sequence % (Has(1) ? 3 : 5) == 0 ? Has(3) ? 3 : 1 : 0;
        Span<int> visited = stackalloc int[3];
        Grunt first = target;
        Vector2 from = Pads[pad];
        for (int i = 0; ; i++)
        {
            Hit(target, target.Heavy && Has(2) ? damage * 2 : damage, Source.Type, target.Position - from);
            if (i == jumps) break;
            int nearest = -1;
            float range = 1.4f * 1.4f;
            for (int n = 0; n < Horde.Count; n++)
            {
                var candidate = Horde[n];
                if (candidate == first || candidate.Health <= 0 || visited[..i].Contains(n)) continue;
                float d = Vector2.DistanceSquared(target.Position, candidate.Position);
                if (d > range) continue;
                nearest = n;
                range = d;
            }
            if (nearest < 0) break;
            visited[i] = nearest;
            Shots.Add(new(pad, target.Position, Horde[nearest].Position, Gear.Repeater, true));
            from = target.Position;
            target = Horde[nearest];
        }
    }

    // A splash never procs a second splash, even if it hits a burning neighbor.
    private void Burst(Vector2 position, Source source)
    {
        Bursts.Add(position);
        foreach (var unit in Horde)
            if (Vector2.DistanceSquared(position, unit.Position) <= 1.1f * 1.1f)
                Hit(unit, 12, source);
    }
}
