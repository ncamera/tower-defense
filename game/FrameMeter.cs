using Godot;
using static Words;

internal partial class FrameMeter : Control
{
    private FontVariation font = null!;
    private float elapsed;
    public bool Large { get; set; }
    public Rect2 Bounds => Large ? new(1150,82,120,32) : new(1178,82,92,26);
    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        font = PrintFonts.Body(600);
    }

    public override void _Process(double delta)
    {
        if (!IsVisibleInTree()) return;
        elapsed += (float)delta;
        if (elapsed < .5f) return;
        elapsed = 0;
        QueueRedraw();
    }

    public override void _Draw()
    {
        var area = Bounds;
        DrawRect(area,new Color("0b2226f5"));
        DrawRect(new(area.Position, new Vector2(3,area.Size.Y)), new Color("f2bc62"));
        DrawString(font,area.Position + new Vector2(0,Large ? 23 : 19),T("menu.graphics.rate",Engine.GetFramesPerSecond()),
            HorizontalAlignment.Center,area.Size.X,Large ? 20 : 16,new Color("fff4db"));
    }
}
