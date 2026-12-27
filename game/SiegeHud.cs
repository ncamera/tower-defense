using System;
using Defense;
using Godot;
using static Words;

// All interactive geometry shares the 1280 by 720 logical canvas with Hit.
public partial class SiegeHud : Control
{
    public bool HighContrast { get; set; }
    public bool LargeText { get; set; }
    public bool Hints { get; set; } = true;
    public Vector2 Pointer { get; set; }
    internal FrameMeter? Meter { get; set; }
    internal CombatClock Clock { get; set; } = new(100);
    private Color Ink => HighContrast ? Colors.Black : new(0x182336ffu);
    private Color Paper => HighContrast ? Colors.White : new(0xf2e5c9ffu);
    private Color Pale => HighContrast ? Colors.White : new(0xfff8e7ffu);
    private Color Blue => HighContrast ? new(0x002557ffu) : new(0x284d73ffu);
    private Color Rust => HighContrast ? new(0x731209ffu) : new(0x95382bffu);
    private Color Faded => HighContrast ? Colors.Black : new(0x474642ffu);
    private static readonly Color Red = new("bb5036"), Gold = new("ecb64d"), Light = new("d9cdb5");
    private static readonly Rect2 Menu = new(1124, 14, 136, 48),
        ActionBox = new(1000, 634, 260, 72), AimMode = new(828, 634, 158, 72),
        Cancel = new(853, 598, 116, 29), BookButton = new(935, 14, 174, 48),
        ReturnButton = new(962, 603, 263, 64), Editions = new(68, 603, 269, 64),
        Purchase = new(979, 477, 229, 54), ProofBanner = new(501, 85, 278, 30);
    private static Rect2 Card(int i) => new(20 + i * 202, 634, 190, 72);
    private static Rect2 ProofCard(int i) => new(335 + i * 205, 84, 198, 52);
    private static Rect2 NodeBox(int i)
    {
        int x = 161 + i / 4 * 225;
        return (i % 4) switch {
            0 => new(x - 75, 272, 150, 56),
            1 => new(x - 105, 371, 102, 60),
            2 => new(x + 3, 371, 102, 60),
            _ => new(x - 77, 477, 154, 62)
        };
    }

    private static readonly string[] Tools = ["hud.tool.type", "hud.tool.shears", "hud.tool.wax", "hud.tool.press", "hud.tool.seal"];
    private static readonly string[] Traits = ["hud.trait.ricochet", "hud.trait.pierce", "hud.trait.ignite"];
    private static readonly string[] Numerals = ["", "I", "II", "III", "IV"];
    private FontVariation body = null!, bold = null!, label = null!, gothic = null!;
    private Siege battle = null!;
    private Gear selected;
    private int hoverPad, aimPad, hover, bank, oldGold, oldKills, oldHp, oldBank, oldReward, plates;
    private bool sweep, paused, reduced, strikeReady, muted;
    private string notice = "";
    private float goldPulse, inkPulse, hitPulse, killPulse, readyPulse, stampPulse;
    private readonly float[] focus = new float[37];
    private bool Finished => battle.Phase is Stage.Won or Stage.Lost;
    private bool InBook => Book || Finished;
    private bool CanOpen => battle.Phase == Stage.Day && battle.Night == 1;
    private ulong? resultsReadyAt;
    public bool InstantResults { get; set; }
    public bool SessionOnly { get; set; }
    public bool Book { get; set; }
    public int FocusNode { get; set; }
    public int Cleared { get; set; }
    public int NextEdition { get; set; } = 1;
    public bool ResultsReady => InstantResults || (resultsReadyAt is ulong ready && Time.GetTicksMsec() >= ready);

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        body = PrintFonts.Body();
        bold = PrintFonts.Body(700);
        label = PrintFonts.Body(600);
        label.SpacingGlyph = 1;
        gothic = PrintFonts.Display(790);
    }

    public int Hit(Vector2 pos)
    {
        if (battle == null) return -1;
        if (Meter is { Visible:true } meter && meter.Bounds.HasPoint(pos)) return -1;
        if (Menu.HasPoint(pos)) return 17;
        if (!Finished && CanOpen && BookButton.HasPoint(pos)) return 9;
        if (InBook)
        {
            if (Finished && !ResultsReady) return -1;
            if (ReturnButton.HasPoint(pos)) return Finished ? 8 : 9;
            if (Editions.HasPoint(pos) && Cleared > 0) return 10;
            if (Purchase.HasPoint(pos) && Defense.PrintTree.CanBuy(plates, FocusNode, bank)) return 36;
            for (int i = 0; i < Defense.PrintTree.Nodes.Length; i++)
                if (NodeBox(i).HasPoint(pos)) return i + 20;
            return -1;
        }
        if (ActionBox.HasPoint(pos)) return aimPad >= 0 ? -1 : 5;
        if (battle.Phase == Stage.Night && battle.Proof > 0 && ProofBanner.Grow(2).HasPoint(pos)) return -1;
        if (battle.Phase == Stage.Day)
        {
            for (int i = 0; i < 4; i++)
                if (Card(i).HasPoint(pos)) return i == 3 && battle.Night == 3 ? -1 : i + 1;
            if (aimPad >= 0 && Cancel.HasPoint(pos)) return 13;
            if (AimMode.HasPoint(pos) && selected != Gear.Mill) return 12;
            if (battle.Night > 1)
            {
                for (int i = 0; i < 3; i++)
                    if (ProofCard(i).HasPoint(pos)) return i + 14;
                if (new Rect2(159, 82, 790, 56).HasPoint(pos)) return -1;
            }
        }
        return paused || pos.Y >= 596 || pos.Y < 80 ? -1 : 0;
    }

    public void Display(Siege s, Gear selected, int hoverPad, int aimPad, bool sweep, bool paused,
        bool muted, bool reduced, int embers, int plates, string notice, float dt)
    {
        if (s != battle)
        {
            resultsReadyAt = null;
            goldPulse = inkPulse = hitPulse = killPulse = readyPulse = 0;
            stampPulse = battle != null && Book && plates != this.plates ? 1 : 0;
            Array.Clear(focus);
        }
        else
        {
            float Fade(float value) => Mathf.Max(0, value - dt * 3.5f);
            goldPulse = s.Gold != oldGold ? 1 : Fade(goldPulse);
            killPulse = s.Kills > oldKills ? 1 : Fade(killPulse);
            inkPulse = embers != oldBank || s.Reward != oldReward ? 1 : Fade(inkPulse);
            hitPulse = s.Hp < oldHp ? 1 : Fade(hitPulse);
            readyPulse = s.StrikeLeft == 0 && !strikeReady ? 1 : Fade(readyPulse);
            stampPulse = plates != this.plates ? 1 : Fade(stampPulse);
        }
        (oldGold, oldKills, oldHp, oldBank, oldReward) = (s.Gold, s.Kills, s.Hp, embers, s.Reward);
        strikeReady = s.StrikeLeft == 0;
        (battle, this.selected, this.hoverPad, this.aimPad, this.sweep) = (s, selected, hoverPad, aimPad, sweep);
        (this.paused, this.reduced, this.muted) = (paused, reduced, muted);
        (bank, this.plates, this.notice) = (embers, plates, notice);
        var mouse = Pointer;
        if (!InBook || mouse != lastMouse || (nav == 36 && !Defense.PrintTree.CanBuy(plates, FocusNode, bank))) nav = 0;
        lastMouse = mouse;
        hover = paused ? -1 : nav != 0 ? nav : Hit(mouse);
        for (int i = 1; i < focus.Length; i++)
            focus[i] = Mathf.MoveToward(focus[i], hover == i ? 1 : 0, reduced ? 1 : dt * 12);
        QueueRedraw();
    }

    public override void _Draw()
    {
        if (battle == null) return;
        if (InBook)
        {
            if (Finished) resultsReadyAt ??= Time.GetTicksMsec() + 300;
            WorkshopPage();
        }
        else
        {
            Sheet(625, 720, Paper);
            if (battle.Phase == Stage.Day) BuildTray();
            else NightTray();
        }
        Header();
    }

    private void Header()
    {
        bool day = battle.Phase == Stage.Day;
        Sheet(0, 76, Paper);
        DrawRect(new(0, 0, 238, 76), Ink);
        Eye(38, 38, Paper, Gold, .98f);
        Title(75, 38, T(day ? "hud.header.day" : "hud.header.night", battle.Night), 31, Pale, max: 151);
        Tag(76, 60, T("hud.header.edition", Numerals[battle.Edition]), Gold, max: 152);
        Cut(237, 0, 236, 75, Rust, 3);
        Tag(264, 32, T("hud.header.gate"), Faded, max: 79);
        Text(400, 33, T("hud.header.integrity", battle.Hp, Siege.MaxHp), 17, Ink.Lerp(Rust, hitPulse), true, max: 90);
        Bar(264, 46, 174, (float)battle.Hp / Siege.MaxHp, battle.Hp < 18 ? Rust : Blue, 9);
        Rule(462);
        int left = battle.Count - battle.Spawned + battle.Horde.Count;
        Tag(533, 29, T(day ? "hud.header.incoming" : "hud.header.remaining"), Faded, true, 130);
        Text(533, 57, T("hud.header.count", left), 22, Ink, true);
        Rule(605);
        Tag(666, 29, T("hud.header.slain"), Faded, true, 110);
        Text(666, 57, T("hud.header.count", battle.Kills), 22 + Pop(killPulse, 1), Ink, true);
        Rule(727);
        Tag(778, 29, T("hud.header.gold"), Faded, true, 86);
        Coin(753, 49, 9 + Pop(goldPulse));
        Text(793, 57, battle.Gold.ToString(Culture), 22 + Pop(goldPulse, 1), Ink, true, max: 58);
        Rule(830);
        bool canToggle = CanOpen && !Finished;
        float x = canToggle ? 883 : 959;
        int pending = Finished ? 0 : battle.Reward;
        string balance = pending > 0 ? T("hud.header.pending", bank, pending) : T("hud.header.count", bank);
        Tag(x, 29, T(SessionOnly ? "hud.header.unsaved" : "hud.header.ink"), SessionOnly ? Rust : Faded, true, canToggle ? 94 : 200);
        Text(x, 57, balance, 22 + Pop(inkPulse, 1), Blue, true, max: canToggle ? 91 : 210);
        if (canToggle)
        {
            Surface(BookButton, 9, Book);
            Text(1000, 44, T(Book ? "hud.action.close" : "hud.action.workshop"), 17, Book ? Pale : Ink, true, max: 111);
            Key(1069, 27, "B", 26);
        }
        Surface(Menu, 17);
        if (muted)
        {
            DrawColoredPolygon([new(1138, 34), new(1143, 34), new(1149, 29), new(1149, 47),
                new(1143, 42), new(1138, 42)], Ink);
            Cut(1137, 48, 1156, 28, Rust, 3);
        }
        else for (int i = 0; i < 3; i++) Cut(1138, 31 + i * 7, 1156, 31 + i * 7, Ink);
        Text(1205, 44, T("hud.action.menu"), 17, Ink, true, max: 88);
    }

    private void Rule(float x) => Cut(x, 17, x - 1, 59, Faded.Lerp(Paper, .6f), 1);

    private void Hint(string message)
    {
        if (notice.Length > 0) message = notice;
        else if (!Hints) return;
        if (message.Length == 0) return;
        float x = aimPad >= 0 ? 552 : 640;
        float width = Math.Min(body.GetStringSize(message, fontSize: LargeText ? 18 : 15).X + 40, aimPad >= 0 ? 572 : 970);
        Block(new(x - width / 2, 597, width, 30), Ink, Ink, false);
        Text(x, 618, message, 15, Pale, true, body, max: width - 18);
    }

    private void BuildTray()
    {
        bool aiming = aimPad >= 0, press = selected == Gear.Mill;
        bool occupied = hoverPad >= 0 && battle.Buildings[hoverPad] != Gear.Empty;
        string help = aiming ? "hud.hint.aim"
            : occupied ? battle.Buildings[hoverPad] == Gear.Mill ? "hud.hint.sell_press" : "hud.hint.reaim"
            : press ? "hud.hint.place_press"
            : "hud.hint.place";
        Hint(hover switch {
            1 => T(Owned(1) ? "hud.hint.type_upgraded" : "hud.hint.type"),
            2 => T("hud.hint.shears"),
            3 => T("hud.hint.wax"),
            4 => T("hud.hint.press", Siege.MillBonus),
            9 => T("hud.hint.workshop"),
            12 => T(sweep ? "hud.hint.fixed" : "hud.hint.sweep"),
            >= 14 and <= 16 => ProofEffect(hover - 13),
            _ when battle.Night == 3 && Card(3).HasPoint(Pointer) => T("hud.hint.final_night"),
            _ => T(help)
        });
        if (aiming)
        {
            Surface(Cancel, 13);
            Text(911, 619, T("hud.action.cancel"), 15, Ink, true, max: 104);
        }
        if (battle.Night > 1) Proofs();
        for (int i = 0; i < 4; i++)
        {
            var gear = (Gear)(i + 1);
            var box = Card(i);
            bool active = selected == gear;
            int price = Siege.Cost(gear);
            float x = box.Position.X, y = box.Position.Y;
            if (gear == Gear.Mill && battle.Night == 3)
            {
                Emblem(i, x + 28, y + 35, Faded, Faded, Paper, .91f);
                Text(x + 56, y + 30, T(Tools[i]), 19, Faded, max: 125);
                Text(x + 56, y + 56, T("hud.trait.closed"), 15, Faded, max: 125);
                continue;
            }
            Color face = Surface(box, i + 1, active);
            Color letters = active ? Pale : Ink;
            Emblem(i, x + 28, y + 35, letters, active ? Gold : Rust, face, .91f);
            Text(x + 56, y + 30, T(Tools[i]), 19, letters, max: 92);
            Key(x + 155, y + 10, (i + 1).ToString(Culture));
            Coin(x + 64, y + 50, 7);
            Text(x + 76, y + 56, price.ToString(Culture), 15, battle.Gold >= price ? letters : active ? Gold : Rust);
            string trait = gear == Gear.Mill ? T("hud.trait.income", Siege.MillBonus) : T(Traits[i]);
            Text(x + 106, y + 56, trait, 14, letters, max: 80);
        }
        if (!press)
        {
            Surface(AimMode, 12);
            Tag(842, 659, T("hud.aim.title"), Faded, max: 76);
            Key(930, 644, T("hud.key.tab"), 43);
            Text(842, 689, T(sweep ? "hud.aim.sweeping" : "hud.aim.fixed"), 18, Ink, max: 136);
        }
        else Text(905, 676, T("hud.aim.passive"), 18, Faded, true, max: 140);
        ActionButton();
    }

    private string ProofEffect(int proof) => proof == 3 && Clock.SpeedPercent != 100
        ? T("hud.proof.night_shift_time", Clock.Seconds(180))
        : T(Defense.PrintTree.ProofEffects[proof]);

    private void Proofs()
    {
        Block(new(159, 84, 170, 52), Ink, Ink, false);
        Tag(244, 105, T("hud.proof.optional"), Gold, true, 159);
        Text(244, 126, T("hud.proof.duration"), 14, Pale, true, max: 160);
        for (int i = 0; i < 3; i++)
        {
            var box = ProofCard(i);
            float x = box.GetCenter().X;
            bool active = battle.Proof == i + 1;
            Surface(box, i + 14, active);
            Text(x, 105, T(Defense.PrintTree.ProofNames[i + 1]), 16, active ? Pale : Ink, true, max: 182);
            Text(x, 126, ProofEffect(i + 1), 14, active ? Pale : Ink, true, max: 187);
        }
    }

    private void NightTray()
    {
        Hint("");
        Tag(34, 657, T("hud.rider.title"), Faded, max: 128);
        Text(34, 688, T("hud.rider.automatic"), 18, Ink, max: 130);
        string movement = MovementKeys;
        for (int i = 0; i < 4; i++) Key(169 + i * 31, 658, movement[i].ToString(), 26);
        Cut(304, 643, 303, 695, Light);
        Eye(353, 668, Pale, strikeReady ? Rust : Faded, 1 + Pop(readyPulse) * .05f);
        Tag(397, 655, T("hud.seal.title"), Faded, max: 90);
        Bar(502, 646, 172, 1 - (float)battle.StrikeLeft / battle.StrikeTicks, strikeReady ? Blue : Rust);
        Text(397, 681, strikeReady ? T("hud.seal.ready") : T("hud.seal.recharge", Clock.Countdown(battle.StrikeLeft)),
            19, strikeReady ? Blue : Ink, max: 290);
        Text(397, 704, T("hud.seal.hint"), 14, Faded, max: 290);
        Cut(706, 643, 707, 695, Light);
        int damage = battle.GateDanger;
        if (damage > 0) DrawRect(new(724, 643, 5, 52), Rust);
        Tag(743, 657, T("hud.gate.threat"), damage > 0 ? Rust : Faded, max: 236);
        Text(743, 688, damage > 0 ? T("hud.gate.damage", damage) : T("hud.gate.clear"), 19,
            damage > 0 ? Rust : Blue, max: 239);
        if (battle.Proof > 0)
        {
            Block(ProofBanner, Ink, Ink, false);
            Tag(640, 105, T("hud.proof.active", T(Defense.PrintTree.ProofNames[battle.Proof]).ToUpper(Culture)), Gold, true, 262);
        }
        ActionButton();
    }

    private void ActionButton()
    {
        bool day = battle.Phase == Stage.Day;
        if (day && aimPad >= 0)
        {
            Text(ActionBox.GetCenter().X, 677, T("hud.action.aim_first"), 18, Faded, true, max: 240);
            return;
        }
        bool noProof = day && battle.Night > 1 && battle.Proof == 0;
        Surface(ActionBox, 5, primary: day);
        if (!day)
        {
            Cut(1024, 659, 1024, 677, Ink, 5);
            Cut(1034, 659, 1034, 677, Ink, 5);
        }
        else DrawColoredPolygon([new(1023, 658), new(1038, 668), new(1023, 678)], Ink);
        Text(1050, noProof ? 668 : 677, T(day ? "hud.action.start" : "hud.action.pause"), 19, Ink, max: 117);
        if (noProof) Tag(1050, 691, T("hud.action.without_proof"), Rust, max: 119);
        Key(1175, 658, T("hud.key.space"), 72);
    }
}
