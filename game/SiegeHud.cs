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
    private Color Ink => HighContrast ? Colors.Black : new(0x0b2226ffu);
    private Color Paper => HighContrast ? Colors.White : new(0xf5e6c7ffu);
    private Color Pale => HighContrast ? Colors.White : new(0xfff4dbffu);
    private Color Teal => HighContrast ? new(0x102832ffu) : new(0x21494affu);
    private Color Edge => HighContrast ? Colors.White : new(0x537772ffu);
    private Color Jade => HighContrast ? Colors.White : new(0xa2cec0ffu);
    private Color Faded => HighContrast ? Colors.White : new(0xabbfb4ffu);
    private Color Brass => HighContrast ? Gold : new(0xb69258ffu);
    private Color Warning => HighContrast ? new(0xffc99affu) : new(0xff9d7bffu);
    private static readonly Color Rust = new("803325"), Red = new("da5536"), Gold = new("f2bc62");
    private Texture2D landscape = null!;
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
        landscape = GD.Load<Texture2D>("res://LanternPass.png");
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
            Rail(625, 720);
            if (battle.Phase == Stage.Day) BuildTray();
            else NightTray();
        }
        Header();
    }

    private void Header()
    {
        bool day = battle.Phase == Stage.Day;
        Rail(0, 76);
        Horizon(day);
        Title(82, 38, T(day ? "hud.header.day" : "hud.header.night", battle.Night), 31, Pale, max: 157);
        Tag(83, 59, T("hud.header.edition", Numerals[battle.Edition]), Gold, max: 152);
        Rule(246);
        Tag(265, 32, T("hud.header.gate"), Jade, max: 79);
        Text(397, 33, T("hud.header.integrity", battle.Hp, Siege.MaxHp), 18, Pale.Lerp(Warning, hitPulse), true, max: 92);
        Bar(265, 46, 177, (float)battle.Hp / Siege.MaxHp, battle.Hp < 18 ? Warning : Jade, 9);
        Rule(462);
        int left = battle.Count - battle.Spawned + battle.Horde.Count;
        Tag(536, 28, T(day ? "hud.header.incoming" : "hud.header.remaining"), Jade, true, 130);
        Text(536, 56, T("hud.header.count", left), 22, Pale, true);
        Tag(658, 28, T("hud.header.slain"), Jade, true, 108);
        Text(658, 56, T("hud.header.count", battle.Kills), 22 + Pop(killPulse, 1), Pale, true);
        Rule(722);
        Tag(778, 28, T("hud.header.gold"), Jade, true, 86);
        Coin(751, 49, 9 + Pop(goldPulse));
        Text(791, 56, battle.Gold.ToString(Culture), 22 + Pop(goldPulse, 1), Gold, true, max: 58);
        bool canToggle = CanOpen && !Finished;
        float x = canToggle ? 883 : 959;
        int pending = Finished ? 0 : battle.Reward;
        string balance = pending > 0 ? T("hud.header.pending", bank, pending) : T("hud.header.count", bank);
        Tag(x, 29, T(SessionOnly ? "hud.header.unsaved" : "hud.header.ink"), SessionOnly ? Warning : Jade, true, canToggle ? 94 : 200);
        Text(x, 57, balance, 22 + Pop(inkPulse, 1), Pale, true, max: canToggle ? 91 : 210);
        if (canToggle)
        {
            Surface(BookButton, 9, Book);
            Text(1000, 44, T(Book ? "hud.action.close" : "hud.action.workshop"), 17, Book ? Ink : Pale, true, max: 111);
            Key(1069, 27, "B", 26);
        }
        Surface(Menu, 17);
        if (muted)
        {
            DrawColoredPolygon([new(1138, 34), new(1143, 34), new(1149, 29), new(1149, 47),
                new(1143, 42), new(1138, 42)], Pale);
            Cut(1137, 48, 1156, 28, Warning, 3);
        }
        else for (int i = 0; i < 3; i++) Cut(1138, 31 + i * 7, 1156, 31 + i * 7, Pale);
        Text(1205, 44, T("hud.action.menu"), 17, Pale, true, max: 88);
    }

    private void Rule(float x, int y = 37)
    {
        Cut(x, y - 20, x, y - 6, Edge, 1);
        Diamond(x, y, 4, Brass);
        Cut(x, y + 6, x, y + 20, Edge, 1);
    }

    private void Hint(string message)
    {
        if (notice.Length > 0) message = notice;
        else if (!Hints) return;
        if (message.Length == 0) return;
        float x = aimPad >= 0 ? 552 : 640;
        float width = Math.Min(body.GetStringSize(message, fontSize: LargeText ? 18 : 15).X + 40, aimPad >= 0 ? 572 : 970);
        Block(new(x - width / 2, 597, width, 30), Ink, Brass, false);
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
            >= 1 and <= 4 when Siege.Cost((Gear)hover) > battle.Gold =>
                T("hud.hint.shortfall", T(Tools[hover - 1]), Siege.Cost((Gear)hover) - battle.Gold),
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
            Text(911, 619, T("hud.action.cancel"), 15, Pale, true, max: 104);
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
                Emblem(i, x + 28, y + 35, Faded, Edge, Ink, .82f);
                Text(x + 56, y + 30, T(Tools[i]), 19, Faded, max: 125);
                Text(x + 56, y + 56, T("hud.trait.closed"), 15, Faded, max: 125);
                continue;
            }
            bool enough = battle.Gold >= price;
            Color face = Surface(box, i + 1, active, dim: !enough && !active);
            Color letters = active ? Ink : Pale;
            Emblem(i, x + 28, y + 35, active || enough ? letters : Faded,
                active ? Rust : enough ? Gold : Edge, face, .86f);
            Text(x + 56, y + 30, T(Tools[i]), 19, letters, max: 92);
            Key(x + 155, y + 10, (i + 1).ToString(Culture));
            Coin(x + 64, y + 50, 7);
            Text(x + 76, y + 56, price.ToString(Culture), 15, enough ? letters : active ? Rust : Warning);
            if (!enough) Cut(x + 74, y + 59, x + 96, y + 59, active ? Rust : Warning, 2);
            string trait = gear == Gear.Mill ? T("hud.trait.income", Siege.MillBonus) : T(Traits[i]);
            Text(x + 106, y + 56, trait, 14, active ? Ink : Jade, max: 80);
        }
        if (!press)
        {
            Surface(AimMode, 12);
            Tag(842, 659, T("hud.aim.title"), Jade, max: 76);
            Key(930, 644, T("hud.key.tab"), 43);
            Text(842, 689, T(sweep ? "hud.aim.sweeping" : "hud.aim.fixed"), 18, Pale, max: 136);
        }
        else Text(905, 676, T("hud.aim.passive"), 18, Faded, true, max: 140);
        ActionButton();
    }

    private string ProofEffect(int proof) => proof == 3 && Clock.SpeedPercent != 100
        ? T("hud.proof.night_shift_time", Clock.Seconds(180))
        : T(Defense.PrintTree.ProofEffects[proof]);

    private void Proofs()
    {
        Block(new(159, 84, 170, 52), Ink, Brass, false);
        Tag(244, 105, T("hud.proof.optional"), Gold, true, 159);
        Text(244, 126, T("hud.proof.duration"), 14, Pale, true, max: 160);
        for (int i = 0; i < 3; i++)
        {
            var box = ProofCard(i);
            float x = box.GetCenter().X;
            bool active = battle.Proof == i + 1;
            Surface(box, i + 14, active);
            Text(x, 105, T(Defense.PrintTree.ProofNames[i + 1]), 16, active ? Ink : Pale, true, max: 182);
            Text(x, 126, ProofEffect(i + 1), 14, active ? Ink : Pale, true, max: 187);
        }
    }

    private void NightTray()
    {
        Hint("");
        Tag(34, 657, T("hud.rider.title"), Jade, max: 128);
        Text(34, 688, T("hud.rider.automatic"), 18, Pale, max: 130);
        string movement = MovementKeys;
        for (int i = 0; i < 4; i++) Key(169 + i * 31, 658, movement[i].ToString(), 26);
        Rule(304, 670);
        Eye(353, 668, Pale, strikeReady ? Gold : Edge, 1 + Pop(readyPulse) * .05f);
        Tag(397, 655, T("hud.seal.title"), Jade, max: 90);
        Bar(502, 646, 172, 1 - (float)battle.StrikeLeft / battle.StrikeTicks, strikeReady ? Gold : Jade);
        Text(397, 681, strikeReady ? T("hud.seal.ready") : T("hud.seal.recharge", Clock.Countdown(battle.StrikeLeft)),
            19, strikeReady ? Gold : Pale, max: 290);
        if (Hints) Text(397, 704, T("hud.seal.hint"), 14, Faded, max: 290);
        Rule(707, 670);
        int damage = battle.GateDanger;
        if (damage > 0)
        {
            // The alert is inked across the rail, without a raised button edge.
            DrawColoredPolygon([new(720, 630), new(987, 630), new(968, 676),
                new(978, 661), new(959, 720), new(720, 720)], Rust);
            Cut(724, 635, 724, 715, Warning, 2);
            Diamond(725, 653, 6, Gold);
        }
        Tag(743, 657, T("hud.gate.threat"), damage > 0 ? Gold : Jade, max: 226);
        Text(743, 688, damage > 0 ? T("hud.gate.damage", damage) : T("hud.gate.clear"), 19, Pale, max: 229);
        if (battle.Proof > 0)
        {
            Block(ProofBanner, Ink, Brass, false);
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
            Cut(1024, 659, 1024, 677, Pale, 5);
            Cut(1034, 659, 1034, 677, Pale, 5);
        }
        else DrawColoredPolygon([new(1023, 658), new(1038, 668), new(1023, 678)], Ink);
        Text(1050, noProof ? 668 : 677, T(day ? "hud.action.start" : "hud.action.pause"), 20, day ? Ink : Pale, max: 117);
        if (noProof) Tag(1050, 691, T("hud.action.without_proof"), Rust, max: 119);
        Key(1175, 658, T("hud.key.space"), 72);
    }
}
