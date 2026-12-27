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
    private static readonly Rect2 Menu = new(1171, 14, 90, 52),
        ActionBox = new(946, 634, 218, 72), AimMode = new(766, 638, 151, 64),
        BookButton = new(980, 14, 182, 52),
        ReturnButton = new(962, 603, 263, 64), Editions = new(68, 603, 269, 64),
        Purchase = new(979, 477, 229, 54), ProofBanner = new(501, 85, 278, 30);
    private static Rect2 Card(int i) => new(140 + i * 155, 638, 149, 64);
    private static Rect2 ProofCard(int i) => new(335 + i * 205, 84, 198, 52);
    private static Rect2 NodeBox(int i)
    {
        int x = 161 + i / 4 * 225;
        return (i % 4) switch
        {
            0 => new(x - 75, 272, 150, 56),
            1 => new(x - 105, 371, 102, 60),
            2 => new(x + 3, 371, 102, 60),
            _ => new(x - 77, 477, 154, 62)
        };
    }

    private static readonly string[] Tools = ["hud.tool.type", "hud.tool.shears", "hud.tool.wax", "hud.tool.press", "hud.tool.seal"];
    private static readonly string[] Numerals = ["", "I", "II", "III", "IV"];
    private FontVariation body = null!, bold = null!, label = null!, gothic = null!;
    private Siege battle = null!;
    private Gear selected;
    private int hoverPad, aimPad, hover, bank, oldGold, oldHp, oldBank, oldReward, plates;
    private bool sweep, paused, reduced, strikeReady, muted;
    private string notice = "";
    private float goldPulse, inkPulse, hitPulse, readyPulse, stampPulse;
    private float bookAge, plateAge, toolAge, phaseAge;
    private Stage previousPhase;
    private bool wasInBook;
    private int previousNode;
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
        if (Meter is { Visible: true } meter && meter.Bounds.HasPoint(pos)) return -1;
        if (Menu.HasPoint(pos)) return 17;
        if (!InBook && CanOpen && BookButton.HasPoint(pos)) return 9;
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
        if (battle.Phase == Stage.Night && battle.Proof > 0 && ProofBanner.Grow(2).HasPoint(pos)) return -1;
        if (battle.Phase == Stage.Day)
        {
            for (int i = 0; i < 4; i++)
                if (Card(i).HasPoint(pos)) return i == 3 && battle.Night == 3 ? -1 : i + 1;
            if (ActionBox.HasPoint(pos)) return aimPad >= 0 ? 13 : 5;
            if (AimMode.HasPoint(pos) && selected != Gear.Mill) return 12;
            if (battle.Night > 1)
            {
                for (int i = 0; i < 3; i++)
                    if (ProofCard(i).HasPoint(pos)) return i + 14;
                if (new Rect2(333, 82, 614, 56).HasPoint(pos)) return -1;
            }
        }
        return paused || pos.Y >= 594 || pos.Y < 80 ? -1 : 0;
    }

    public void Display(Siege s, Gear selected, int hoverPad, int aimPad, bool sweep, bool paused,
        bool muted, bool reduced, int embers, int plates, string notice, float dt)
    {
        bool enteringBook = Book || s.Phase is Stage.Won or Stage.Lost;
        float Step(float age, bool restart) => reduced ? 1 : restart ? 0 : Math.Min(1, age + dt);
        bookAge = Step(bookAge, enteringBook && !wasInBook);
        plateAge = Step(plateAge, previousNode != FocusNode || !wasInBook);
        toolAge = Step(toolAge, this.selected != selected);
        phaseAge = previousPhase != s.Phase || s != battle ? 0 : phaseAge + dt;
        (previousPhase, wasInBook, previousNode) = (s.Phase, enteringBook, FocusNode);
        if (s != battle)
        {
            resultsReadyAt = null;
            goldPulse = inkPulse = hitPulse = readyPulse = 0;
            stampPulse = battle != null && Book && plates != this.plates ? 1 : 0;
            Array.Clear(focus);
        }
        else
        {
            float Fade(float value) => Mathf.Max(0, value - dt * 3.5f);
            goldPulse = s.Gold != oldGold ? 1 : Fade(goldPulse);
            inkPulse = embers != oldBank || s.Reward != oldReward ? 1 : Fade(inkPulse);
            hitPulse = s.Hp < oldHp ? 1 : Fade(hitPulse);
            readyPulse = s.StrikeLeft == 0 && !strikeReady ? 1 : Fade(readyPulse);
            stampPulse = plates != this.plates ? 1 : Fade(stampPulse);
        }
        (oldGold, oldHp, oldBank, oldReward) = (s.Gold, s.Hp, embers, s.Reward);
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
            if (!reduced && phaseAge < .3f) InkSweep();
            if (battle.Phase == Stage.Day) BuildTray();
            else NightTray();
        }
        Header();
    }

    private void Header()
    {
        bool day = battle.Phase == Stage.Day;
        if (!InBook)
        {
            Slab(new(19, 14, 343, 52));
            Horizon(day);
            Title(83, 46, T(day ? "hud.header.day" : "hud.header.night", battle.Night), 26, Pale, max: 100);
            for (int i = 1; i <= 3; i++)
                Diamond(89 + (i - 1) * 16, 56, i == battle.Night ? 5 : 3, i <= battle.Night ? Gold : Edge);
            var life = battle.Hp < 18 ? Warning : Jade;
            Gate(204, 39, life.Lerp(Warning, hitPulse));
            Text(288, 39, T("hud.header.integrity", battle.Hp, Siege.MaxHp), 17, Pale, true, max: 100);
            Bar(236, 47, 104, (float)battle.Hp / Siege.MaxHp, life, 5);

            int left = battle.Count - battle.Spawned + battle.Horde.Count;
            Slab(new(559, 14, 162, 52));
            Owl(593, 39);
            Text(669, 45, T("hud.header.count", left), 23, Pale, true, max: 78);
            if (!day) Bar(633, 52, 72, (float)left / battle.Count, Gold);
        }
        else
        {
            Lantern(48, 39, Gold);
            Title(78, 48, T("hud.header.edition", Numerals[battle.Edition]), 30, Pale, max: 301);
        }

        if (SessionOnly)
        {
            Slab(new(InBook ? 425 : 735, 22, 114, 34));
            Tag(InBook ? 482 : 792, 44, T("hud.header.unsaved"), Warning, true, 102);
        }
        if (day || InBook) Balance(InBook ? 1092 : CanOpen ? 906 : 1075, InBook);
        if (CanOpen && !InBook)
        {
            Surface(BookButton, 9);
            BookIcon(1006, 40, Pale);
            Text(1074, 46, T("hud.action.workshop"), 17, Pale, true, max: 85);
            Key(1124, 29, "B", 24);
        }
        Surface(Menu, 17);
        if (muted)
        {
            DrawColoredPolygon([new(1183,37),new(1189,37),new(1195,31),new(1195,47),
                new(1189,42),new(1183,42)], Pale);
            Cut(1180, 50, 1200, 27, Warning, 2);
        }
        if (!day && !InBook)
        {
            Cut(1210, 32, 1210, 48, Pale, 4);
            Cut(1219, 32, 1219, 48, Pale, 4);
        }
        else for (int i = 0; i < 3; i++) Cut(1205, 33 + 7 * i, 1225, 33 + 7 * i, Pale);
    }

    private void Balance(float center, bool ink)
    {
        float span = ink ? 110 : 54;
        if (ink) center -= 50;
        Slab(new(center - span, 16, span * 2, 48));
        if (ink)
        {
            PriceDrop(center - span + 25, 39, Gold);
            Tag(center - 48, 45, T("hud.header.ink"), Jade, true, 60);
            Text(center + 46, 47, T("hud.header.count", bank), 21 + Pop(inkPulse), Pale, true, max: 105);
        }
        else
        {
            Coin(center - 29, 40, 11 + Pop(goldPulse, 2));
            Text(center + 13, 47, T("hud.header.count", battle.Gold), 21, Gold, true, max: 62);
        }
    }

    // Details stay available without permanent labels or a second layer of buttons.
    private string Inspect()
    {
        if (hover == 17) return T(battle.Phase == Stage.Day ? "hud.action.menu" : "hud.action.pause");
        if (hover == 9) return T("hud.hint.workshop");
        if (Pointer.Y is >= 14 and <= 66 && Pointer.X >= 19)
        {
            if (Pointer.X < 181) return T("hud.header.edition", Numerals[battle.Edition]);
            if (Pointer.X < 362) return T("hud.header.gate");
            if (Pointer.X is >= 550 and <= 724)
                return battle.Phase == Stage.Day ? T("hud.header.incoming") :
                    T("hud.header.remaining", battle.Kills, battle.Reward);
            if (battle.Phase == Stage.Day && Math.Abs(Pointer.X - (CanOpen ? 906 : 1075)) < 54) return T("hud.header.gold");
        }
        return "";
    }

    private void Hint(string message, bool essential = false)
    {
        if (notice.Length > 0) message = notice;
        else if (!Hints && !essential) return;
        if (message.Length == 0) return;
        float width = Math.Min(body.GetStringSize(message, fontSize: LargeText ? 19 : 16).X + 38, 790);
        Slab(new(640 - width / 2, 594, width, 34));
        Text(640, 617, message, 16, Pale, true, body, max: width - 20);
    }

    private void BuildTray()
    {
        bool aiming = aimPad >= 0, press = selected == Gear.Mill;
        bool occupied = hoverPad >= 0 && battle.Buildings[hoverPad] != Gear.Empty;
        bool proof = hover is >= 14 and <= 16;
        string help = hover switch
        {
            >= 1 and <= 4 when Siege.Cost((Gear)hover) > battle.Gold =>
                T("hud.hint.shortfall", T(Tools[hover - 1]), Siege.Cost((Gear)hover) - battle.Gold),
            1 => T(Owned(1) ? "hud.hint.type_upgraded" : "hud.hint.type"),
            2 => T("hud.hint.shears"),
            3 => T("hud.hint.wax"),
            4 => T("hud.hint.press", Siege.MillBonus),
            12 => T(sweep ? "hud.hint.fixed" : "hud.hint.sweep"),
            >= 14 and <= 16 => ProofEffect(hover - 13),
            _ when battle.Night == 3 && Card(3).HasPoint(Pointer) => T("hud.hint.final_night"),
            5 when battle.Night > 1 && battle.Proof == 0 => T("hud.action.without_proof"),
            0 when aiming => T("hud.hint.aim"),
            _ when occupied => T(battle.Buildings[hoverPad] == Gear.Mill ? "hud.hint.sell_press" : "hud.hint.reaim"),
            _ when hoverPad >= 0 && Siege.Cost(selected) > battle.Gold =>
                T("hud.hint.shortfall", T(Tools[(int)selected - 1]), Siege.Cost(selected) - battle.Gold),
            _ when hoverPad >= 0 => T(press ? "hud.hint.place_press" : "hud.hint.place"),
            _ => Inspect()
        };
        Hint(help, proof);
        if (battle.Night > 1) Proofs();

        Slab(new(132, 633, press ? 633 : 790, 74));
        for (int i = 0; i < 4; i++)
        {
            var gear = (Gear)(i + 1);
            var box = Card(i);
            bool active = selected == gear;
            bool closed = gear == Gear.Mill && battle.Night == 3;
            int price = Siege.Cost(gear);
            bool enough = battle.Gold >= price;
            float x = box.Position.X, y = box.GetCenter().Y;
            if (i > 0) Cut(x - 3, y - 16, x - 3, y + 16, Edge, 1);
            Color letters = active ? Ink : closed || !enough ? Faded : Pale;
            Color face = Ink;
            if (active || hover == i + 1)
                face = Surface(box, i + 1, active);
            float lift = reduced ? 0 : focus[i + 1] * 3;
            float kick = active && !reduced ? Mathf.Sin(Mathf.Pi * Mathf.Min(toolAge / .23f, 1)) : 0;
            Emblem(i, x + 31, y - lift - 3 * kick, letters, active ? Rust : closed ? Edge : Gold, face, 1.04f + kick * .11f, kick);
            Text(x + 62, y - 3, T(Tools[i]), 18, letters, max: 83);
            if (closed) { Cut(x + 66, y + 14, x + 86, y + 14, Faded); continue; }
            Coin(x + 70, y + 15, 7);
            Text(x + 82, y + 21, price.ToString(Culture), 16, enough ? letters : active ? Rust : Warning);
            if (!enough) Cut(x + 82, y + 23, x + 101, y + 23, active ? Rust : Warning);
            Key(x + 113, y + 4, (i + 1).ToString(Culture), 20);
        }
        if (!press)
        {
            Cut(762, 654, 762, 686, Edge, 1);
            if (hover == 12) Surface(AimMode, 12);
            AimGlyph(790, 669, sweep);
            Text(866, 667, T(sweep ? "hud.aim.sweeping" : "hud.aim.fixed"), 16, Pale, true, max: 94);
            Key(845, 673, T("hud.key.tab"), 42);
        }
        ActionButton();
    }


    private string ProofEffect(int proof) => proof == 3 && Clock.SpeedPercent != 100
        ? T("hud.proof.night_shift_time", Clock.Seconds(180))
        : T(Defense.PrintTree.ProofEffects[proof]);

    private void Proofs()
    {
        for (int i = 0; i < 3; i++)
        {
            var box = ProofCard(i);
            float x = box.Position.X;
            bool active = battle.Proof == i + 1;
            Surface(box, i + 14, active);
            ProofGlyph(i, x + 29, 110, active ? Rust : Gold);
            Text(x + 119, 116, T(Defense.PrintTree.ProofNames[i + 1]), 17, active ? Ink : Pale, true, max: 139);
        }
    }

    private static readonly Rect2 SealPlate = new(519, 636, 242, 68);
    private void NightTray()
    {
        bool proof = battle.Proof > 0 && ProofBanner.HasPoint(Pointer);
        Hint(proof ? ProofEffect(battle.Proof) : SealPlate.HasPoint(Pointer) ? T("hud.seal.hint") : Inspect(), proof);
        if (Hints && (battle.Night == 1 && phaseAge < 5 || Pointer.X < 235 && Pointer.Y > 630))
        {
            Slab(new(27, 645, 193, 50));
            Rider(57, 670);
            string movement = MovementKeys;
            for (int i = 0; i < 4; i++) Key(88 + i * 31, 659, movement[i].ToString(), 26);
        }
        Slab(SealPlate);
        Seal(563, 670);
        Text(675, 677, strikeReady ? T("hud.seal.ready") : T("hud.seal.recharge", Clock.Countdown(battle.StrikeLeft)),
            strikeReady ? 19 : 23, strikeReady ? Gold : Pale, true, max: 151);
        int damage = battle.GateDanger;
        if (damage > 0)
        {
            DrawColoredPolygon([new(1000, 646), new(1260, 642), new(1254, 692),
                new(989, 696), new(1001, 682), new(983, 687)], HighContrast ? Ink : Rust);
            Gate(1022, 669, Gold);
            Text(1147, 676, T("hud.gate.damage", damage), 18, Pale, true, max: 196);
        }
        if (battle.Proof > 0)
        {
            Slab(ProofBanner);
            ProofGlyph(battle.Proof - 1, 528, 100, Gold, .75f);
            Text(652, 106, T(Defense.PrintTree.ProofNames[battle.Proof]), 16, Pale, true, max: 202);
        }
    }

    private void ActionButton()
    {
        if (aimPad >= 0)
        {
            Surface(ActionBox, 13);
            Cut(981, 661, 999, 679, Warning, 3);
            Cut(999, 661, 981, 679, Warning, 3);
            Text(1071, 677, T("hud.action.cancel"), 21, Pale, true, max: 120);
            return;
        }
        var face = Gold.Lerp(Pale, focus[5] * .44f);
        DrawColoredPolygon([new(956, 638), new(1164, 634), new(1159, 658), new(1164, 651),
            new(1158, 702), new(946, 706), new(953, 694), new(946, 697)], face);
        Cut(969, 635, 1144, 633, Gold, 1);
        Cut(965, 708, 1136, 704, Brass, 2);
        if (hover == 5) Frame(ActionBox.Grow(-9), Ink, 2, 4);
        float y = 670 - Pop(focus[5]);
        DrawCircle(new(980, y), 15, Ink, true, -1, true);
        DrawCircle(new(986, y - 6), 13, face, true, -1, true);
        Diamond(989, y - 5, 6, Rust);
        Text(1039, 677, T("hud.action.start"), 19, Ink, true, max: 87);
        Key(1088, 659, T("hud.key.space"), 61);
    }
}
