using Defense;
using Godot;
using static Words;

public partial class Hud : Control
{
    private static readonly Color Ink = new("101f32ec"), Cream = new("fff8e7"),
        Amber = new("ffcf61"), Mint = new("73efd5"), Rose = new("ff7474");
    private readonly StyleBoxFlat panel = new() {
        BgColor = Ink, CornerRadiusBottomLeft = 12, CornerRadiusBottomRight = 12,
        CornerRadiusTopLeft = 12, CornerRadiusTopRight = 12
    };
    private Battle battle = null!;
    private int hover;
    private bool paused, bench;
    private Camera3D camera = null!;
    private Font body = null!, display = null!;

    public override void _Ready()
    {
        body = PrintFonts.Body(600);
        display = PrintFonts.Display();
    }

    internal void UpdateState(Battle state, Camera3D view, int pad, bool stopped, bool stress)
    {
        (battle, camera, hover, paused, bench) = (state, view, pad, stopped, stress);
        QueueRedraw();
    }

    private void Text(int x, int y, string text, int size, Color color, Font? face = null, int centerWidth = -1) =>
        DrawString(face ?? body, new(x, y), text,
            centerWidth > 0 ? HorizontalAlignment.Center : HorizontalAlignment.Left, centerWidth, size, color);

    public override void _Draw()
    {
        if (battle == null) return;
        if (hover >= 0 && !battle.Won && !battle.Lost)
        {
            var p = Island.At(Battle.Pads[hover]);
            var tint = battle.Built[hover] ? Mint : battle.Coins >= Battle.TowerCost ? Amber : Rose;
            var previous = camera.UnprojectPosition(p + Vector3.Right * Battle.Range);
            for (int i = 1; i <= 96; i++)
            {
                var next = camera.UnprojectPosition(p + Vector3.Right.Rotated(Vector3.Up, i * Mathf.Tau / 96) * Battle.Range);
                DrawLine(previous, next, tint, 2, true);
                previous = next;
            }
        }
        DrawStyleBox(panel, new(26, 24, 241, 66));
        DrawColoredPolygon([new(43, 72), new(59, 41), new(75, 72)], Mint);
        DrawColoredPolygon([new(54, 72), new(70, 49), new(86, 72)], Amber);
        Text(99, 55, T("classic.title"), 27, Cream, display);
        Text(100, 76, T(bench ? "classic.bench" : "classic.map"), 14, Mint);

        DrawStyleBox(panel, new(903, 24, 351, 66));
        Text(927, 48, T("classic.lives"), 14, Rose);
        Text(927, 76, battle.Lives.ToString(Culture), 22, Cream);
        Text(1020, 48, T("classic.gold"), 14, Amber);
        Text(1020, 76, battle.Coins.ToString(Culture), 22, Cream);
        Text(1123, 48, T("classic.defeated"), 14, Mint);
        Text(1123, 76, bench ? battle.Kills.ToString(Culture) :
            T("classic.progress", battle.Kills, Battle.EnemyCount), 22, Cream);

        if (bench) return;
        if (battle.Won || battle.Lost)
        {
            DrawStyleBox(panel, new(456, 602, 368, 94));
            Text(466, 647, T(battle.Won ? "classic.win" : "classic.loss"), 32,
                battle.Won ? Mint : Rose, display, 348);
            Text(466, 678, T("classic.retry"), 18, Cream, centerWidth: 348);
            return;
        }
        DrawStyleBox(panel, new(294, 638, 692, 58));
        Text(318, 674, T("classic.space"), 16, Mint);
        Text(397, 674, T(paused ? battle.Tick > 0 ? "classic.resume" : "classic.start" : "classic.pause"), 18, Cream);
        Text(552, 674, T("classic.click"), 16, Amber);
        Text(624, 674, T("classic.build", Battle.TowerCost), 18, battle.Coins < Battle.TowerCost ? Rose : Cream);
        Text(842, 674, T("classic.reset_key"), 16, Mint);
        Text(866, 674, T("classic.reset"), 18, Cream);
    }
}
