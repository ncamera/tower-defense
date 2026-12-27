using System;
using Defense;
using Godot;
using static Words;
using ButtonKey = Godot.Key;

public partial class SiegeHud
{
    private bool Owned(int index) => (plates & (1 << index)) != 0;
    private int nav;
    private Vector2 lastMouse;

    // Arrows browse the plate grid, Tab visits the purchase, edition and exit controls.
    // Enter on a plate only inspects it, never spends the player's Ink.
    public bool Navigate(ButtonKey key, out int command)
    {
        command = 0;
        if (battle == null || !InBook || paused) return false;
        bool browse = key is ButtonKey.Up or ButtonKey.Down or ButtonKey.Left or ButtonKey.Right;
        bool confirm = key is ButtonKey.Enter or ButtonKey.KpEnter or ButtonKey.Space;
        if (!browse && !confirm && key != ButtonKey.Tab) return false;
        if (Finished && !ResultsReady) return true;
        bool buy = Defense.PrintTree.CanBuy(plates, FocusNode, bank);
        int exit = Finished ? 8 : 9;
        if (browse)
        {
            int branch = FocusNode / 4, tier = FocusNode % 4;
            if (key == ButtonKey.Up) tier = tier switch { 0 => 3, 3 => 1, _ => 0 };
            if (key == ButtonKey.Down) tier = tier switch { 0 => 1, 3 => 0, _ => 3 };
            if (key is ButtonKey.Left or ButtonKey.Right)
            {
                int step = key == ButtonKey.Left ? -1 : 1;
                if (tier is 1 or 2)
                {
                    int column = (2 * branch + tier - 1 + step + 8) % 8;
                    branch = column / 2;
                    tier = column % 2 + 1;
                }
                else branch = (branch + step + 4) % 4;
            }
            command = nav = 20 + branch * 4 + tier;
        }
        else if (confirm)
        {
            if (nav == 0) nav = 20 + FocusNode;
            if (nav != 36 || buy) command = nav;
        }
        else if (nav == 0 || nav == exit) nav = 20 + FocusNode;
        else if (nav is >= 20 and <= 35 && buy) nav = 36;
        else if (nav != 10 && Cleared > 0) nav = 10;
        else nav = exit;
        return true;
    }

    private void WorkshopPage()
    {
        Rect2 field = new(0, 0, 1280, 720);
        if (!HighContrast) DrawTextureRect(landscape, field, false);
        DrawRect(field, new Color(Ink, HighContrast ? 1 : .85f));
        string heading = !Finished ? "hud.workshop.archive" : battle.Phase == Stage.Lost ?
            "hud.workshop.defeat" : battle.Escaped == 0 ? "hud.workshop.flawless" : "hud.workshop.victory";
        Title(56, 145, T(heading), 46, battle.Phase == Stage.Lost ? Warning : Pale, max: 440);
        if (Finished)
        {
            Text(57, 173, T("hud.workshop.summary", battle.Kills, battle.Escaped, battle.KillCounts[4]),
                15, Jade, max: 415);
            Text(522, 145, T("hud.workshop.reward", battle.Reward), 25, Gold, max: 160);
        }
        else if (Hints) Text(57, 173, T("hud.workshop.inspect"), 15, Jade, max: 585);
        int count = System.Numerics.BitOperations.PopCount((uint)plates);
        Text(810, 139, T("hud.workshop.progress", count), 16, Pale, true, max: 235);
        for (int i = 0; i < 16; i++)
        {
            float tick = 710 + 13 * i;
            if (i < count) Cut(tick, 160, tick + 4, 151, Gold, 4);
            else Diamond(tick + 2, 156, 3, Edge);
        }

        for (int branch = 0; branch < 4; branch++) Branch(branch);
        PlateDetails();
        Footer();
    }

    private void Branch(int branch)
    {
        int index = 4 * branch;
        float x = NodeBox(index).GetCenter().X;
        Color pigment = branch switch { 0 => Jade, 1 => Paper, 2 => Warning, _ => Gold };
        int icon = branch == 3 ? 4 : branch;
        Emblem(icon, x - 51, 229, pigment, Gold, Ink, .84f);
        Title(x - 20, 239, T(Tools[icon]), 32, pigment, max: 115);
        if (Finished)
            Text(x, 565, T("hud.workshop.kills", battle.KillCounts[branch]), 15, Pale, true, max: 211);

        for (int side = 1; side <= 2; side++)
        {
            Vine(index, index + side, pigment, branch * .045f);
            Vine(index + side, index + 3, pigment, branch * .045f + .17f);
        }
        for (int i = index; i < index + 4; i++) PlateStamp(i, pigment);
    }

    // Ink reaches the fork first, then the two twigs meet at the capstone.
    private void Vine(int from, int to, Color pigment, float delay)
    {
        Rect2 top = NodeBox(from), bottom = NodeBox(to);
        Vector2 start = new(top.GetCenter().X, top.End.Y);
        Vector2 end = new(bottom.GetCenter().X, bottom.Position.Y);
        float growth = reduced ? 1 : Mathf.Clamp((bookAge - delay) / .17f, 0, 1);
        if (growth <= 0) return;
        Color stroke = Owned(from) ? pigment : Edge;
        float direction = Math.Sign(end.X - start.X);
        Vector2 last = start;
        for (int i = 1; i <= 8; i++)
        {
            float t = Math.Min(i / 8f, growth);
            Vector2 point = start.BezierInterpolate(start + new Vector2(direction * 4, 20),
                end - new Vector2(direction * 2, 28), end, t);
            DrawLine(last, point, stroke, (Owned(from) ? 4 : 3) - t * 1.6f, true);
            if (i == 5 && t >= .625f)
            {
                float scale = Math.Min(1, (growth - .62f) * 3);
                DrawSetTransform(point, direction * .7f, new(scale, scale));
                DrawColoredPolygon([new(0, 0), new(-11, -4), new(-6, -6), new(-11, -12),
                    new(-4, -10), new(0, -19), new(3, -9), new(10, -13), new(6, -6), new(11, -5)],
                    Owned(from) ? Warning : stroke);
                Cut(0, 0, 0, -10, Ink, 1);
                DrawSetTransform(Vector2.Zero);
            }
            if (t >= growth) break;
            last = point;
        }
    }

    private void PlateStamp(int index, Color pigment)
    {
        Plate node = Defense.PrintTree.Nodes[index];
        Rect2 box = NodeBox(index);
        var center = box.GetCenter();
        bool owned = Owned(index), active = index == FocusNode, available = (node.Requires & plates) == node.Requires;
        Color text = active ? Ink : available ? Pale : Faded;
        if (active || hover == index + 20) Surface(box, index + 20, active);
        else if (available && !owned) Block(box, Teal, Edge, false);
        float y = center.Y - 10;
        Engraving(index, center.X - (owned || !available ? 14 : 19), y, active ? Rust : available ? pigment : Faded,
            1 + focus[20 + index] * .12f);
        if (owned || !available)
            StateMark(center.X + 15, y, owned, active ? Ink : owned ? Jade : Faded,
                active && !reduced ? 1 + stampPulse * stampPulse * .6f : 1);
        else
        {
            Color price = active ? Ink : bank >= node.Cost ? Gold : Warning;
            PriceDrop(center.X + 4, y, price);
            Text(center.X + 13, y + 6, T("hud.workshop.cost", node.Cost), 16, price, max: 25);
            if (bank < node.Cost)
                Cut(center.X + 13, y + 9, center.X + (node.Cost < 10 ? 23 : 33), y + 9, price);
        }
        Text(center.X, center.Y + 18, T(node.Name), 16, text, true, max: box.Size.X - 8);
    }

    private void StateMark(float x, float y, bool owned, Color tint, float size = 1)
    {
        DrawSetTransform(new(x, y), 0, new(size, size));
        if (owned) DrawPolyline([new(-7, 0), new(-2, 5), new(7, -6)], tint, 3, true);
        else
        {
            DrawArc(new(0, -2), 4, Mathf.Pi, Mathf.Tau, 10, tint, 2, true);
            DrawRect(new(-6, -2, 12, 9), tint);
            Cut(0, 0, 0, 4, tint == Ink ? Pale : Ink);
        }
        DrawSetTransform(Vector2.Zero);
    }

    // Sixteen relief marks share their silhouettes between the tree and the inspection seal.
    private void Engraving(int index, float x, float y, Color tint, float size)
    {
        DrawSetTransform(new(x, y), -.08f, new(size, size));
        switch (index)
        {
            case 0:
                Cut(-9, -7, 9, -7, tint, 4);
                Cut(0, -6, 0, 8, tint, 6);
                Cut(-6, 8, 6, 8, tint, 3);
                break;
            case 1:
                for (int i = -1; i <= 1; i += 2) DrawCircle(new(i * 4, i * 3), 5, tint, false, 3, true);
                break;
            case 2:
                DrawPolyline([new(-8, 8), new(0, -8), new(8, 8)], tint, 4, true);
                Cut(-6, 3, 6, 3, tint, 3);
                break;
            case 3:
                for (int i = -1; i <= 1; i++) Diamond(i * 8, 0, 4, tint);
                break;
            case 4:
            case 6:
            case 7:
                int blades = index == 4 ? 1 : index == 6 ? 3 : 2;
                for (int i = 0; i < blades; i++)
                {
                    int a = 6 * i - 3 * (blades - 1);
                    DrawColoredPolygon([new(a - 6, 9), new(a + 5, -10),
                        new(a + (blades == 1 ? 4 : 2), 3)], tint);
                }
                break;
            case 5:
                DrawPolyline([new(-9, -8), new(8, -8), new(8, 8), new(-9, 8), new(0, 0), new(-9, -8)], tint, 2, true);
                break;
            case 8:
            case 9:
            case 10:
                for (int i = 0; i < (index == 10 ? 2 : 1); i++)
                {
                    int a = index == 10 ? i * 9 - 5 : 0;
                    DrawColoredPolygon([new(a - 5, 1), new(a + 2, -10), new(a + 2, -4),
                        new(a + 5, 2), new(a, index == 9 ? 10 : 6)], tint);
                }
                if (index == 8) Cut(-7, 8, 7, 8, tint, 3);
                if (index == 9) Cut(-9, -1, -9, 7, tint, 2);
                break;
            case 11:
                for (int i = 0; i < 8; i++)
                {
                    Vector2 ray = Vector2.FromAngle(i * Mathf.Pi / 4);
                    DrawLine(ray * 3, ray * (i % 2 == 0 ? 11 : 8), tint, 3, true);
                }
                break;
            case 12:
                DrawArc(Vector2.Zero, 8, -Mathf.Pi / 2, Mathf.Pi, 18, tint, 3, true);
                Cut(0, 0, -6, -7, tint, 3);
                break;
            case 13:
                Diamond(0, -3, 8, tint);
                Cut(-9, 8, 9, 8, tint, 3);
                break;
            case 14:
                DrawColoredPolygon([new(-10, -6), new(-4, 0), new(0, -9), new(4, 0),
                    new(10, -6), new(7, 5), new(-7, 5)], tint);
                Cut(-7, 8, 7, 8, tint);
                break;
            case 15:
                for (int i = -1; i <= 1; i++)
                    DrawPolyline([new(-9, i * 6), new(-4, i * 6 - 3), new(4, i * 6 + 2), new(9, i * 6 - 1)], tint, 2, true);
                break;
        }
        DrawSetTransform(Vector2.Zero);
    }

    private void PriceDrop(float x, float y, Color tint)
    {
        DrawColoredPolygon([new(x, y - 8), new(x + 5, y + 1), new(x + 4, y + 5),
            new(x, y + 7), new(x - 4, y + 5), new(x - 5, y + 1)], tint);
    }

    private const int EffectWidth = 234, EffectHeight = 80, MinEffectSize = 14;

    private bool EffectFits(string text, int size)
    {
        // Measure all lines before applying the four-line drawing limit.
        Vector2 bounds = body.GetMultilineStringSize(text, HorizontalAlignment.Center, EffectWidth, size);
        return bounds.X <= EffectWidth && bounds.Y <= Math.Min(EffectHeight, 4 * body.GetHeight(size));
    }

    internal void VerifyPlateLayout()
    {
        static void CheckLine(string role, string text, Font face, float available)
        {
            float measured = face.GetStringSize(text, fontSize: 12).X;
            if (measured > available || text.Contains('\n'))
                throw new InvalidOperationException(
                    $"Shorten {role} in {Culture.Name}. Measured {measured}px, expected one line within {available}px.");
        }
        CheckLine("hud.workshop.timing", T("hud.workshop.timing"), body, 258);
        CheckLine("hud.workshop.purchased", T("hud.workshop.purchased"), bold, 178);
        for (int i = 0; i < 4; i++)
            CheckLine(Tools[i], T("hud.hint.shortfall", T(Tools[i]), Siege.Cost((Gear)(i + 1))), body, 554);
        for (int i = 0; i < Defense.PrintTree.Nodes.Length; i++)
        {
            Plate node = Defense.PrintTree.Nodes[i];
            float width = NodeBox(i).Size.X;
            CheckLine(node.Name, T(node.Name), bold, width - 8);
            CheckLine(nameof(node.Cost), T("hud.workshop.cost", node.Cost), bold, 25);
            CheckLine("hud.workshop.unavailable", T("hud.workshop.action", T("hud.workshop.unavailable"), node.Cost), bold, 178);
            CheckLine("hud.workshop.insufficient", T("hud.workshop.action", T("hud.workshop.insufficient"), node.Cost), bold, 214);
            CheckLine("hud.workshop.buy", T("hud.workshop.action", T("hud.workshop.buy"), node.Cost), bold, 214);
            if (!EffectFits(T(node.Effect), MinEffectSize))
                throw new InvalidOperationException(
                    $"Shorten {node.Effect} in {Culture.Name} to fit four lines within {EffectWidth} by {EffectHeight}px at {MinEffectSize}px.");
        }
    }

    private void PlateDetails()
    {
        int index = FocusNode;
        Plate node = Defense.PrintTree.Nodes[index];
        bool owned = Owned(index), available = (plates & node.Requires) == node.Requires;
        bool buy = Defense.PrintTree.CanBuy(plates, index, bank);

        DrawRect(new(953, 100, 279, 459), new Color(Ink, .91f));
        Cut(953, 100, 953, 559, Brass, 1);
        float press = reduced ? 0 : Math.Max(stampPulse, 1 - Mathf.Clamp(plateAge / .18f, 0, 1));
        float size = 1 + press * press * .2f;
        DrawCircle(new(1093, 160), 39 * size, Rust, true, -1, true);
        DrawArc(new(1093, 160), 43 * size, -.4f, 5.7f, 40, Gold, 2, true);
        Engraving(index, 1093, 160, Paper, 2.6f * size);
        int icon = index < 12 ? index / 4 : 4;
        Tag(1093, 230, T("hud.workshop.number", T(Tools[icon]).ToUpper(Culture), index + 1), Gold, true, 245);
        Title(1093, 271, T(node.Name), 40, Pale, true, 240);
        string effect = T(node.Effect);
        int fontSize = LargeText ? 20 : 17;
        while (fontSize > MinEffectSize && !EffectFits(effect, fontSize)) fontSize--;
        DrawMultilineString(body, new(1093 - EffectWidth / 2, 301), effect, HorizontalAlignment.Center,
            EffectWidth, fontSize, 4, Paper);
        // Only timed effects need the game-speed qualification.
        if (index is 6 or 7 or 8 or 12 or 14 or 15)
            Text(1093, 376, T("hud.workshop.timing"), 14, Faded, true, max: 258);
        if (!available)
        {
            Tag(1093, 402, T("hud.workshop.requires"), Gold, true);
            int y = 425;
            for (int i = 0; i < Defense.PrintTree.Nodes.Length; i++)
            {
                if ((node.Requires & (1 << i)) == 0) continue;
                StateMark(1018, y - 5, Owned(i), Owned(i) ? Jade : Paper);
                Text(1038, y, T(Defense.PrintTree.Nodes[i].Name), 16, Pale, max: 162);
                y += 23;
            }
        }
        if (buy) Surface(Purchase, 36, primary: true);
        string action = owned ? "hud.workshop.purchased" : !available ? "hud.workshop.unavailable" :
            buy ? "hud.workshop.buy" : "hud.workshop.insufficient";
        if (owned || !available) StateMark(992, 504, owned, Jade);
        string caption = owned ? T(action) : T("hud.workshop.action", T(action), node.Cost);
        Text(1093, 510, caption, 17, buy ? Ink : Pale, true, max: owned || !available ? 178 : 214);
    }

    private void Footer()
    {
        Cut(68, 584, 1225, 584, Edge, 1);
        if (Cleared > 0)
        {
            Surface(Editions, 10);
            DrawPolyline([new(305, 627), new(315, 635), new(305, 643)], Gold, 3, true);
        }
        else StateMark(308, 635, false, Jade);
        Title(179, 644, T("hud.edition.title", Numerals[NextEdition]), 32, Pale, true, 194);
        string edition = NextEdition == 1 ? T("hud.edition.standard")
            : T("hud.edition.bonuses", Defense.PrintTree.HealthBonus(NextEdition), Defense.PrintTree.WinBonus(NextEdition));
        string status = Cleared == 0 ? T("hud.edition.unlock") :
            Cleared == Defense.PrintTree.MaxEdition ? T("hud.edition.complete") :
            T("hud.edition.status", Numerals[Cleared], Numerals[Cleared + 1]);
        Text(365, 631, edition, 18, Pale, max: 566);
        Text(365, 655, notice.Length > 0 ? notice : status, 15, Jade, max: 570);
        if (Hints && nav != 0) Text(640, 694, T("hud.workshop.controls"), 14, Faded, true, max: 650);
        bool canBuy = Defense.PrintTree.CanBuy(plates, FocusNode, bank);
        Surface(ReturnButton, Finished ? 8 : 9, primary: !canBuy);
        Text(987, 642, T(Finished ? "hud.workshop.new_siege" : "hud.workshop.return"), 20, canBuy ? Pale : Ink, max: 168);
        Key(1166, 625, Finished ? "R" : "B", 31);
    }
}
