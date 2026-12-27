namespace Defense;

// Names and effects are stable message IDs. The client resolves them for the active locale.
public readonly record struct Plate(string Name, string Effect, int Cost, int Requires);

public static class PrintTree
{
    public const int MaxEdition = 4;

    // Bit positions are persistent save IDs. Each group forms a diamond.
    public static readonly Plate[] Nodes =
    [
        new("hud.plate.boldface.name", "hud.plate.boldface.effect", 1, 0),
        new("hud.plate.ligature.name", "hud.plate.ligature.effect", 7, 1 << 0),
        new("hud.plate.uppercase.name", "hud.plate.uppercase.effect", 7, 1 << 0),
        new("hud.plate.ellipsis.name", "hud.plate.ellipsis.effect", 18, 3 << 1),

        new("hud.plate.honed.name", "hud.plate.honed.effect", 1, 0),
        new("hud.plate.dog_ear.name", "hud.plate.dog_ear.effect", 7, 1 << 4),
        new("hud.plate.carbon.name", "hud.plate.carbon.effect", 7, 1 << 4),
        new("hud.plate.duplex.name", "hud.plate.duplex.effect", 18, 3 << 5),

        new("hud.plate.long_wick.name", "hud.plate.long_wick.effect", 1, 0),
        new("hud.plate.tallow.name", "hud.plate.tallow.effect", 7, 1 << 8),
        new("hud.plate.blue_flame.name", "hud.plate.blue_flame.effect", 7, 1 << 8),
        new("hud.plate.flashpoint.name", "hud.plate.flashpoint.effect", 18, 3 << 9),

        new("hud.plate.fast_set.name", "hud.plate.fast_set.effect", 1, 0),
        new("hud.plate.deboss.name", "hud.plate.deboss.effect", 7, 1 << 12),
        new("hud.plate.royalty.name", "hud.plate.royalty.effect", 7, 1 << 12),
        new("hud.plate.watermark.name", "hud.plate.watermark.effect", 18, 3 << 13)
    ];

    public static readonly string[] ProofNames = ["hud.proof.none", "hud.proof.staccato", "hud.proof.red_letter", "hud.proof.night_shift"];
    public static readonly string[] ProofEffects = ["", "hud.proof.staccato_effect", "hud.proof.red_letter_effect", "hud.proof.night_shift_effect"];

    public static bool Valid(int mask)
    {
        if ((mask >> Nodes.Length) != 0) return false;
        for (int i = 0; i < Nodes.Length; i++)
            if ((mask & (1 << i)) != 0 && (mask & Nodes[i].Requires) != Nodes[i].Requires) return false;
        return true;
    }

    public static bool CanBuy(int mask, int index, int ink) =>
        (uint)index < Nodes.Length && Valid(mask) && (mask & (1 << index)) == 0
        && (mask & Nodes[index].Requires) == Nodes[index].Requires && ink >= Nodes[index].Cost;

    public static int HealthBonus(int edition) => edition switch { 2 => 60, 3 => 160, 4 => 500, _ => 0 };
    public static int WinBonus(int edition) => 6 * (edition - 1);
}
