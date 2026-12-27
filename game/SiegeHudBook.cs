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
        DrawRect(field, new Color(Ink, HighContrast ? 1 : .76f));
        Cut(52, 192, 919, 192, Brass, 1);
        Diamond(52, 192, 4, Brass);
        Diamond(919, 192, 4, Brass);
        Lantern(51, 141, Finished && battle.Phase == Stage.Lost ? Warning : Gold);
        bool won = battle.Phase == Stage.Won;
        string heading = !Finished ? "hud.workshop.archive" :
            !won ? "hud.workshop.defeat" : battle.Escaped == 0 ? "hud.workshop.flawless" : "hud.workshop.victory";
        Title(75, 148, T(heading), 46, Pale, max: 409);
        if (Finished)
        {
            Text(76, 175, T("hud.workshop.summary", battle.Kills, battle.Escaped, battle.KillCounts[4]),
                15, Jade, max: 415);
            Text(505, 148, T("hud.workshop.reward", battle.Reward), 25, Gold, max: 166);
            Tag(507, 173, T("hud.workshop.earned"), Jade, max: 166);
        }
        else Text(76, 175, T("hud.workshop.inspect"), 16, Jade, max: 585);
        Tag(694, 133, T("hud.workshop.title"), Jade, max: 235);
        int count = System.Numerics.BitOperations.PopCount((uint)plates);
        Text(694, 161, T("hud.workshop.progress", count), 19, Pale, max: 235);
        for (int i = 0; i < 16; i++)
            DrawRect(new(694 + 13 * i, 172, 10, 4), i < count ? Gold : Edge);

        for (int branch = 0; branch < 4; branch++) Branch(branch);
        PlateDetails();
        DrawRect(new(0, 585, 1280, 135), Ink);
        Cut(0, 585, 1280, 585, Brass, 1);
        Footer();
    }

    private void Branch(int branch)
    {
        int index = 4 * branch;
        float x = NodeBox(index).GetCenter().X;
        Color pigment = branch switch { 0 => Jade, 1 => Paper, 2 => Warning, _ => Gold };
        int icon = branch == 3 ? 4 : branch;
        Emblem(icon, x - 56, 232, pigment, Gold, Ink, .88f);
        Title(x - 22, 243, T(Tools[icon]), 34, pigment, max: 125);
        if (Finished)
            Text(x, 565, T("hud.workshop.kills", battle.KillCounts[branch]), 15, Pale, true, max: 211);
        else
            Text(x, 565, T(branch switch {
                0 => "hud.workshop.type", 1 => "hud.workshop.shears", 2 => "hud.workshop.wax", _ => "hud.workshop.seal"
            }), 14, Pale, true, max: 211);

        for (int side = 1; side <= 2; side++)
        {
            float split = NodeBox(index + side).GetCenter().X;
            Color top = Owned(index) ? Jade : Edge;
            Color bottom = Owned(index + side) ? Jade : Edge;
            Cut(x, 319, split, 360, top, 2);
            Cut(split, 360, split, 379, top, 3);
            Cut(split, 425, split, 440, bottom, 3);
            Cut(split, 440, x, 486, bottom, 2);
            Diamond(split, 358, 7, top);
            Diamond(split, 441, 7, bottom);
        }
        for (int i = index; i < index + 4; i++)
        {
            Plate node = Defense.PrintTree.Nodes[i];
            Rect2 box = NodeBox(i);
            bool owned = Owned(i), active = i == FocusNode, available = (node.Requires & plates) == node.Requires;
            Color text = active ? Ink : available ? Pale : Faded;
            if (active || hover == i + 20 || (available && !owned))
                Surface(box, i + 20, active);
            else
            {
                // Cut plates sit flush with the board. Locked plates still open for inspection.
                var fill = owned ? Ink.Lerp(Teal, .6f) : Ink;
                Block(box, fill, owned ? Jade : Edge, false);
            }
            var center = box.GetCenter();
            Text(center.X, center.Y - 3, T(node.Name), 16, text, true, max: box.Size.X - 8);
            string cost = owned ? T("hud.workshop.cut") : available ? T("hud.workshop.cost", node.Cost) : T("hud.workshop.locked");
            Color price = available ? bank >= node.Cost ? Gold : Warning : Faded;
            Tag(center.X + (owned ? 7 : 0), center.Y + 17, cost, active ? Ink : owned ? Jade : price,
                true, box.Size.X - (owned ? 31 : 8));
            if (owned)
            {
                float size = active && !reduced ? 1 + stampPulse * stampPulse * .62f : 1;
                var origin = center + new Vector2(-34, 11);
                DrawPolyline([origin + new Vector2(-6, 0) * size, origin + new Vector2(-2, 5) * size,
                    origin + new Vector2(7, -5) * size], active ? Rust : Jade, 3 * size, true);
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
        static void CheckLine(string role, string text, Font face, float available)
        {
            float measured = face.GetStringSize(text, fontSize: 12).X;
            if (measured > available || text.Contains('\n'))
                throw new InvalidOperationException(
                    $"Shorten {role} in {Culture.Name}. Measured {measured}px, expected one line within {available}px.");
        }
        CheckLine("hud.workshop.timing", T("hud.workshop.timing"), body, 258);
        for (int i = 0; i < 4; i++)
            CheckLine(Tools[i], T("hud.hint.shortfall", T(Tools[i]), Siege.Cost((Gear)(i + 1))), body, 554);
        for (int i = 0; i < Defense.PrintTree.Nodes.Length; i++)
        {
            Plate node = Defense.PrintTree.Nodes[i];
            float width = NodeBox(i).Size.X;
            CheckLine(node.Name, T(node.Name), bold, width - 8);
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
        Block(new(953, 100, 279, 454), Ink, Brass);
        Frame(new(958, 105, 269, 444), Teal, 1, 6);
        DrawCircle(new(1093, 158), 45, Teal, true, -1, true);
        DrawCircle(new(1093, 158), 48, Brass, false, 1, true);
        for (int side = -1; side <= 1; side += 2)
        {
            float edge = 1093 + 49 * side;
            Cut(edge, 158, edge + side * 56, 158, Brass, 1);
            Diamond(edge + side * 57, 158, 5, Gold);
        }
        int icon = index < 12 ? index / 4 : 4;
        Emblem(icon, 1093, 158, Pale, Gold, Teal, 1.48f);
        Tag(1093, 226, T("hud.workshop.number", T(Tools[icon]).ToUpper(Culture), index + 1), Gold, true, 245);
        Title(1093, 271, T(node.Name), 40, Pale, true, 240);
        string effect = T(node.Effect);
        int fontSize = LargeText ? 20 : 17;
        while (fontSize > MinEffectSize && !EffectFits(effect, fontSize)) fontSize--;
        DrawMultilineString(body, new(1093 - EffectWidth / 2, 301), effect, HorizontalAlignment.Center,
            EffectWidth, fontSize, 4, Paper);
        Cut(979, 368, 1208, 368, Edge, 1);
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
        else DrawRect(Purchase, Teal);
        string action = owned ? "hud.workshop.purchased" : !available ? "hud.workshop.unavailable" :
            buy ? "hud.workshop.buy" : "hud.workshop.insufficient";
        Text(1093, 510, T("hud.workshop.action", T(action), node.Cost), 17, buy ? Ink : Pale, true, max: 214);
        Text(1093, 575, T("hud.workshop.timing"), 14, Paper, true, max: 258);
    }

    private void Footer()
    {
        if (Cleared > 0) Surface(Editions, 10);
        Title(87, 644, T("hud.edition.title", Numerals[NextEdition]), 32, Pale, max: 132);
        Tag(274, 639, T(Cleared > 0 ? "hud.edition.cycle" : "hud.edition.base"), Jade, true, 102);
        string edition = NextEdition == 1 ? T("hud.edition.standard")
            : T("hud.edition.bonuses", Defense.PrintTree.HealthBonus(NextEdition), Defense.PrintTree.WinBonus(NextEdition));
        Text(365, 625, edition, 18, Pale, max: 566);
        string status = Cleared == 0 ? T("hud.edition.unlock") :
            Cleared == Defense.PrintTree.MaxEdition ? T("hud.edition.complete") :
            T("hud.edition.status", Numerals[Cleared], Numerals[Cleared + 1]);
        Text(365, 647, notice.Length > 0 ? notice : status, 15, Jade, max: 570);
        if (Hints) Text(365, 670, T("hud.workshop.controls"), 14, Faded, max: 570);
        bool canBuy = Defense.PrintTree.CanBuy(plates, FocusNode, bank);
        Surface(ReturnButton, Finished ? 8 : 9, primary: !canBuy);
        Text(987, 642, T(Finished ? "hud.workshop.new_siege" : "hud.workshop.return"), 20, canBuy ? Pale : Ink, max: 168);
        Key(1166, 625, Finished ? "R" : "B", 31);
    }
}
