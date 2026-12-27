using System.Text.Json.Serialization;

namespace Defense;

// A checkpoint is a committed daytime position, never a suspended combat frame.
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record Checkpoint
{
    public required int Edition { get; init; }
    public required int Plates { get; init; }
    public required int Night { get; init; }
    public required int Gold { get; init; }
    public required int Hp { get; init; }
    public required int Kills { get; init; }
    public required int Escaped { get; init; }
    public required int Proof { get; init; }
    public required float RiderX { get; init; }
    public required float RiderY { get; init; }
    public required int[] KillCounts { get; init; }
    public required Gear[] Buildings { get; init; }
    public required float[] Aim { get; init; }
    public required bool[] Sweep { get; init; }
}

public sealed partial class Siege
{
    public Checkpoint Checkpoint()
    {
        if (Phase != Stage.Day)
            throw new InvalidOperationException("Save the preparation before starting a night.");
        return new Checkpoint
        {
            Edition = Edition, Plates = Plates, Night = Night, Gold = Gold, Hp = Hp,
            Kills = Kills, Escaped = Escaped, Proof = Proof, RiderX = Rider.X, RiderY = Rider.Y,
            KillCounts = [.. KillCounts], Buildings = [.. Buildings], Aim = [.. Aim], Sweep = [.. Sweep]
        };
    }

    public static Siege Restore(Checkpoint saved)
    {
        if (!ValidCheckpoint(saved)) throw new ArgumentException("Invalid preparation checkpoint.", nameof(saved));
        var siege = new Siege(saved.Plates, saved.Edition)
        {
            Night = saved.Night, Gold = saved.Gold, Hp = saved.Hp, Kills = saved.Kills,
            Escaped = saved.Escaped, Proof = saved.Proof, Rider = new(saved.RiderX, saved.RiderY)
        };
        saved.KillCounts.CopyTo(siege.KillCounts, 0);
        saved.Buildings.CopyTo(siege.Buildings, 0);
        saved.Aim.CopyTo(siege.Aim, 0);
        saved.Sweep.CopyTo(siege.Sweep, 0);
        return siege;
    }

    public static bool ValidCheckpoint(Checkpoint? s)
    {
        if (s == null || s.Edition is < 1 or > PrintTree.MaxEdition || !PrintTree.Valid(s.Plates)
            || s.Night is < 1 or > 3 || (uint)s.Proof >= PrintTree.ProofNames.Length
            || s.Night == 1 && (s.Proof != 0 || s.RiderX != 8 || s.RiderY != 0)
            || !(Math.Abs(s.RiderX) <= 12 && Math.Abs(s.RiderY) <= 5.8f)
            || s.KillCounts?.Length != 5 || s.Buildings?.Length != Pads.Length
            || s.Aim?.Length != Pads.Length || s.Sweep?.Length != Pads.Length) return false;

        int total = s.Night switch { 1 => 0, 2 => FirstCount, _ => FirstCount + SecondCount };
        if (s.Kills < 0 || s.Kills > total || s.Escaped != total - s.Kills || s.Hp is < 1 or > MaxHp
            || s.KillCounts.Any(count => count < 0 || count > s.Kills) || s.KillCounts.Sum() != s.Kills)
            return false;
        // Every leak costs one integrity plus two more for a heavy.
        int extra = MaxHp - s.Hp - s.Escaped;
        if (extra < 0 || extra % 2 != 0 || extra / 2 > s.Escaped) return false;

        // Full refunds conserve invested gold. Earlier presses may already have been sold.
        long budget = s.Gold;
        if (budget < 0) return false;
        for (int i = 0; i < Pads.Length; i++)
        {
            Gear kind = s.Buildings[i];
            if (!Enum.IsDefined(kind) || !float.IsFinite(s.Aim[i])
                || kind == Gear.Empty && s.Aim[i] != 0
                || s.Sweep[i] && kind is Gear.Empty or Gear.Mill) return false;
            budget += Cost(kind);
        }
        int maximum = StartingGold;
        for (int day = 1; day < s.Night; day++)
            maximum += Income + MillBonus * Math.Min(Pads.Length, maximum / Cost(Gear.Mill));
        int baseBudget = StartingGold + (s.Night - 1) * Income;
        return budget >= baseBudget && budget <= maximum && (budget - baseBudget) % MillBonus == 0;
    }
}
