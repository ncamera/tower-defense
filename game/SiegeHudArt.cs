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

    // A second, slightly offset impression and a torn edge keep the paper from reading as a flat bar.
    private void Sheet(int top, int bottom, Color color)
    {
        DrawRect(new(0, top, 1280, bottom - top), color);
        int y = top == 0 ? bottom : top;
        int side = top == 0 ? 1 : -1;
        for (int i = 1; i < 7; i++)
            DrawLine(new(0, y + i * side), new(1280, y + i * side), new Color(Ink, (7 - i) * .045f));
        Cut(0, y + side, 1280, y + side, Ink, 3);
        for (int i = 0; i < 41; i++)
        {
            int x = 32 * i, dx = i * 31 % 19, dy = (2 + i * 7 % 4) * side;
            DrawColoredPolygon([new(x, y), new(x + dx, y + dy), new(x + 32, y)], Ink);
        }
    }

    private void Block(Rect2 r, Color face, Color outline, bool lifted = true)
    {
        float x = r.Position.X, y = r.Position.Y, w = r.End.X, h = r.End.Y;
        if (lifted)
        {
            DrawRect(new(x + 3, y + 5, r.Size.X, r.Size.Y), new Color(Ink, .23f));
            DrawRect(new(x + 1, y + 3, r.Size.X, r.Size.Y), outline);
        }
        Vector2[] edge = [new(x, y + 1), new(w - 2, y), new(w, h - 1), new(x + 1, h), new(x, y + 1)];
        DrawColoredPolygon([edge[0], edge[1], edge[2], edge[3]], face);
        DrawPolyline(edge, outline, HighContrast ? 2.5f : 1.65f, true);
    }

    // Only interactive controls have raised rims. Focus has geometry independent of color.
    private Color Surface(Rect2 box, int command, bool selected = false, bool primary = false)
    {
        Color face = selected ? Blue : primary ? Gold : Pale;
        Color rim = selected || primary || HighContrast ? Ink : Faded.Lerp(Paper, .22f);
        face = face.Lerp(selected ? Ink : primary ? Pale : Light, focus[command] * .43f);
        Block(box, face, rim, !selected);
        if (selected)
        {
            var p = box.Position + new Vector2(3, 4);
            DrawColoredPolygon([p, p + new Vector2(14, 0), p + new Vector2(0, 14)], Gold);
        }
        if (hover == command)
        {
            DrawRect(box.Grow(-4), selected ? Pale : Ink, false, 2);
            if (nav != 0) DrawRect(box.Grow(2), Ink, false, 2);
        }
        return face;
    }

    private void Bar(float x, float y, float width, float progress, Color color, int segments = 1)
    {
        DrawRect(new(x - 1, y - 1, width + 2, 10), Ink);
        DrawRect(new(x, y, width, 8), Light);
        DrawRect(new(x, y, width * Mathf.Clamp(progress, 0, 1), 8), color);
        for (int i = 1; i < segments; i++)
            Cut(x + width * i / segments, y, x + width * i / segments - 2, y + 8, Paper);
    }

    private void Key(float x, float y, string key, int w = 23)
    {
        DrawRect(new(x, y, w, 22), Ink);
        DrawRect(new(x + 1, y + 1, w - 2, 20), Paper, false);
        Text(x + w / 2, y + 16, key, 13, Pale, true, bold, max: w - 6);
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
