using Godot;

public partial class SiegeHud
{
    // Two tapering woodcut edges retract behind the controls on a new phase.
    private void InkSweep()
    {
        float reach = 122 * Mathf.Pow(1 - phaseAge / .3f, 2);
        for (int side = 0; side < 2; side++)
        {
            DrawSetTransform(new(1280 * side, 720 * side), side * Mathf.Pi);
            DrawColoredPolygon([new(0, 0), new(1280, 0), new(1280, reach * .25f),
                new(675, reach * .61f), new(847, reach * .58f), new(160, reach),
                new(238, reach * .87f), new(0, reach * .95f)], Ink);
            Cut(54, reach * 1.09f, 440, reach * .89f, Brass, 1);
        }
        DrawSetTransform(Vector2.Zero);
    }

    // A low curved silhouette for information. Only buttons have raised rims.
    private void Slab(Rect2 box)
    {
        float x = box.Position.X, r = box.End.X, y = box.Position.Y, b = box.End.Y, m = box.GetCenter().Y;
        Vector2[] shape = [new(x, m), new(x + 9, m - 7), new(x + 14, y + 3), new(x + 28, y),
            new(r - 28, y), new(r - 14, y + 3), new(r - 9, m - 7), new(r, m),
            new(r - 9, m + 7), new(r - 14, b - 3), new(r - 28, b),
            new(x + 28, b), new(x + 14, b - 3), new(x + 9, m + 7)];
        DrawColoredPolygon(shape, HighContrast ? Ink : new Color(Ink, .96f));
        DrawPolyline([..shape, shape[0]], Brass, 1.1f, true);
        Diamond(x + 9, m, 4, Gold);
        Diamond(r - 9, m, 4, Gold);
    }

    private void Enamel(Rect2 box, int command, bool selected = false, bool dim = false)
    {
        float x = box.Position.X, r = box.End.X, y = box.Position.Y, b = box.End.Y;
        Color face = selected ? Paper : dim ? Ink : Teal;
        face = face.Lerp(selected ? Pale : Jade, focus[command] * (selected ? .65f : .17f));
        DrawColoredPolygon(Bevel(new(box.Position + Vector2.Down * 3, box.Size), 12), Ink);
        DrawColoredPolygon(Bevel(box, 12), face);
        DrawColoredPolygon([new(x + 2, y + 13), new(x + 13, y + 2), new(r - 13, y + 2),
            new(r - 2, y + 13), new(r - 2, y + 18), new(x + 3, y + 30)], new Color(Pale, selected ? .26f : .05f));
        Frame(box.Grow(-1), selected || hover == command ? Gold : dim ? Edge : Brass, selected ? 3 : 1.5f, 11);
        Cut(x + 14, y + 3, r - 14, y + 3, new Color(Pale, .44f), 1);
        Cut(x + 14, b - 3, r - 14, b - 3, new Color(Ink, .48f), 2);
        if (selected)
        {
            float mid = box.GetCenter().X;
            DrawColoredPolygon([new(mid - 11, y), new(mid, y + 9), new(mid + 11, y)], Rust);
            Diamond(mid, y + 2, 4, Gold);
        }
        if (hover == command) Frame(box.Grow(-4), selected ? Ink : Pale, 2, 8);
    }

    // A tapering stem with leaves and a drooping bell flower on either side of a tray.
    private void Sprig(float x, float y, int side)
    {
        DrawSetTransform(new(x, y), 0, new(side, 1));
        Vector2[] stem = [new(0, 9), new(20, -6), new(37, -11), new(56, -10), new(70, -2), new(75, 6)];
        DrawPolyline(stem, Ink, 6, true);
        DrawPolyline(stem, Brass, 2, true);
        DrawColoredPolygon([new(7, 3), new(29, 0), new(48, 7), new(29, 8)], Jade);
        DrawColoredPolygon([new(20, -6), new(27, -21), new(45, -28), new(34, -14)], Paper);
        DrawColoredPolygon([new(43, -11), new(53, -19), new(70, -17), new(58, -12)], Gold);
        DrawColoredPolygon([new(72, 3), new(79, 5), new(83, 16), new(89, 21), new(81, 22),
            new(75, 26), new(67, 21), new(62, 21), new(68, 13)], Rust);
        DrawColoredPolygon([new(75, 5), new(79, 16), new(84, 20), new(76, 18), new(67, 20)], Warning);
        Diamond(75, 23, 5, Gold);
        Diamond(56, 11, 4, Paper);
        DrawSetTransform(Vector2.Zero);
    }

    // Only upgraded tools carry a crest. Keep all four slots above the artwork.
    private void PlateCrest(int branch, float x, float y)
    {
        if (!Owned(branch * 4)) return;
        Rect2 crest = new(x - 28, y - 7, 56, 15);
        DrawColoredPolygon(Bevel(crest, 6), Ink);
        Frame(crest, Gold, 1, 6);
        for (int i = 0; i < 4; i++)
        {
            float cx = x + (i - 1.5f) * 12;
            bool owned = Owned(branch * 4 + i);
            Diamond(cx, y, 5.5f, owned ? Gold : Faded);
            if (!owned) Diamond(cx, y, 3.5f, Ink);
        }
    }

    private void Gate(float x, float y, Color tint)
    {
        DrawSetTransform(new(x, y));
        DrawColoredPolygon([new(-19, -5), new(0, -17), new(19, -5), new(11, -6),
            new(11, 14), new(5, 14), new(5, -1), new(-5, -1), new(-5, 14),
            new(-11, 14), new(-11, -6)], tint);
        Cut(-17, 4, 17, 4, tint, 2);
        Diamond(0, -8, 4, Ink);
        DrawSetTransform(Vector2.Zero);
    }

    // A night watchman with a folded paper mask and two independently cut eyes.
    private void Owl(float x, float y)
    {
        float wake = reduced ? 1 : Mathf.Clamp(phaseAge * 4, 0, 1);
        float blink = reduced ? 0 : Mathf.Clamp(1 - Mathf.Abs(phaseAge % 5.3f - 3.8f) * 11, 0, 1);
        Vector2 glance = reduced ? Vector2.Zero : (Pointer - new Vector2(x, y)).LimitLength(300) * .006f;
        DrawSetTransform(new(x, y + (1 - wake) * 6), (1 - wake) * .26f);
        DrawColoredPolygon([new(-24, -20), new(-8, -14), new(0, -16), new(8, -14),
            new(24, -20), new(19, 6), new(0, 20), new(-19, 6)], Jade);
        for (int side = -1; side <= 1; side += 2)
        {
            Vector2 center = new(10 * side, -1);
            DrawCircle(center, 10, Ink, true, -1, true);
            if (blink > .55f || wake < .38f)
                Cut(center.X - 6, 0, center.X + 6, 0, Gold, 2);
            else
            {
                DrawCircle(center, 7.5f, Gold, true, -1, true);
                DrawCircle(center + glance, 4.7f, Ink, true, -1, true);
                DrawCircle(center + glance + new Vector2(-1, -2), 1.6f, Pale, true, -1, true);
            }
            Cut(side * 2, -7, side * 19, -15, Paper, 3);
            Cut(side * 6, 10, side * 10, 8, Teal, 1.5f);
        }
        Diamond(0, 6, 7, Rust);
        DrawSetTransform(Vector2.Zero);
    }

    private void BookIcon(float x, float y, Color color)
    {
        for (int sign = -1; sign <= 1; sign += 2)
        {
            float edge = x + sign * 15;
            DrawPolyline([new(x, y - 8), new(edge, y - 12), new(edge, y + 9),
                new(x, y + 13), new(x, y - 8)], color, 2, true);
            Cut(x + sign * 4, y - 3, edge - sign * 4, y - 5, color, 1);
            Cut(x + sign * 4, y + 2, edge - sign * 4, y, color, 1);
        }
    }

    private void AimGlyph(float x, float y, bool moving)
    {
        float angle = moving ? -.58f + (reduced ? 0 : .55f * Mathf.Sin(phaseAge * 3) * focus[12]) : -1;
        var pivot = new Vector2(x - 5, y + 9);
        if (moving) DrawArc(pivot, 22, -1.54f, .3f, 19, Jade, 2, true);
        DrawCircle(pivot, 5, Paper, true, -1, true);
        DrawLine(pivot, pivot + Vector2.FromAngle(angle) * 26, Gold, 3, true);
    }

    private void Rider(float x, float y)
    {
        DrawCircle(new(x, y), 10, Jade, true, -1, true);
        DrawColoredPolygon([new(x - 20, y - 3), new(x + 1, y - 18), new(x + 20, y - 3)], Gold);
        Cut(x + 1, y, x + 6, y, Ink, 3);
        Cut(x - 8, y + 6, x + 9, y + 6, Red, 5);
        Cut(x - 7, y + 6, x - 17, y + 13, Red, 4);
    }

    private void Seal(float x, float y)
    {
        if (strikeReady)
        {
            Relic(3, x, y, 57 + Pop(readyPulse, 5));
            return;
        }
        var center = new Vector2(x, y);
        float progress = 1 - (float)battle.StrikeLeft / battle.StrikeTicks;
        DrawCircle(center, 23, HighContrast ? Teal : Edge, false, 3, true);
        DrawArc(center, 23, -Mathf.Pi / 2, Mathf.Tau * progress - Mathf.Pi / 2, 48, Gold, 4, true);
        DrawArc(center + Vector2.Up * 10, 14, .36f, Mathf.Pi - .36f, 20, Pale, 3, true);
        for (int i = -1; i <= 1; i++) Cut(x + i * 8, y + 4, x + i * 10, y + 9, Jade);
    }

    private void ProofGlyph(int proof, float x, float y, Color color, float scale = 1)
    {
        DrawSetTransform(new(x, y), 0, Vector2.One * scale);
        if (proof == 0)
            for (int i = -1; i <= 1; i++) Cut(i * 9 - 4, 11, i * 9 + 4, -11, color, 4);
        else if (proof == 1)
        {
            DrawPolyline([new(0, -14), new(10, 0), new(0, 14), new(-10, 0), new(0, -14)], color, 2, true);
            Cut(-15, 10, 15, -10, color, 4);
        }
        else
        {
            DrawArc(Vector2.Zero, 12, .5f, 4.52f, 24, color, 4, true);
            Diamond(5, -5, 7, color);
        }
        DrawSetTransform(Vector2.Zero);
    }
}
