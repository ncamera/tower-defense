using System.Numerics;
using System.Text.Json;
using Defense;

internal static class SiegeChecks
{
    private static void Check(bool passed, string message)
    {
        if (!passed) throw new InvalidOperationException($"Siege failed: {message}");
    }

    public static void Run()
    {
        Workshop();
        Checkpoints();
        AimedSeal();
        WeaponContacts();
        var day = new Siege();
        day.Step(Vector2.One);
        Check(day.Tick == 0 && day.Phase == Stage.Day && !day.Strike(default), "day is safe");
        Check(!day.Build(-1, Gear.Mill, 0, false) && !day.Build(0, Gear.Empty, 0, false), "invalid sites");
        Check(day.Build(0, Gear.Lance, 0, true) && day.Build(0, Gear.Lance, 1, false)
            && day.Gold == 100 && day.Aim[0] == 1 && !day.Sweep[0], "free re-aim");
        Check(!day.Build(0, Gear.Mill, 1, false) && day.Build(1, Gear.Lance, 0, true)
            && !day.Build(2, Gear.Mill, 0, false) && day.Gold == 20, "no overwrite or overdraft");
        Check(day.Sell(0) && !day.Sell(0) && day.Gold == 100, "single refund");
        Check(day.StartNight() && !day.StartNight() && !day.Sell(1)
            && !day.Build(0, Gear.Mill, 0, false), "night locks the layout");
        Vector2 start = day.Rider;
        day.Step(new(-1, -1));
        Check(MathF.Abs(Vector2.Distance(day.Rider, start) - .105f) < .00001f
            && day.Facing(1) != 0, "normalized movement and sweeping gun");

        var strike = new Siege(1 << 12);
        Check(strike.Gold == 180 && strike.StrikeTicks == 360, "workshop cooldown");
        strike.StartNight();
        for (int i = 0; i < 80; i++) strike.Step(default);
        var point = strike.Horde[0].Position;
        int victims = strike.Horde.Count(g => Vector2.Distance(g.Position, point) <= Siege.StrikeRadius);
        int bonus = strike.BonusTicks(strike.HeaviesAt(point));
        Check(strike.Strike(point) && !strike.Strike(point) && strike.StrikeLeft == strike.StrikeTicks - bonus,
            "strike cooldown matches forecast");
        strike.Step(default);
        Check(victims > 1 && strike.Kills == victims && strike.Deaths.Count == victims, "blast radius");
        for (int i = 1; i < strike.StrikeTicks - bonus; i++) strike.Step(default);
        Check(strike.StrikeLeft == 0 && strike.Strike(point), "strike recovery");

        var badAim = new Siege();
        badAim.Build(1, Gear.Repeater, -MathF.PI / 2, false);
        badAim.Build(8, Gear.Lance, MathF.PI / 2, false);
        badAim.StartNight();
        while (badAim.Phase == Stage.Night && badAim.Tick < 3000)
        {
            badAim.Step(default);
            Check(badAim.Shots.All(v => v.Pad == -1), "guns never auto-track out of line");
        }
        Check(badAim.Phase == Stage.Lost && badAim.Hp == 0 && badAim.Kills > 0
            && badAim.Reward > 0, "rider earns Ink on defeat");
        int end = badAim.Tick;
        badAim.Step(default);
        Check(badAim.Tick == end && !badAim.StartNight() && !badAim.Strike(default), "terminal loss");
        var won = Defend();
        Check(won.Phase == Stage.Won && won.Escaped == 0 && won.Kills == 1960
            && won.Reward == 33 && !won.StartNight(), "flawless completion");
        Check(won.Tick == Defend().Tick, "replay");
        Check(Defend(edition: 2).Escaped > 0, "second edition pressures the same defense");
        Check(Defend(0xffff, 4).Phase == Stage.Lost, "final edition pressures even a full passive tree");
        for (int proof = 1; proof <= 3; proof++)
        {
            var hard = Defend(0xffff, 4, proof);
            Check(hard.Phase == Stage.Won && hard.Reward > won.Reward, "active final edition win");
        }
        Console.WriteLine($"Siege checks passed. Three nights, {won.Kills} kills, {won.Reward} Ink.");
    }

    private static void WeaponContacts()
    {
        var cut = new Siege(0xf0);
        cut.Build(2, Gear.Lance, MathF.PI / 2, false);
        cut.StartNight();
        while (cut.Tick < 900 && cut.Shots.Count == 0) cut.Step(default);
        Check(cut.Shots.Count == 1 && cut.Contacts.Count > 0
            && cut.Contacts.All(hit => hit.Tool == Siege.Source.Shears
                && Math.Abs(hit.Position.X) <= Siege.Radius(Gear.Lance)
                && hit.Position != cut.Shots[0].To), "cuts mark victims, not the maximum reach");
        for (int i = 0; i < 12; i++)
        {
            cut.Horde.Clear();
            cut.Step(default);
        }
        Check(cut.Shots.Count == 1 && cut.Contacts.Count == 0, "empty repeat still fires without a hit");

        var wax = new Siege(0,4);
        wax.Build(2, Gear.Flame, MathF.PI / 2, false);
        wax.StartNight();
        while (wax.Tick < 900 && wax.Contacts.Count == 0) wax.Step(default);
        Check(wax.Contacts.Any(hit => hit.Tool == Siege.Source.Wax), "direct wax contact");
        wax.Buildings[2] = Gear.Empty;
        for (int i = 0; i < 15; i++) wax.Step(default);
        Check(wax.Horde.Any(g => g.BurnTicks > 0 && g.HitTicks > 0)
            && wax.Contacts.Count == 0, "ongoing burn does not replay a direct hit");

        var ember = new Siege();
        ember.Build(2, Gear.Flame, MathF.PI / 2, false);
        ember.StartNight();
        while (ember.Tick < 900 && !ember.Horde.Any(g => !g.Heavy && g.BurnTicks > 0)) ember.Step(default);
        var victim = ember.Horde.First(g => !g.Heavy && g.BurnTicks > 0);
        ember.Buildings[2] = Gear.Empty;
        ember.Horde.RemoveAll(g => g != victim);
        for (int i = 0; i < 45; i++) ember.Step(default);
        Check(ember.IndirectDeath == victim.Position && ember.Deaths.Count == 1 && ember.Contacts.Count == 0,
            "isolated lethal burn leaves one indirect impression");
        ember.Step(default);
        Check(ember.IndirectDeath == null, "indirect impression clears on the next step");

        var seal = new Siege(0,4);
        seal.StartNight();
        for (int i = 0; i < 110; i++) seal.Step(default);
        var armored = seal.Horde.First(g => g.Heavy);
        var location = armored.Position;
        Check(seal.Strike(location) && armored.Position.X < location.X
            && seal.Contacts.Any(hit => hit.Heavy && !hit.Lethal && hit.Position == location
                && hit.Tool == Siege.Source.Seal), "strike before knockback");
        int contacts = seal.Contacts.Count;
        Check(!seal.Strike(default) && seal.Contacts.Count == contacts, "rejected click preserves pending marks");
        seal.Step(default);
        Check(seal.Contacts.Count == 0, "manual strike consumed once");

        // Stress only the event budget with coincident victims. Every victim
        // still receives damage when the presentation buffer is full.
        var crowd = new Siege();
        crowd.StartNight();
        for (int i = 0; i < Siege.ContactLimit + 10; i++)
        {
            var wave = new Siege();
            wave.StartNight();
            while (wave.Horde.Count == 0) wave.Step(default);
            crowd.Horde.Add(wave.Horde[0]);
        }
        int victims = crowd.Horde.Count;
        Check(crowd.Strike(crowd.Horde[0].Position) && crowd.Contacts.Count <= Siege.ContactLimit
            && crowd.Contacts.All(hit => hit.Lethal), "bounded strike marks");
        crowd.Step(default);
        Check(crowd.Kills == victims && crowd.Contacts.Count == 0 && crowd.IndirectDeath == null,
            "stamp cleanup does not replay a death when the contact budget is exhausted");
    }

    private static void AimedSeal()
    {
        var miss = new Siege();
        miss.StartNight();
        Check(miss.Strike(default) && miss.StrikeLeft == miss.StrikeTicks, "miss earns no bonus");
        var one = new Siege();
        one.StartNight();
        for (int i = 0; i < 80; i++) one.Step(default);
        var center = one.Horde.Single(unit => unit.Heavy).Position;
        Check(one.HeaviesAt(center) == 1 && one.BonusTicks(1) == 30 && one.BonusTicks(3) == 60
            && one.Strike(center) && one.StrikeLeft == one.StrikeTicks - 30
            && one.HeaviesAt(center) == 0, "single heavy earns half a second immediately");

        var danger = new Siege();
        danger.StartNight();
        for (int i = 0; i < 1200; i++)
        {
            danger.Step(new(-1, -1));
            var heavy = danger.Horde.FirstOrDefault(unit => unit.Heavy && unit.Position.X >= Siege.DangerLine);
            if (heavy == null) continue;
            var lights = danger.Horde.Where(unit => !unit.Heavy && unit.Position.X >= Siege.DangerLine).Take(2).ToArray();
            if (lights.Length < 2) continue;
            danger.Horde.RemoveAll(unit => unit != heavy && !lights.Contains(unit));
            Check(danger.GateDanger == 5, "gate warning weighs each enemy");
            Check(danger.Strike(heavy.Position) && danger.GateDanger <= 2, "seal clears forecast before compaction");
            return;
        }
        throw new InvalidOperationException("Test wave never reached the danger line.");
    }

    private static void Checkpoints()
    {
        var day = new Siege(1, 2);
        day.Build(3, Gear.Lance, .5f, true);
        var snapshot = day.Checkpoint();
        day.Sell(3);
        var restored = Siege.Restore(snapshot);
        Check(restored.Buildings[3] == Gear.Lance && restored.Aim[3] == .5f && restored.Sweep[3]
            && restored.Gold == 100 && restored.Plates == 1 && restored.Edition == 2, "checkpoint copies layout");
        restored.Sell(3);
        Check(snapshot.Sweep[3] && snapshot.Aim[3] == .5f && snapshot.Buildings[3] == Gear.Lance,
            "restore isolates stored arrays");
        foreach (var broken in new[] {
            snapshot with { Night = 0 }, snapshot with { Night = 2 }, snapshot with { Plates = 8 },
            snapshot with { Hp = 44 }, snapshot with { RiderY = float.NaN }, snapshot with { RiderX = 9 },
            snapshot with { Gold = 101 }, snapshot with { Gold = int.MaxValue }, snapshot with { Proof = 2 },
            snapshot with { Aim = null! }, snapshot with { Sweep = [] }, snapshot with { KillCounts = [1, 0, 0, 0, 0] },
            snapshot with { KillCounts = [int.MaxValue, 1, 1, 1, 1] }, snapshot with { Buildings = null! }
        }) Check(!Siege.ValidCheckpoint(broken), "reject invalid checkpoint");
        snapshot.Aim[3] = float.NaN;
        Check(!Siege.ValidCheckpoint(snapshot), "reject invalid aim");
        snapshot.Aim[3] = 0;
        snapshot.Buildings[3] = (Gear)888;
        Check(!Siege.ValidCheckpoint(snapshot), "reject unknown building");
        day.StartNight();
        try { day.Checkpoint(); }
        catch (InvalidOperationException) { return; }
        throw new InvalidOperationException("Checkpoint captured during combat.");
    }

    private static void Workshop()
    {
        Check(PrintTree.Valid(0) && !PrintTree.Valid(-1) && !PrintTree.Valid(1 << 16)
            && !PrintTree.CanBuy(0, -1, 99) && !PrintTree.CanBuy(0, 16, 99), "valid plate IDs");
        int mask = 0;
        for (int root = 0; root < 16; root += 4)
        {
            int ink = 33;
            Check(!PrintTree.CanBuy(mask, root + 1, ink) && !PrintTree.CanBuy(mask, root + 2, ink)
                && !PrintTree.Valid(mask | (1 << (root + 3))), "cannot skip a root");
            for (int i = root; i < root + 4; i++)
            {
                int price = PrintTree.Nodes[i].Cost;
                if (i < root + 3) Check(!PrintTree.CanBuy(mask, root + 3, ink), "both specialties required");
                Check(!PrintTree.CanBuy(mask, i, price - 1) && PrintTree.CanBuy(mask, i, ink), "purchase gate");
                mask |= 1 << i;
                ink -= price;
                Check(!PrintTree.CanBuy(mask, i, 99) && PrintTree.Valid(mask), "no duplicate plate");
            }
            Check(ink == 0, "one perfect clear buys one branch");
        }
    }

    private static Siege Defend(int plates = 0, int edition = 1, int proof = 0)
    {
        var game = new Siege(plates, edition);
        Check(!game.SetProof(1), "no first-day proof");
        int bursts = 0, maxJumps = 0, echoes = 0, maxRefund = 0;
        bool burning = false, recut = false;
        void Place(int pad, Gear gear)
        {
            var p = Siege.Pads[pad];
            Check(game.Build(pad, gear, MathF.Atan2(-p.Y, -p.X), false), "crossfire plan");
        }

        Place(8, Gear.Lance);
        Place(1, Gear.Repeater);
        Place(4, Gear.Mill);
        for (int night = 1; night <= 3; night++)
        {
            if (night == 2)
            {
                Check(game.Gold == 155 && game.Buildings[4] == Gear.Mill, "dawn mill income");
                Place(7, Gear.Flame);
                Place(2, Gear.Flame);
            }
            if (night == 3)
            {
                Place(3, Gear.Lance);
                Place(6, Gear.Lance);
            }
            Check(game.Proof == 0, "dawn resets the proof");
            if (night > 1)
            {
                int normal = game.StrikeTicks;
                Check(!game.SetProof(4) && game.SetProof(3) && game.StrikeTicks == normal - 180
                    && game.SetProof(proof) && game.Proof == proof, "dawn proofs are replaceable");
            }
            var checkpoint = game.Checkpoint();
            var restored = Siege.Restore(JsonSerializer.Deserialize<Checkpoint>(JsonSerializer.Serialize(checkpoint))!);
            Check(restored.Phase == Stage.Day && restored.Proof == game.Proof && restored.Hp == game.Hp
                && restored.Gold == game.Gold && restored.Rider == game.Rider && restored.Kills == game.Kills
                && restored.Escaped == game.Escaped && restored.KillCounts.SequenceEqual(game.KillCounts)
                && restored.Night == game.Night && restored.Buildings.SequenceEqual(game.Buildings)
                && restored.Aim.SequenceEqual(game.Aim) && restored.Sweep.SequenceEqual(game.Sweep),
                "restore committed preparation at every dawn");
            game = restored;
            Check(game.Night == night && game.StartNight() && game.StrikeLeft == 0
                && !game.SetProof(0), "night progression and locked proof");
            int echoTick = 0, lastCut = -100;
            while (game.Phase == Stage.Night && game.Tick < 4000)
            {
                if (proof > 0 && game.Tick > 150 && game.StrikeLeft == 0)
                {
                    var point = new Vector2(-5, 1);
                    int heavy = game.Horde.Count(unit => unit.Heavy && Vector2.Distance(unit.Position, point) <= Siege.StrikeRadius);
                    int bonus = Math.Min(heavy, 2) * 60;
                    Check(game.HeaviesAt(point) == heavy && game.Strike(point) && game.StrikeLeft == game.StrikeTicks - bonus,
                        "Royalty rewards up to two heavy hits");
                    maxRefund = Math.Max(maxRefund, bonus);
                    echoTick = game.Tick + 36;
                }
                int cooldown = game.StrikeLeft;
                game.Step(default);
                if (game.SealEcho != null)
                {
                    Check(game.Tick == echoTick && game.SealEcho == new Vector2(-5, 1), "stamp echo");
                    echoes++;
                }
                Check(game.StrikeLeft == Math.Max(0, cooldown - 1), "automatic kills and echoes earn no bonus");
                bursts += game.Bursts.Count;
                if (plates == 0 && game.Bursts.Count > 0)
                    Check(game.Shots.Any(s => s.Kind == Gear.Lance), "base rupture requires Shears");
                int jumps = 0;
                foreach (var volley in game.Shots)
                {
                    if (volley.Kind == Gear.Repeater && game.Contacts.Count < Siege.ContactLimit - 12)
                    {
                        var expected = volley.Pad < 0 ? Siege.Source.Rider : Siege.Source.Type;
                        Check(game.Contacts.Any(hit => hit.Tool == expected && hit.Position == volley.To
                            && hit.Approach == volley.To - volley.From), "direct and ricochet endpoint contacts");
                    }
                    if (volley.Pad == 8)
                    {
                        if (game.Tick - lastCut == 12) recut = true;
                        lastCut = game.Tick;
                    }
                    if (!volley.Bounce) continue;
                    jumps++;
                    Check(volley.Pad == 1 && Vector2.Distance(volley.From, volley.To) <= 1.4001f, "local ricochet");
                }
                maxJumps = Math.Max(maxJumps, jumps);
                foreach (var unit in game.Horde)
                {
                    burning |= unit.BurnTicks > 0;
                    Vector2 p = unit.Position;
                    Check(MathF.Abs(p.Y - Siege.Center(p.X)) <= Siege.Width(p.X) + .0001f, "pass bounds");
                }
            }
            Check(game.KillCounts.Sum() == game.Kills, "each kill belongs to exactly one weapon");
            if (game.Phase == Stage.Lost) break;
            Check(game.Horde.Count == 0, "repel wave");
        }
        Check(maxJumps == (plates == 0 ? 1 : 3) && recut == (plates != 0), "bounded jumps and carbon cuts");
        if (game.Phase == Stage.Won) Check(burning && bursts > 0, "wax ignites and bursts on the road");
        if (proof > 0) Check(echoes > 0 && maxRefund == 120, "echo and maximum refund reached");
        return game;
    }
}
