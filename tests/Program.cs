using System.Diagnostics;
using System.Numerics;
using Defense;

if (args is ["--bench"])
{
#if DEBUG
    throw new InvalidOperationException("Use -c Release for benchmarks.");
#else
    Measure(1000);
    Measure(10000);
    return;
#endif
}
if (args.Length != 0) throw new ArgumentException("Usage: Checks [--bench]");
SiegeChecks.Run();

var empty = new Battle();
Check(empty.Coins == 100 && !empty.Built.Any(t => t), "initial budget");
Check(!empty.Build(-1) && !empty.Build(6) && empty.Coins == 100, "invalid pads");
empty.Step();
Check(empty.Enemies.Single().Position == Battle.Path[0], "spawn");
for (int i = 0; i < 150; i++) empty.Step();
Check(empty.Enemies[0].Position == Battle.Path[1], "first corner");
while (!empty.Lost && empty.Tick < 4000) empty.Step();
Check(empty.Lost && !empty.Won && empty.Lives == 0, "unprotected route");
int end = empty.Tick;
empty.Step();
Check(empty.Tick == end && !empty.Build(0), "loss is terminal");

var first = new Battle();
Check(first.Build(0), "first pad");
first.Step();
Check(first.Shots.Single() == new Shot(0, Battle.Path[0]), "first target");
first.Step();
Check(first.Shots.Count == 0 && first.Enemies[0].HealthFraction < 1, "shot lifetime and damage");

var defense = Play();
var replay = Play();
Check(defense.Won && defense.Built.All(t => t), "winnable with all towers built");
Check((defense.Tick, defense.Kills, defense.Lives) == (2216, 40, 5), "reference replay");
Check(defense.Coins == 100 + Battle.Reward * defense.Kills - 6 * Battle.TowerCost, "economy");
Check(defense.Kills + 5 - defense.Lives == Battle.EnemyCount, "wave accounting");
Check((defense.Tick, defense.Kills, defense.Lives) == (replay.Tick, replay.Kills, replay.Lives), "replay");
var load = new Battle(1000);
for (int i = 0; i < 2200; i++) load.Step();
Check(load.Enemies.Count == 1000 && load.Kills > 0 && !load.Won && !load.Lost, "continuous load");
Console.WriteLine($"Battle checks passed. Replay ended at tick {defense.Tick}, {defense.Kills} kills, {defense.Lives} lives.");

static Battle Play()
{
    var battle = new Battle();
    Check(battle.Build(1) && !battle.Build(1) && battle.Build(3), "unique tower purchase");
    Check(!battle.Build(0) && battle.Coins == 0, "insufficient funds");
    int[] order = [0, 4, 2, 5];
    int next = 0;
    for (int i = 0; i < 4000 && !battle.Won && !battle.Lost; i++)
    {
        if (next < order.Length && battle.Build(order[next])) next++;
        battle.Step();
        foreach (var shot in battle.Shots)
            Check(Vector2.DistanceSquared(Battle.Pads[shot.Pad], shot.Target) <= Battle.Range * Battle.Range, "range");
    }
    return battle;
}

static void Check(bool condition, string description)
{
    if (!condition) throw new InvalidOperationException($"Failed: {description}");
}

#if !DEBUG
static void Measure(int count)
{
    var battle = new Battle(count);
    long[] samples = new long[6000];
    for (int i = 0; i < 3000; i++) battle.Step();
    long before = GC.GetAllocatedBytesForCurrentThread();
    for (int i = 0; i < samples.Length; i++)
    {
        long start = Stopwatch.GetTimestamp();
        battle.Step();
        samples[i] = Stopwatch.GetTimestamp() - start;
    }
    long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
    Array.Sort(samples);
    double Ms(int p) => samples[p * samples.Length / 100 - 1] * 1000.0 / Stopwatch.Frequency;
    Console.WriteLine(FormattableString.Invariant(
        $"{count} enemies, {samples.Length} ticks: p50={Ms(50):F4} ms p95={Ms(95):F4} ms p99={Ms(99):F4} ms, {allocated} B allocated on simulation thread"));
}
#endif
