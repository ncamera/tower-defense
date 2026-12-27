using System.Numerics;

namespace Defense;

public readonly record struct Shot(int Pad, Vector2 Target);

public sealed class Enemy
{
    internal int Progress;
    internal int Health;
    internal readonly int MaxHealth;

    internal Enemy(int health) => Health = MaxHealth = health;
    public Vector2 Position { get; internal set; }
    public float HealthFraction => (float)Health / MaxHealth;
}

public sealed class Battle
{
    public const int TicksPerSecond = 60, EnemyCount = 40, TowerCost = 50, Reward = 8;
    public const float Range = 3.8f;
    private const int SpawnInterval = 45, Cooldown = 24;
    public static readonly Vector2[] Path = [
        new(-11, 3), new(-6, 3), new(-6, -2), new(0, -2),
        new(0, 2), new(6, 2), new(6, -3), new(11, -3)
    ];
    public static readonly Vector2[] Pads = [
        new(-8, 1), new(-4, 1), new(-3, -4), new(2, 0), new(4, 4), new(8, 0)
    ];

    // Integer distance avoids accumulating drift. The shared route is sampled once.
    private const int SamplesPerUnit = 600, Stride = 2 * SamplesPerUnit / TicksPerSecond;
    private static readonly Vector2[] Route = SamplePath();
    private readonly int[] _ready = new int[Pads.Length];
    private readonly Enemy[] _wave;
    private readonly bool _stress;
    private int _spawned;

    public int Tick { get; private set; }
    public int Lives { get; private set; } = 5;
    public int Coins { get; private set; } = 100;
    public int Kills { get; private set; }
    public bool Lost => Lives == 0;
    public bool Won => !_stress && !Lost && _spawned == EnemyCount && Enemies.Count == 0;
    public bool[] Built { get; } = new bool[Pads.Length];
    public List<Enemy> Enemies { get; }
    public List<Shot> Shots { get; } = new(Pads.Length);

    public Battle(int stressCount = 0)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(stressCount);
        _stress = stressCount > 0;
        _wave = _stress ? [] : new Enemy[EnemyCount];
        Enemies = new(_stress ? stressCount : EnemyCount);
        for (int i = 0; i < _wave.Length; i++)
            _wave[i] = new Enemy(3 + i / 8);

        if (!_stress) return;
        for (int i = 0; i < Pads.Length; i++)
        {
            Built[i] = true;
            _ready[i] = 1 + i * Cooldown / Pads.Length;
        }
        for (int i = 0; i < stressCount; i++)
        {
            int progress = (int)((long)i * Route.Length / stressCount);
            Enemies.Add(new Enemy(1 + i % 3) { Progress = progress, Position = Route[progress] });
        }
    }

    public bool Build(int padIndex)
    {
        if (Lost || Won || (uint)padIndex >= Built.Length || Built[padIndex] || Coins < TowerCost)
            return false;
        Built[padIndex] = true;
        Coins -= TowerCost;
        return true;
    }

    public void Step()
    {
        Shots.Clear();
        if (Lost || Won) return;
        Tick++;
        for (int i = Enemies.Count - 1; i >= 0; i--)
        {
            Enemy enemy = Enemies[i];
            enemy.Progress += Stride;
            if (enemy.Progress >= Route.Length)
            {
                if (!_stress)
                {
                    Enemies.RemoveAt(i);
                    if (--Lives == 0) return;
                    continue;
                }
                enemy.Progress -= Route.Length;
                enemy.Health = enemy.MaxHealth;
            }
            enemy.Position = Route[enemy.Progress];
        }
        if (_spawned < _wave.Length && (Tick - 1) % SpawnInterval == 0)
        {
            Enemy next = _wave[_spawned++];
            next.Position = Route[0];
            Enemies.Add(next);
        }
        for (int pad = 0; pad < Pads.Length; pad++)
        {
            if (!Built[pad] || Tick < _ready[pad]) continue;
            Enemy? target = null;
            foreach (Enemy enemy in Enemies)
                if ((target == null || enemy.Progress > target.Progress) &&
                    Vector2.DistanceSquared(enemy.Position, Pads[pad]) <= Range * Range)
                    target = enemy;
            if (target == null) continue;
            Shots.Add(new Shot(pad, target.Position));
            _ready[pad] = Tick + Cooldown;
            if (--target.Health != 0) continue;
            Kills++;
            Coins += Reward;
            // Replace in place to keep density constant during the benchmark.
            if (_stress) target.Health = target.MaxHealth;
            else Enemies.Remove(target);
        }
    }

    private static Vector2[] SamplePath()
    {
        var points = new List<Vector2>();
        for (int i = 1; i < Path.Length; i++)
        {
            Vector2 start = Path[i - 1], end = Path[i];
            int length = (int)MathF.Round(Vector2.Distance(start, end) * SamplesPerUnit);
            for (int j = 0; j < length; j++)
                points.Add(Vector2.Lerp(start, end, (float)j / length));
        }
        return points.ToArray();
    }
}
