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
        DrawRect(new(0, 0, 1280, 720), Ink);
        for (int x = -42; x < 1280; x += 17)
        {
            Cut(x, 719, x + 21, 680, Blue, 3);
            Cut(x, 111, x + 21, 74, Blue, 3);
        }
        for (int y = 90; y < 700; y += 15)
        {
            Cut(0, y, 48, y - 21, Blue, 3);
            Cut(1230, y + 21, 1280, y, Blue, 3);
        }
        Block(new(32, 94, 1216, 600), Paper, Ink);
        for (int x = 47; x < 1240; x += 1186)
        for (int y = 112; y < 690; y += 562)
        {
            DrawCircle(new(x, y), 5, Ink, false, 1.5f, true);
            Cut(x - 8, y, x + 8, y, Ink, 1);
            Cut(x, y - 8, x, y + 8, Ink, 1);
        }
        bool won = battle.Phase == Stage.Won;
        string heading = !Finished ? "hud.workshop.archive" :
            !won ? "hud.workshop.defeat" : battle.Escaped == 0 ? "hud.workshop.flawless" : "hud.workshop.victory";
        Title(75, 148, T(heading), 46, Ink, max: 409);
        if (Finished)
        {
            Text(76, 175, T("hud.workshop.summary", battle.Kills, battle.Escaped, battle.KillCounts[4]),
                15, Ink, max: 415);
            Text(505, 148, T("hud.workshop.reward", battle.Reward), 25, Rust, max: 166);
            Tag(507, 173, T("hud.workshop.earned"), Rust, max: 166);
        }
        else Text(76, 175, T("hud.workshop.inspect"), 16, Ink, max: 585);
        Tag(694, 133, T("hud.workshop.title"), Blue, max: 235);
        int count = System.Numerics.BitOperations.PopCount((uint)plates);
        Text(694, 161, T("hud.workshop.progress", count), 19, Blue, max: 235);
        Cut(60, 190, 1220, 189, Ink, 3);
        Cut(60, 195, 1220, 194, Ink, 1);

        for (int branch = 0; branch < 4; branch++) Branch(branch);
        PlateDetails();
        Cut(58, 584, 1224, 582, Ink, 2);
        Footer();
    }

    private void Branch(int branch)
    {
        int index = 4 * branch;
        float x = NodeBox(index).GetCenter().X;
        Color pigment = Blue;
        if (branch > 0)
            for (int y = 211; y < 550; y += 12) Cut(x - 112, y, x - 112, y + 5, Faded, 1);
        int icon = branch == 3 ? 4 : branch;
        Emblem(icon, x - 56, 232, pigment, Red, Paper, .88f);
        Title(x - 22, 243, T(Tools[icon]), 34, pigment, max: 125);
        if (Finished)
            Text(x, 565, T("hud.workshop.kills", battle.KillCounts[branch]), 15, Ink, true, max: 211);
        else
            Text(x, 565, T(branch switch {
                0 => "hud.workshop.type", 1 => "hud.workshop.shears", 2 => "hud.workshop.wax", _ => "hud.workshop.seal"
            }), 14, Ink, true, max: 211);

        for (int side = 1; side <= 2; side++)
        {
            float split = NodeBox(index + side).GetCenter().X;
            Color top = Owned(index) ? pigment : Faded;
            Color bottom = Owned(index + side) ? pigment : Faded;
            Cut(x, 319, split, 360, top, 3);
            Cut(split, 360, split, 379, top, 3);
            Cut(split, 425, split, 440, bottom, 3);
            Cut(split, 440, x, 486, bottom, 3);
            Diamond(split, 358, 7, top);
            Diamond(split, 441, 7, bottom);
        }
        for (int i = index; i < index + 4; i++)
        {
            Plate node = Defense.PrintTree.Nodes[i];
            Rect2 box = NodeBox(i);
            bool owned = Owned(i), active = i == FocusNode, available = (node.Requires & plates) == node.Requires;
            Color text = active ? Pale : available ? Ink : Faded;
            if (active || hover == i + 20 || (available && !owned))
                Surface(box, i + 20, active);
            else
            {
                // Owned plates sit flush, missing prerequisites leave an uncut paper outline.
                var fill = owned ? Paper.Lerp(Blue, .17f) : Paper;
                Block(box, fill, owned ? Blue : Faded.Lerp(Paper, HighContrast ? .15f : .47f), false);
            }
            var center = box.GetCenter();
            Text(center.X, center.Y - 3, T(node.Name), 16, text, true, max: box.Size.X - 8);
            string cost = owned ? T("hud.workshop.cut") : available ? T("hud.workshop.cost", node.Cost) : T("hud.workshop.locked");
            Tag(center.X + (owned ? 7 : 0), center.Y + 17, cost, active ? Pale : owned ? Blue : available ? Rust : Faded,
                true, box.Size.X - (owned ? 31 : 8));
            if (owned)
            {
                float size = active && !reduced ? 1 + stampPulse * stampPulse * .62f : 1;
                var origin = center + new Vector2(-34, 11);
                DrawPolyline([origin + new Vector2(-6, 0) * size, origin + new Vector2(-2, 5) * size,
                    origin + new Vector2(7, -5) * size], active ? Gold : Blue, 3 * size, true);
            }
        }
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
        for (int i = 0; i < Defense.PrintTree.Nodes.Length; i++)
        {
            Plate node = Defense.PrintTree.Nodes[i];
            float width = NodeBox(i).Size.X;
            void CheckLine(string role, string text, Font face, float available)
            {
                float measured = face.GetStringSize(text, fontSize: 12).X;
                if (measured > available || text.Contains('\n'))
                    throw new InvalidOperationException(
                        $"Shorten {role} for {node.Name} in {Culture.Name}. Measured {measured}px, expected one line within {available}px.");
            }
            CheckLine(nameof(node.Name), T(node.Name), bold, width - 8);
            CheckLine("hud.workshop.locked", T("hud.workshop.locked"), label, width - 8);
            CheckLine(nameof(node.Cost), T("hud.workshop.cost", node.Cost), label, width - 8);
            CheckLine("hud.workshop.cut", T("hud.workshop.cut"), label, width - 31);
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
        Block(new(958, 108, 263, 448), Ink, Ink);
        int icon = index < 12 ? index / 4 : 4;
        Emblem(icon, 1093, 161, Pale, Red, Ink, 1.62f);
        Tag(1093, 226, T("hud.workshop.number", T(Tools[icon]).ToUpper(Culture), index + 1), Gold, true, 245);
        Title(1093, 271, T(node.Name), 40, Pale, true, 240);
        string effect = T(node.Effect);
        int fontSize = LargeText ? 20 : 17;
        while (fontSize > MinEffectSize && !EffectFits(effect, fontSize)) fontSize--;
        DrawMultilineString(body, new(1093 - EffectWidth / 2, 301), effect, HorizontalAlignment.Center,
            EffectWidth, fontSize, 4, Paper);
        Cut(979, 368, 1208, 368, Paper, 1);
        if (node.Requires != 0)
        {
            Tag(1093, 392, T("hud.workshop.requires"), Gold, true);
            int y = 417;
            for (int i = 0; i < Defense.PrintTree.Nodes.Length; i++)
            {
                if ((node.Requires & (1 << i)) == 0) continue;
                Text(1093, y, T(Owned(i) ? "hud.workshop.owned" : "hud.workshop.missing", T(Defense.PrintTree.Nodes[i].Name)), 15,
                    Owned(i) ? Gold : Pale, true, max: 237);
                y += 21;
            }
        }
        else Text(1093, 418, T("hud.workshop.root"), 16, Pale, true, max: 235);
        if (buy) Surface(Purchase, 36, primary: true);
        else DrawRect(Purchase, Blue);
        string action = owned ? "hud.workshop.purchased" : !available ? "hud.workshop.unavailable" :
            buy ? "hud.workshop.buy" : "hud.workshop.insufficient";
        Text(1093, 510, T("hud.workshop.action", T(action), node.Cost), 17, buy ? Ink : Pale, true, max: 214);
        Text(1093, 575, T("hud.workshop.timing"), 14, Faded, true, max: 258);
    }

    private void Footer()
    {
        if (Cleared > 0) Surface(Editions, 10);
        Title(87, 644, T("hud.edition.title", Numerals[NextEdition]), 32, Ink, max: 132);
        Tag(274, 639, T(Cleared > 0 ? "hud.edition.cycle" : "hud.edition.base"), Ink, true, 102);
        string edition = NextEdition == 1 ? T("hud.edition.standard")
            : T("hud.edition.bonuses", Defense.PrintTree.HealthBonus(NextEdition), Defense.PrintTree.WinBonus(NextEdition));
        Text(365, 625, edition, 18, Ink, max: 566);
        string status = Cleared == 0 ? T("hud.edition.unlock") :
            Cleared == Defense.PrintTree.MaxEdition ? T("hud.edition.complete") :
            T("hud.edition.status", Numerals[Cleared], Numerals[Cleared + 1]);
        Text(365, 647, notice.Length > 0 ? notice : status, 15, Blue, max: 570);
        if (Hints) Text(365, 670, T("hud.workshop.controls"), 14, Faded, max: 570);
        bool canBuy = Defense.PrintTree.CanBuy(plates, FocusNode, bank);
        Surface(ReturnButton, Finished ? 8 : 9, primary: !canBuy);
        Text(987, 642, T(Finished ? "hud.workshop.new_siege" : "hud.workshop.return"), 20, Ink, max: 168);
        Key(1166, 625, Finished ? "R" : "B", 31);
    }
}
