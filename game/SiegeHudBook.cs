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

    private static readonly Rect2 ReturnButton = new(961, 619, 260, 60),
        Editions = new(57, 619, 271, 60), Purchase = new(442, 536, 396, 58);

    private static Rect2 ToolTab(int branch) => new(43 + 301 * branch, 172, 291, 90);
    private static Rect2 NodeBox(int index) => (index % 4) switch
    {
        0 => new(43, 354, 345, 104),
        1 => new(464, 303, 352, 99),
        2 => new(464, 412, 352, 99),
        _ => new(892, 354, 345, 104)
    };

    private int BookHit(Vector2 pos)
    {
        if (ReturnButton.HasPoint(pos)) return Finished ? 8 : 9;
        if (Cleared > 0 && Editions.HasPoint(pos)) return 10;
        if (Purchase.HasPoint(pos) && Defense.PrintTree.CanBuy(plates, FocusNode, bank)) return 36;
        for (int i = 0; i < 4; i++)
        {
            if (ToolTab(i).HasPoint(pos)) return 20 + i * 4;
            if (NodeBox(i).HasPoint(pos)) return 20 + FocusNode / 4 * 4 + i;
        }
        return -1;
    }

    // Changing tools inspects the first plate. Only Tab can focus a purchase.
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
            int step = key is ButtonKey.Left or ButtonKey.Up ? -1 : 1;
            int branch = FocusNode / 4, tier = FocusNode % 4;
            command = nav = 20 + (key is ButtonKey.Left or ButtonKey.Right
                ? (branch + step + 4) % 4 * 4 : branch * 4 + (tier + step + 4) % 4);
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
        DrawRect(field, new Color(Ink, HighContrast ? 1 : .35f));
        DrawRect(new(0, 267, 1280, 453), new Color(Ink, .67f));
        DrawRect(new(0, 519, 1280, 201), new Color(Ink, .78f));
        Rect2 banner = new(344, 73, 592, 92);
        DrawColoredPolygon(Bevel(banner, 18), new Color(Ink, .85f));
        Frame(banner, Brass, 1, 18);
        string heading = !Finished ? "hud.workshop.archive" : battle.Phase == Stage.Lost ?
            "hud.workshop.defeat" : battle.Escaped == 0 ? "hud.workshop.flawless" : "hud.workshop.victory";
        Title(640, Finished ? 106 : 117, T(heading), 43, battle.Phase == Stage.Lost ? Warning : Pale, true, 535);
        if (Finished)
        {
            Text(579, 130, T("hud.workshop.summary", battle.Kills, battle.Escaped, battle.KillCounts[4]),
                16, Jade, true, max: 375);
            Text(833, 131, T("hud.workshop.reward", battle.Reward), 20, Gold, true, max: 114);
        }
        Text(640, Finished ? 154 : 146, T("hud.workshop.permanent"), 16, Paper, true, body, 546);

        for (int i = 0; i < 4; i++) Branch(i);
        Tag(216, 289, T("hud.workshop.start"), Gold, true, 340);
        Tag(640, 289, T("hud.workshop.fork"), Gold, true, 420);
        Tag(1064, 289, T("hud.workshop.final"), Gold, true, 340);
        BranchCrest(216);
        BranchCrest(1064);
        int root = FocusNode / 4 * 4;
        for (int side = 1; side <= 2; side++)
        {
            Vine(root, root + side);
            Vine(root + side, root + 3);
        }
        for (int i = root; i < root + 4; i++) PlateStamp(i);
        PlateDetails();
        Footer();
    }

    private void BranchCrest(float x)
    {
        for (int side = -1; side <= 1; side += 2)
        {
            DrawSetTransform(new(x, 323), 0, new(side, 1));
            Cut(16, 0, 124, 0, Brass, 1);
            DrawPolyline([new(17, 0), new(34, -6), new(58, -6), new(75, 0)], Brass, 1, true);
            DrawColoredPolygon([new(25, 0), new(43, 9), new(57, 7), new(40, 3)], Brass);
            DrawColoredPolygon([new(46, -6), new(54, -13), new(68, -14), new(58, -8)], Brass);
            Diamond(125, 0, 4, Gold);
        }
        DrawSetTransform(Vector2.Zero);
        DrawCircle(new(x, 323), 12, Brass, false, 1, true);
        Diamond(x, 323, 9, Gold);
        Diamond(x, 323, 5, Rust);
    }

    private void Branch(int branch)
    {
        Rect2 box = ToolTab(branch);
        bool active = branch == FocusNode / 4;
        bool pointed = nav == 0 && box.HasPoint(Pointer) && hover == 20 + branch * 4;
        float x = box.Position.X, y = box.GetCenter().Y;
        Block(box, active ? Teal : new Color(Ink, .9f), active || pointed ? Gold : Brass);
        if (active)
        {
            Frame(box.Grow(-4), Brass, 1, 5);
            Cut(x + 26, box.End.Y - 2, box.End.X - 26, box.End.Y - 2, Gold, 4);
            Diamond(x + 145, box.End.Y, 7, Gold);
        }
        if (pointed) Frame(box.Grow(-3), Pale, 2, 5);
        Relic(branch, x + 51, y, 88);
        Title(x + 104, y + (Finished ? -6 : 4), T(Tools[branch == 3 ? 4 : branch]), 32,
            active ? Gold : Pale, max: 166);
        if (Finished) Text(x + 104, y + 14, T("hud.workshop.kills", battle.KillCounts[branch]),
            15, Jade, max: 167);
        for (int tier = 0; tier < 4; tier++)
        {
            float a = x + 111 + tier * 27, b = y + (Finished ? 28 : 22);
            if (tier < 3) Cut(a, b, a + 27, b, Brass, 1);
            Diamond(a, b, 6, Owned(branch * 4 + tier) ? Gold : Faded);
            if (!Owned(branch * 4 + tier)) Diamond(a, b, 4, Ink);
        }
    }

    // Engraved stems meet at each plate, with a bud where each stem branches.
    private void Vine(int from, int to)
    {
        var left = NodeBox(from);
        var right = NodeBox(to);
        Vector2 start = new(left.End.X, left.GetCenter().Y), end = new(right.Position.X, right.GetCenter().Y);
        Color stroke = Owned(from) ? Jade : Brass;
        float growth = reduced ? 1 : Mathf.Clamp((bookAge - (from % 4 == 0 ? 0 : .15f)) / .22f, 0, 1);
        Vector2 last = start;
        for (int i = 1; i <= 16; i++)
        {
            float t = Math.Min(i / 16f, growth);
            Vector2 point = start.BezierInterpolate(start + new Vector2(48, 0), end - new Vector2(48, 0), end, t);
            DrawLine(last, point, stroke, Owned(from) ? 3 : 2, true);
            if (i == 8 && growth >= .5f)
            {
                DrawSetTransform(point, (end.Y > start.Y ? 1 : -1) * .89f);
                for (int side = -1; side <= 1; side += 2)
                    DrawColoredPolygon([new(-3, 0), new(-2, side * 7), new(10, side * 13), new(4, side * 4)], stroke);
                DrawSetTransform(Vector2.Zero);
                Diamond(point.X, point.Y, 5, Gold);
            }
            last = point;
            if (t >= growth) break;
        }
        if (growth >= 1) DrawColoredPolygon([end, end + new Vector2(-10, -6), end + new Vector2(-10, 6)], stroke);
    }

    private void PlateStamp(int index)
    {
        Plate node = Defense.PrintTree.Nodes[index];
        var box = NodeBox(index);
        float x = box.Position.X, y = box.Position.Y, right = box.End.X;
        bool owned = Owned(index), active = index == FocusNode, available = (node.Requires & plates) == node.Requires;
        Color text = active ? Ink : Pale;
        Color accent = active ? Rust : owned ? Jade : Gold;
        Block(box, active ? Paper : available ? Teal : Ink, active ? Gold : available ? Brass : Edge);
        if (active)
        {
            Frame(box.Grow(-4), Brass, 1, 4);
            Diamond(x, y + 50, 7, Gold);
        }
        if (hover == index + 20 && (nav != 0 || box.HasPoint(Pointer)))
            Frame(box.Grow(-3), active ? Ink : Pale, 2, 5);
        float pulse = reduced || !active ? 0 : Math.Max(stampPulse, 1 - Mathf.Clamp(plateAge / .18f, 0, 1));
        Engraving(index, x + 27, y + 23, accent, 1.2f + pulse * .25f);
        Text(x + 50, y + 30, T(node.Name), 18, accent, max: owned ? 135 : 178);
        if (owned)
        {
            StateMark(right - 143, y + 23, true, accent);
            Text(right - 70, y + 29, T("hud.workshop.paid", node.Cost), 15, text, true, max: 119);
        }
        else
        {
            if (!available) StateMark(right - 92, y + 23, false, text);
            PriceDrop(right - 60, y + 23, accent);
            Text(right - 47, y + 30, T("hud.workshop.cost", node.Cost), 18, text, max: 33);
        }
        Cut(x + 17, y + 41, right - 17, y + 41, active ? Brass : Edge, 1);
        string effect = T(node.Effect);
        int size = LargeText ? 20 : 18;
        while (size > MinEffectSize && !EffectFits(effect, size)) size--;
        float height = bold.GetMultilineStringSize(effect, HorizontalAlignment.Center, EffectWidth, size).Y;
        DrawMultilineString(bold, new(box.GetCenter().X - EffectWidth / 2, y + 68 - height / 2 + bold.GetAscent(size)),
            effect, HorizontalAlignment.Center, EffectWidth, size, 2, text);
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

    // One relief mark per plate.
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

    private const int EffectWidth = 314, MinEffectSize = 15;

    private bool EffectFits(string text, int size)
    {
        Vector2 bounds = bold.GetMultilineStringSize(text, HorizontalAlignment.Center, EffectWidth, size);
        return bounds.X <= EffectWidth && bounds.Y <= Math.Min(51, 2 * bold.GetHeight(size));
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
        CheckLine("hud.workshop.earn", T("hud.workshop.earn"), bold, 372);
        CheckLine(nameof(WinInk), WinInk(48, false, 4), bold, 372);
        CheckLine(nameof(WinInk), WinInk(51, true, 4), bold, 372);
        CheckLine("hud.workshop.permanent", T("hud.workshop.permanent"), bold, 546);
        CheckLine("hud.workshop.fork", T("hud.workshop.fork"), label, 420);
        for (int i = 0; i < 4; i++)
            CheckLine(Tools[i], T("hud.hint.shortfall", T(Tools[i]), Siege.Cost((Gear)(i + 1))), body, 554);
        foreach (var node in Defense.PrintTree.Nodes)
        {
            CheckLine(node.Name, T(node.Name), bold, 135);
            CheckLine(nameof(Owned), T("hud.workshop.paid", node.Cost), body, 119);
            CheckLine(nameof(node.Cost), T("hud.workshop.cost", node.Cost), bold, 33);
            CheckLine(nameof(Purchase), T("hud.workshop.buy", T(node.Name), node.Cost), bold, 360);
            CheckLine(nameof(Requirements), Requirements(node.Requires), bold, 368);
            if (!EffectFits(T(node.Effect), MinEffectSize))
                throw new InvalidOperationException(
                    $"Shorten {node.Effect} in {Culture.Name} to fit two lines within {EffectWidth}px at {MinEffectSize}px.");
        }
    }

    private static string Requirements(int missing)
    {
        string? first = null;
        for (int i = 0; i < Defense.PrintTree.Nodes.Length; i++)
        {
            if ((missing & (1 << i)) == 0) continue;
            string name = T(Defense.PrintTree.Nodes[i].Name);
            if (first != null) return T("hud.workshop.requires_both", first, name);
            first = name;
        }
        return first == null ? "" : T("hud.workshop.requires", first);
    }

    private static string WinInk(int total, bool flawless, int edition)
    {
        int extra = Defense.PrintTree.WinBonus(edition);
        int bonus = flawless ? 6 : 3;
        int killInk = total - bonus - extra;
        return flawless
            ? T("hud.workshop.flawless_ink", killInk, bonus, Numerals[edition], extra)
            : T("hud.workshop.win_ink", killInk, bonus, Numerals[edition], extra);
    }

    private void PlateDetails()
    {
        Plate node = Defense.PrintTree.Nodes[FocusNode];
        int missing = node.Requires & ~plates;
        bool buy = Defense.PrintTree.CanBuy(plates, FocusNode, bank);
        bool owned = Owned(FocusNode);
        bool won = battle.Phase == Stage.Won;
        Text(230, won ? 546 : 558, T("hud.workshop.earn"), 16, Gold, true, max: 372);
        if (won)
            Text(230, 568, WinInk(battle.Reward, battle.Escaped == 0, battle.Edition), 16, Jade, true, max: 372);
        Text(230, won ? 590 : 582, T("hud.workshop.keep"), 16, Pale, true, body, 372);
        if (buy)
        {
            Surface(Purchase, 36, primary: true);
            Text(640, 572, T("hud.workshop.buy", T(node.Name), node.Cost), 21, Ink, true, max: 360);
        }
        else
        {
            string status = owned ? T("hud.workshop.purchased") : missing != 0 ? T("hud.workshop.unavailable") :
                T("hud.workshop.insufficient", node.Cost - bank);
            if (owned || missing != 0) StateMark(472, 564, owned, owned ? Jade : Paper, 1.5f);
            Text(640, 571, status, 20, owned ? Jade : Warning, true, max: 290);
        }
        string detail = missing != 0 ? Requirements(missing) : buy ? T("hud.workshop.balance", bank - node.Cost) :
            T(node.Name);
        Text(1050, 558, detail, 16, Pale, true, max: 368);
        string applies = !owned && missing != 0 && node.Cost > bank ? T("hud.workshop.insufficient", node.Cost - bank)
            : T(Finished ? "hud.workshop.next" : "hud.workshop.applies");
        Text(1050, 582, applies, 16, Jade, true, max: 368);
    }

    private void Footer()
    {
        Cut(56, 606, 1224, 606, Brass, 1);
        Diamond(640, 606, 5, Gold);
        if (Cleared > 0)
        {
            Surface(Editions, 10);
            DrawPolyline([new(301, 642), new(311, 650), new(301, 658)], Gold, 3, true);
        }
        else StateMark(305, 650, false, Jade);
        Tag(179, 640, T("hud.edition.difficulty"), Gold, true, 190);
        Title(179, 668, T("hud.edition.title", Numerals[NextEdition]), 30, Pale, true, 194);
        string edition = NextEdition == 1 ? T("hud.edition.standard")
            : T("hud.edition.bonuses", Defense.PrintTree.HealthBonus(NextEdition), Defense.PrintTree.WinBonus(NextEdition));
        string status = Cleared == 0 ? T("hud.edition.unlock") :
            Cleared == Defense.PrintTree.MaxEdition ? T("hud.edition.complete") :
            T("hud.edition.status", Numerals[Cleared], Numerals[Cleared + 1]);
        Text(359, 643, edition, 18, Pale, max: 566);
        Text(359, 667, notice.Length > 0 ? notice : status, 15, Jade, max: 570);
        if (Hints) Text(640, 705, T("hud.workshop.controls"), 14, Faded, true, max: 670);
        if (FocusNode / 4 != 0) Text(1091, 705, T("hud.workshop.timing"), 14, Faded, true, max: 282);
        bool canBuy = Defense.PrintTree.CanBuy(plates, FocusNode, bank);
        Surface(ReturnButton, Finished ? 8 : 9, primary: !canBuy);
        Text(987, 656, T(Finished ? "hud.workshop.new_siege" : "hud.workshop.return"), 20, canBuy ? Pale : Ink, max: 168);
        Key(1166, 638, Finished ? "R" : "B", 31);
    }
}
