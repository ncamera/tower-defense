using Godot;

internal static class PrintFonts
{
    public static FontVariation Body(int weight = 500) => Face("res://Signika.ttf", weight);
    public static FontVariation Display(int weight = 810) => Face("res://Grenze.ttf", weight);

    private static FontVariation Face(string path, int weight) => new()
    {
        BaseFont = GD.Load<FontFile>(path),
        // Use the numeric OpenType wght tag. Some builds ignore the four-letter string.
        VariationOpentype = new() { [0x77676874] = weight }
    };
}
