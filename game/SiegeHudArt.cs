using Godot;

public partial class SiegeHud
{
    private void Text(float x, float y, string value, int size, Color tint, bool center = false,
        Font? font = null, float max = 0)
    {
        font ??= size <= 15 ? body : bold;
        if (LargeText && font != gothic) size += size < 16 ? 3 : 2;
        if (max > 0)
            while (size > 12 && font.GetStringSize(value, fontSize: size).X > max) size--;
        if (center) x -= font.GetStringSize(value, fontSize: size).X / 2;
        DrawString(font, new(Mathf.Round(x), Mathf.Round(y)), value, fontSize: size, modulate: tint);
    }

    private void Tag(float x, float y, string value, Color color, bool center = false, float max = 0) =>
        Text(x, y, value, 13, color, center, label, max);

    private void Title(float x, float y, string value, int size, Color color, bool center = false, float max = 0) =>
        Text(x, y, value, size, color, center, gothic, max);

    private int Pop(float intensity, float size = 3) => reduced ? 0 : Mathf.RoundToInt(size * intensity);
    private void Cut(float x, float y, float u, float v, Color color, float width = 2) =>
        DrawLine(new(x, y), new(u, v), color, width, true);

    private void Rail(int top, int bottom)
    {
        bool header = top == 0;
        float edge = header ? bottom : top;
        int sign = header ? 1 : -1;
        for (int i = 0; i < 5; i++)
            DrawLine(new(0, edge + i * sign), new(1280, edge + i * sign), new Color(Ink, .13f * (5 - i)));
        DrawRect(new(0, top, 1280, bottom - top), Ink);
        Cut(0, edge, 1280, edge, Brass, 1.5f);
        Cut(0, edge - sign * 4, 1280, edge - sign * 4, Teal, 1);
        for (int i = 0; i <= 4; i++)
            Diamond(320 * i, edge - sign * 2, 4, Brass);
    }

    // Brass mounting corners with cropped edges. The matching bevel is drawn
    // inside the interactive bounds so there is no false clickable fringe.
    private static Vector2[] Bevel(Rect2 r, float d)
    {
        float x = r.Position.X, y = r.Position.Y, w = r.End.X, h = r.End.Y;
        return [new(x + d, y), new(w - d, y), new(w, y + d), new(w, h - d),
            new(w - d, h), new(x + d, h), new(x, h - d), new(x, y + d)];
    }

    private void Frame(Rect2 box, Color tint, float width, float notch)
    {
        var edge = Bevel(box, notch);
        DrawPolyline([..edge, edge[0]], tint, width, true);
    }

    private void Block(Rect2 box, Color face, Color rim, bool lifted = true)
    {
        const float notch = 6;
        if (lifted)
            DrawColoredPolygon(Bevel(new(box.Position + new Vector2(0, 3), box.Size), notch), new Color(Colors.Black, .58f));
        DrawColoredPolygon(Bevel(box, notch), face);
        Frame(box.Grow(-.6f), rim, HighContrast ? 2 : 1.2f, notch);
        if (lifted)
            Cut(box.Position.X + notch, box.Position.Y + 2, box.End.X - notch, box.Position.Y + 2,
                new Color(Pale, .15f), 1);
    }

    private Color Surface(Rect2 box, int command, bool selected = false, bool primary = false, bool dim = false)
    {
        bool light = selected || primary;
        Color face = selected ? Paper : primary ? Gold : dim ? Ink.Lerp(Teal, .42f) : Teal;
        Color rim = light ? Gold : Edge;
        face = face.Lerp(light ? Pale : Jade, focus[command] * (light ? .33f : .16f));
        Block(box, face, rim, !selected);
        if (primary)
            Frame(box.Grow(-4), new Color(Ink, .5f), 1, 4);
        if (selected)
        {
            var marker = box.Position + new Vector2(11, 0);
            DrawColoredPolygon([marker, marker + new Vector2(10, 0), marker + new Vector2(5, 9)], Rust);
        }
        if (hover == command)
        {
            Frame(box.Grow(-3), light ? Ink : Gold, 2, 4);
            if (nav != 0) Frame(box.Grow(2), Pale, 2, 6);
        }
        return face;
    }

    private void Bar(float x, float y, float width, float progress, Color color, int segments = 1)
    {
        DrawRect(new(x, y, width, 8), HighContrast ? Teal : Edge);
        DrawRect(new(x, y, width * Mathf.Clamp(progress, 0, 1), 8), color);
        for (int i = 1; i < segments; i++)
            Cut(x + width * i / segments, y, x + width * i / segments - 2, y + 8, Ink);
    }

    private void Key(float x, float y, string key, int w = 23)
    {
        DrawRect(new(x, y, w, 22), Ink);
        DrawRect(new(x, y, w, 22), HighContrast ? Pale : Edge, false);
        Cut(x + 2, y + 20, x + w - 2, y + 20, Edge, 1);
        Text(x + w / 2, y + 16, key, 13, Pale, true, bold, max: w - 6);
    }

    // A miniature mountain pass. The crescent and sun distinguish stages
    // independently of the changing light on the board.
    private void Horizon(bool day)
    {
        DrawSetTransform(new(42, 37));
        DrawCircle(Vector2.Zero, 27, Ink, true, -1, true);
        DrawCircle(Vector2.Zero, 27, Brass, false, 1.5f, true);
        DrawCircle(new(-2, -4), 18, day ? Red : Paper, true, -1, true);
        if (!day)
        {
            DrawCircle(new(5, -8), 16, Ink, true, -1, true);
            Diamond(8, -14, 5, Gold);
            Diamond(17, -6, 2, Paper);
        }
        for (int side = -1; side <= 1; side += 2)
        {
            Cut(10 * side, -2, 31 * side, -2, Gold, 1);
            Cut(15 * side, -5, 25 * side, -5, Gold, 1);
        }
        DrawColoredPolygon([new(-24, 11), new(-12, 0), new(-7, 4), new(1, -7),
            new(12, 5), new(17, 2), new(24, 11), new(16, 19), new(-16, 19)], Ink);
        DrawPolyline([new(-20, 8), new(-12, 0), new(-7, 4), new(1, -7), new(12, 5),
            new(17, 2), new(22, 8)], Paper, 1.5f, true);
        DrawColoredPolygon([new(-8, 9), new(1, -7), new(-1, 5), new(4, 0), new(2, 8)], Jade);
        for (int i = 0; i < 3; i++) Cut(-16 + i * 4, 12 + i * 4, 16 - i * 4, 12 + i * 4, Brass, 1);
        DrawSetTransform(Vector2.Zero);
    }

    private void Lantern(float x, float y, Color glow)
    {
        DrawSetTransform(new(x, y));
        Cut(0, -26, 0, 24, glow, 1.5f);
        DrawCircle(Vector2.Zero, 17, new Color(glow, .12f), true, -1, true);
        DrawColoredPolygon([new(-7, -12), new(7, -12), new(11, -7), new(11, 7),
            new(7, 12), new(-7, 12), new(-11, 7), new(-11, -7)], glow);
        Cut(-8, -14, 8, -14, Brass, 2);
        Cut(-8, 14, 8, 14, Brass, 2);
        for (int i = -2; i <= 2; i++) Cut(-10, 4 * i, 10, 4 * i, new Color(Ink, .48f), 1);
        Diamond(0, 22, 5, glow);
        DrawSetTransform(Vector2.Zero);
    }

    private void Diamond(float x, float y, float r, Color color) =>
        DrawColoredPolygon([new(x, y - r), new(x + r * .7f, y), new(x, y + r), new(x - r * .7f, y)], color);

    private void Coin(float x, float y, float r)
    {
        DrawCircle(new(x + 1, y + 1), r + 1, Ink, true, -1, true);
        DrawCircle(new(x, y), r, Gold, true, -1, true);
        Diamond(x, y, r * .68f, Rust);
    }

    private void Eye(float x, float y, Color light, Color rays, float size)
    {
        DrawSetTransform(new(x, y), 0, new(size, size));
        for (int i = 0; i < 22; i++)
        {
            Vector2 axis = Vector2.FromAngle(i * Mathf.Tau / 22);
            Vector2 side = axis.Orthogonal() * 2.1f;
            DrawColoredPolygon([axis * 14 + side, axis * (i % 2 == 0 ? 28 : 23), axis * 14 - side], rays);
        }
        DrawCircle(Vector2.Zero, 16, rays, true, -1, true);
        DrawColoredPolygon([new(-17, 0), new(-8, -7), new(1, -10), new(8, -8), new(17, 0),
            new(9, 6), new(0, 9), new(-9, 6)], light);
        DrawCircle(Vector2.Zero, 7, Ink, true, -1, true);
        DrawCircle(new(-2, -3), 2.4f, Pale, true, -1, true);
        DrawSetTransform(Vector2.Zero);
    }

    private void Emblem(int i, float x, float y, Color color, Color spot, Color paper, float scale)
    {
        if (i == 4) { Eye(x, y, color, spot, scale * .82f); return; }
        DrawSetTransform(new(x, y), -.1f, new(scale, scale));
        switch (i)
        {
            case 0:
                DrawColoredPolygon([new(-18, -17), new(14, -19), new(15, 11), new(-16, 13)], color);
                Cut(-14, 16, 17, 14, spot, 4);
                for (int line = -1; line <= 1; line++)
                    Cut(17, line * 7 - 4, 23, line * 10 - 5, spot);
                Cut(-2, -13, -1, 8, paper, 6);
                Cut(-12, -12, 9, -13, paper, 4);
                Cut(-8, 7, 5, 7, paper, 3);
                break;
            case 1:
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    DrawCircle(new(-10 * sign, 12), 6, color, false, 4, true);
                    DrawColoredPolygon([new(-9 * sign, 8), new(17 * sign, -22),
                        new(11 * sign, -6), new(-5 * sign, 9)], color);
                }
                DrawCircle(Vector2.Zero, 3.5f, spot);
                break;
            case 2:
                for (int j = -1; j <= 1; j++)
                {
                    int a = j * 12, b = j == 0 ? -11 : -3;
                    DrawRect(new(a - 5, b + 6, 10, 10 - b), color);
                    Cut(a - 2, b + 6, a - 2, b + 12, spot, 3);
                    DrawColoredPolygon([new(a - 5, b), new(a + 2, b - 12), new(a + 5, b),
                        new(a + 1, b + 4), new(a - 3, b + 3)], spot);
                }
                Cut(-20, 16, 19, 16, color, 4);
                break;
            case 3:
                for (int j = 0; j < 8; j++)
                {
                    Vector2 axis = Vector2.FromAngle(j * Mathf.Tau / 8);
                    Vector2 side = axis.Orthogonal();
                    DrawColoredPolygon([axis * 2, axis * 20 - side * 4, axis * 18 + side * 8, axis * 8 + side * 5],
                        j % 2 == 0 ? color : spot);
                }
                DrawCircle(Vector2.Zero, 6, paper);
                Diamond(0, 0, 4, color);
                break;
        }
        DrawSetTransform(Vector2.Zero);
    }
}
