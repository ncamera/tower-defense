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

    // Flat ink washes are readouts. Raised, outlined blocks are controls.
    private void Slab(Rect2 box)
    {
        DrawColoredPolygon(Bevel(new(box.Position + new Vector2(0, 3), box.Size), 11), new Color(Colors.Black, .32f));
        DrawColoredPolygon(Bevel(box, 10), HighContrast ? Ink : new Color(Ink, .95f));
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
            Eye(x, y, Pale, Gold, 1 + Pop(readyPulse, 5) * .035f);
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
