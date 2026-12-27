using Godot;

public partial class SiegeHud
{
    private Texture2D? relicSheet;

    private void Relic(int branch, float centerX, float centerY, float size)
    {
        if (relicSheet == null)
        {
            TextureFilter = TextureFilterEnum.LinearWithMipmaps;
            relicSheet = GD.Load<Texture2D>("res://OrchardRelics.png");
        }
        // Allow for the candle flame above the atlas midpoint.
        float half = relicSheet.GetWidth() * .5f;
        Rect2 source = new((branch % 2) * half, branch < 2 ? 0 : half - 8, half, half - 8);
        Rect2 destination = new(centerX - size / 2, centerY - size / 2, size, size);
        DrawTextureRectRegion(relicSheet, destination, source);
    }
}
