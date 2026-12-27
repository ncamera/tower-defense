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
    private Color Ink => HighContrast ? Colors.Black : new(0x14172effu);
    private Color Paper => HighContrast ? Colors.White : new(0xffe4b0ffu);
    private Color Pale => HighContrast ? Colors.White : new(0xfff4dbffu);
    private Color Teal => HighContrast ? new(0x102832ffu) : new(0x24385affu);
    private Color Edge => HighContrast ? Colors.White : new(0x71829dffu);
    private Color Jade => HighContrast ? Colors.White : new(0x91e4cfffU);
    private Color Faded => HighContrast ? Colors.White : new(0xbec8dfffU);
    private Color Brass => HighContrast ? Gold : new(0xc59657ffu);
    private Color Warning => HighContrast ? new(0xffc99affu) : new(0xff9d7bffu);
    private static readonly Color Rust = new("803325"), Red = new("da5536"), Gold = new("ffca62");
    private Texture2D landscape = null!;
    private static readonly Rect2 Menu = new(1171, 14, 90, 52),
        ActionBox = new(946, 634, 218, 72), AimMode = new(766, 638, 151, 64),
        BookButton = new(980, 14, 182, 52),
        ProofBanner = new(458, 81, 364, 38);
    private static Rect2 Card(int i) => new(140 + i * 155, 638, 149, 64);
    // Leave room for the upper hit circles of the tools on the near edge of the strip.
    private static readonly Rect2 ProofLabel = new(70, 74, 205, 54);
    private static Rect2 ProofCard(int i) => new(282 + i * 229, ProofLabel.Position.Y, 222, ProofLabel.Size.Y);
    private static readonly Rect2 ProofStrip = ProofLabel.Merge(ProofCard(2)).Grow(3);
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
        landscape = GD.Load<Texture2D>("res://BellOrchard.png");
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
            return BookHit(pos);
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
                if (ProofStrip.HasPoint(pos)) return -1;
            }
            if (aimPad < 0 && pos.DistanceTo(new Vector2(1022, 112)) < 32) return 18;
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
            Slab(new(19, 12, 361, 56));
            Horizon(day);
            Title(88, 43, T(day ? "hud.header.day" : "hud.header.night", battle.Night), 28, Pale, max: 106);
            Cut(96, 55, 162, 55, Brass, 1);
            for (int i = 1; i <= 3; i++)
            {
                int x = 96 + (i - 1) * 33;
                Diamond(x, 55, 8, i <= battle.Night ? Gold : Edge);
                if (i != battle.Night) Diamond(x, 55, 5, i < battle.Night ? Jade : Ink);
                if (i == battle.Night) DrawCircle(new(x, 55), 10, Gold, false, 1, true);
            }
            var life = battle.Hp < 18 ? Warning : Jade;
            Gate(217, 39, life.Lerp(Warning, hitPulse));
            Text(299, 39, T("hud.header.integrity", battle.Hp, Siege.MaxHp), 19, Pale, true, max: 115);
            Bar(246, 47, 106, (float)battle.Hp / Siege.MaxHp, life, 5);

            int left = battle.Count - battle.Spawned + battle.Horde.Count;
            Slab(new(533, 12, 214, 56));
            Owl(579, 40);
            Tag(665, 31, T(day ? "hud.header.incoming" : "hud.header.left"), Jade, true, 115);
            Text(665, 55, T("hud.header.count", left), 22, Pale, true, max: 115);
            if (!day) Bar(618, 59, 94, (float)left / battle.Count, Gold);
        }
        else
        {
            Lantern(48, 39, Gold);
            Title(78, 48, T("hud.header.edition", Numerals[battle.Edition]), 30, Pale, max: 301);
            Slab(new(932, 12, 224, 56));
            PriceDrop(962, 40, Gold);
            Tag(1001, 45, T("hud.header.ink"), Jade, true, 58);
            Text(1085, 47, T("hud.header.count", bank), 21 + Pop(inkPulse), Pale, true, max: 108);
        }

        if (SessionOnly)
        {
            Slab(new(392, 22, 127, 34));
            Tag(455, 44, T("hud.header.unsaved"), Warning, true, 112);
        }
        if (day && !InBook)
        {
            int x = CanOpen ? 895 : 1080;
            Slab(new(x - 76, 12, 152, 56));
            Coin(x - 40, 40, 15 + Pop(goldPulse, 2));
            Tag(x + 18, 32, T("hud.header.gold"), Gold, true, 80);
            Text(x + 18, 56, T("hud.header.count", battle.Gold), 22, Pale, true, max: 83);
        }
        if (CanOpen && !InBook)
        {
            Enamel(BookButton, 9);
            BookIcon(1006, 40, Paper);
            Text(1075, 36, T("hud.action.workshop"), 17, Pale, true, max: 100);
            PriceDrop(1031, 51, Jade);
            Tag(1064, 56, T("hud.header.ink"), Jade, true, 48);
            Text(1117, 56, T("hud.header.count", bank), 16, Pale, true, max: 62);
            Key(1128, 20, "B", 24);
        }
        Enamel(Menu, 17);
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

    // Details stay available without permanent labels or a second layer of buttons.
    private string Inspect()
    {
        if (hover == 17) return T(battle.Phase == Stage.Day ? "hud.action.menu" : "hud.action.pause");
        if (hover == 9) return T("hud.hint.workshop");
        if (Pointer.Y is >= 14 and <= 66 && Pointer.X >= 19)
        {
            if (Pointer.X < 194) return T("hud.header.edition", Numerals[battle.Edition]);
            if (Pointer.X < 380) return T("hud.header.gate");
            if (Pointer.X is >= 533 and <= 747)
                return battle.Phase == Stage.Day ? T("hud.header.incoming") :
                    T("hud.header.remaining", battle.Kills, battle.Reward);
            if (battle.Phase == Stage.Day && Math.Abs(Pointer.X - (CanOpen ? 895 : 1080)) < 76) return T("hud.header.gold");
        }
        return "";
    }

    private void Hint(string message, bool essential = false)
    {
        if (notice.Length > 0) message = notice;
        else if (!Hints && !essential) return;
        if (message.Length == 0) return;
        float width = Math.Min(body.GetStringSize(message, fontSize: LargeText ? 19 : 16).X + 56, 790);
        Slab(new(640 - width / 2, 594, width, 34));
        Text(640, 617, message, 16, Pale, true, body, max: width - 42);
    }

    private void BuildTray()
    {
        bool aiming = aimPad >= 0, press = selected == Gear.Mill;
        bool occupied = hoverPad >= 0 && battle.Buildings[hoverPad] != Gear.Empty;
        bool proof = hover is >= 14 and <= 16;
        bool armed = Array.Exists(battle.Buildings, gear => gear is not (Gear.Empty or Gear.Mill));
        bool needsSale = battle.Night == 1 && !armed && battle.Gold < Siege.Cost(Gear.Repeater);
        string help = hover switch
        {
            >= 1 and <= 4 when needsSale => T("menu.notice.gold"),
            >= 1 and <= 4 when Siege.Cost((Gear)hover) > battle.Gold =>
                T("hud.hint.shortfall", T(Tools[hover - 1]), Siege.Cost((Gear)hover) - battle.Gold),
            1 => T(Owned(1) ? "hud.hint.type_upgraded" : "hud.hint.type"),
            2 => T("hud.hint.shears"),
            3 => T("hud.hint.wax"),
            4 => T("hud.hint.press", Siege.MillBonus),
            12 => T(sweep ? "hud.hint.fixed" : "hud.hint.sweep"),
            >= 14 and <= 16 => T(Defense.PrintTree.ProofNames[hover - 13]),
            _ when battle.Night == 3 && Card(3).HasPoint(Pointer) => T("hud.hint.final_night"),
            5 when battle.Night > 1 && battle.Proof == 0 => T("hud.action.without_proof"),
            0 when aiming => T("hud.hint.aim"),
            _ when occupied => T(battle.Buildings[hoverPad] == Gear.Mill ? "hud.hint.sell_press" : "hud.hint.reaim"),
            _ when needsSale && hoverPad >= 0 => T("menu.notice.gold"),
            _ when hoverPad >= 0 && Siege.Cost(selected) > battle.Gold =>
                T("hud.hint.shortfall", T(Tools[(int)selected - 1]), Siege.Cost(selected) - battle.Gold),
            _ when hoverPad >= 0 => T(press ? "hud.hint.place_press" : "hud.hint.place"),
            _ => Inspect()
        };
        if (Hints && help.Length == 0 && battle.Night == 1)
        {
            help = aiming ? T("hud.hint.aim") :
                needsSale ? T("menu.notice.gold") :
                battle.Gold < Siege.Cost(Gear.Repeater) ? T("hud.action.start") :
                armed ? T("hud.hint.begin") : press ? T("hud.hint.place_press") : T("hud.hint.opening");
        }
        Hint(help, proof);
        if (battle.Night > 1) Proofs();

        Sprig(143, 671, -1);
        Sprig(1160, 671, 1);
        for (int i = 0; i < 4; i++)
        {
            var gear = (Gear)(i + 1);
            var box = Card(i);
            bool active = selected == gear;
            bool closed = gear == Gear.Mill && battle.Night == 3;
            int price = Siege.Cost(gear);
            bool enough = battle.Gold >= price;
            float x = box.Position.X, y = box.GetCenter().Y;
            Color letters = active ? Ink : closed || !enough ? Faded : Pale;
            Enamel(box, i + 1, active, closed || !enough);
            float lift = reduced ? 0 : focus[i + 1] * 2;
            float kick = active && !reduced ? Mathf.Sin(Mathf.Pi * Mathf.Min(toolAge / .23f, 1)) : 0;
            Vector2 center = new(x + 34, y - lift);
            DrawCircle(center, 27, Ink, true, -1, true);
            DrawCircle(center, 26, active ? Rust : Brass, false, 1.5f, true);
            if (i < 3)
            {
                Relic(i, center.X, center.Y, 51 + kick * 4);
                PlateCrest(i, center.X, box.Position.Y);
            }
            else PressEmblem(center, active ? Pale : letters, kick);
            Text(x + 66, y - 3, T(Tools[i]), 19, letters, max: 76);
            if (closed) { Cut(x + 70, y + 14, x + 90, y + 14, Faded); continue; }
            Coin(x + 74, y + 15, 8);
            Text(x + 86, y + 21, price.ToString(Culture), 17, enough ? active ? Ink : Gold : active ? Rust : Warning);
            if (!enough) Cut(x + 86, y + 24, x + 105, y + 24, active ? Rust : Warning);
            Key(x + 115, y + 3, (i + 1).ToString(Culture), 24);
        }
        if (!press)
        {
            Enamel(AimMode, 12);
            AimGlyph(790, 669, sweep);
            Text(860, 666, T(sweep ? "hud.aim.sweeping" : "hud.aim.fixed"), 16, Pale, true, max: 101);
            Key(839, 673, T("hud.key.tab"), 42);
        }
        ActionButton();
    }


    private string ProofEffect(int proof) => proof == 3 && Clock.SpeedPercent != 100
        ? T("hud.proof.night_shift_time", Clock.Seconds(180))
        : T(Defense.PrintTree.ProofEffects[proof]);

    private void ProofText(Rect2 box, string message, Color tint)
    {
        int size = LargeText ? 19 : 17;
        Vector2 bounds;
        do
        {
            bounds = bold.GetMultilineStringSize(message, HorizontalAlignment.Center, box.Size.X, size);
            if (bounds.Y <= box.Size.Y && bounds.X <= box.Size.X || size == 12) break;
            size--;
        } while (true);
        float baseline = box.GetCenter().Y - bounds.Y / 2 + bold.GetAscent(size);
        DrawMultilineString(bold, new(box.Position.X, Mathf.Round(baseline)), message,
            HorizontalAlignment.Center, box.Size.X, size, -1, tint);
    }

    private void Proofs()
    {
        Slab(ProofLabel);
        ProofText(ProofLabel.GrowIndividual(-18, -3, -18, -3), T("hud.proof.choose"), Pale);
        for (int i = 0; i < 3; i++)
        {
            var box = ProofCard(i);
            bool active = battle.Proof == i + 1;
            Enamel(box, i + 14, active);
            ProofGlyph(i, box.Position.X + 26, box.GetCenter().Y, active ? Rust : Gold);
            ProofText(box.GrowIndividual(-46, -3, -10, -3), ProofEffect(i + 1), active ? Ink : Pale);
        }
    }

    private static readonly Rect2 SealPlate = new(499, 636, 282, 68);
    private void NightTray()
    {
        bool proof = battle.Proof > 0 && ProofBanner.HasPoint(Pointer);
        bool guide = battle.Night == 1 && phaseAge < 5;
        string message = proof ? T(Defense.PrintTree.ProofNames[battle.Proof]) : SealPlate.HasPoint(Pointer) ? T("hud.seal.hint") : Inspect();
        Hint(guide && message.Length == 0 ? T("hud.hint.night") : message, proof);
        if (Hints && (guide || Pointer.X < 250 && Pointer.Y > 630))
        {
            Slab(new(27, 645, 210, 50));
            Rider(66, 670);
            string movement = MovementKeys;
            for (int i = 0; i < 4; i++) Key(89 + i * 32, 659, movement[i].ToString(), 26);
        }
        Sprig(510, 671, -1);
        Sprig(770, 671, 1);
        Slab(SealPlate);
        Seal(556, 668);
        PlateCrest(3, 556, SealPlate.Position.Y);
        Tag(672, 662, T(Tools[4]), Jade, true, 144);
        Text(672, 687, strikeReady ? T("hud.seal.ready") : T("hud.seal.recharge", Clock.Countdown(battle.StrikeLeft)),
            strikeReady ? 20 : 23, strikeReady ? Gold : Pale, true, max: 168);
        int damage = battle.GateDanger;
        if (damage > 0)
        {
            Rect2 alert = new(964, 643, 298, 54);
            DrawColoredPolygon(Bevel(alert, 16), HighContrast ? Ink : Rust);
            Frame(alert, Warning, 2, 16);
            Gate(1000, 669, Gold);
            Text(1132, 676, T("hud.gate.damage", damage), 18, Pale, true, max: 216);
        }
        if (battle.Proof > 0)
        {
            Slab(ProofBanner);
            ProofGlyph(battle.Proof - 1, 495, 100, Gold, .85f);
            Text(655, 106, ProofEffect(battle.Proof), 17, Pale, true, max: 284);
        }
    }


    private void ActionButton()
    {
        if (aimPad >= 0)
        {
            Enamel(ActionBox, 13);
            Cut(981, 661, 999, 679, Warning, 3);
            Cut(999, 661, 981, 679, Warning, 3);
            Text(1071, 677, T("hud.action.cancel"), 21, Pale, true, max: 120);
            return;
        }
        var face = Gold.Lerp(Pale, focus[5] * .44f);
        DrawColoredPolygon(Bevel(new(ActionBox.Position + Vector2.Down * 4, ActionBox.Size), 18), Rust);
        DrawColoredPolygon(Bevel(ActionBox, 18), face);
        Frame(ActionBox.Grow(-2), Pale, 2, 16);
        Frame(ActionBox.Grow(-6), Rust, 1, 13);
        if (hover == 5) Frame(ActionBox.Grow(-9), Ink, 2, 4);
        float y = 670 - Pop(focus[5]);
        DrawCircle(new(981, y), 18, Ink, true, -1, true);
        DrawCircle(new(989, y - 7), 16, face, true, -1, true);
        Diamond(990, y - 5, 8, Rust);
        Diamond(979, y - 12, 3, Rust);
        Diamond(1000, y + 4, 3, Rust);
        Text(1072, 666, T("hud.action.start"), 21, Ink, true, max: 128);
        Key(1034, 671, T("hud.key.space"), 76);
    }
}
