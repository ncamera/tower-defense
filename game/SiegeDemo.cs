using Defense;
using Godot;
using System;
using Vec = System.Numerics.Vector2;

// Reproducible checks and showcase use a disposable profile, even in exported builds.
public partial class Cinderwatch
{
    private bool automated, verify, reel, checkDisplay;
    private int frame;
    private string? capture;
    private string pose = "attack";
    private int capturedAt;

    private void ReadOptions(string[] args)
    {
        string? Value(string flag)
        {
            int i = Array.IndexOf(args, flag);
            return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
        }
        capture = Value("--capture");
        pose = Value("--pose") ?? pose;
        verify = Array.IndexOf(args, "--verify-siege") >= 0;
        checkDisplay = Array.IndexOf(args,"--verify-display") >= 0;
        reel = Array.IndexOf(args, "--reel") >= 0;
        ReadMetrics(args);
        quick = Array.IndexOf(args,"--quick") >= 0;
        automated = verify || reel || capture != null || measuring || checkDisplay;
    }

    private void PrepareDemo()
    {
        sound.Mute(true);
        if (capture != null)
        {
            var args = OS.GetCmdlineUserArgs();
            int index = Array.IndexOf(args,"--speed");
            if (index >= 0 && index+1 < args.Length && int.TryParse(args[index+1],out int percent))
            {
                int speed = Array.IndexOf(Preferences.Speeds,percent);
                if (speed >= 0) prefs.Speed = speed;
            }
            if (Array.IndexOf(args,"--large") >= 0) prefs.Large = true;
            if (Array.IndexOf(args,"--economy") >= 0) prefs.Quality = 0;
            ApplyPreferences();
            RenderingServer.FramePostDraw += Capture;
        }
        if (verify || pose == "day" || checkDisplay) return;
        if (pose == "blueprint")
        {
            selected = Gear.Lance;
            return;
        }
        if (pose is "preview" or "dim" or "bright")
        {
            parent = Page.Cover;
            tab = DisplayTab;
            prefs.Brightness = pose == "dim" ? 75 : pose == "bright" ? 125 : 100;
            ApplyPreferences();
            ShowPage(Page.Options,Sections.Length+5);
            MenuInput(new InputEventKey { Keycode = Key.P, Pressed = true });
            return;
        }
        if (pose == "countdown")
        {
            displayTime = 1;
            ShowPage(Page.Display);
            return;
        }
        if (pose is "menu" or "settings" or "saves" or "help" or "graphics" or "access" or "audio" or "mouse" or "render" or "impact")
        {
            if (pose == "saves")
            {
                profile.SavedUtc = new DateTime(2026,12,27,17,35,0,DateTimeKind.Utc);
                profile.Plates = 1;
                profile.Embers = 1234;
            }
            parent = Page.Cover;
            tab = pose switch { "graphics"=>DisplayTab, "access"=>AccessTab, "audio"=>SoundTab, "mouse"=>MouseTab,
                "render"=>RenderTab, "impact"=>ImpactTab, _=>GameTab };
            if (tab == MouseTab) prefs.CustomPointer = true;
            ShowPage(pose switch { "menu"=>Page.Cover,"saves"=>Page.Saves,"help"=>Page.Help,_=>Page.Options },tab);
            return;
        }
        if (pose == "book")
        {
            profile.Embers = 19;
            profile.Plates = 0x731;
            profile.Cleared = 2;
            hud.NextEdition = 3;
            ResetRun();
            hud.Book = true;
            hud.FocusNode = 11;
            return;
        }
        if (reel || pose == "print")
        {
            profile.Plates = 0xf71f;
            profile.Cleared = 2;
            profile.Embers = 18;
            hud.NextEdition = 3;
            ResetRun();
        }
        if (pose == "danger")
        {
            ToggleStage();
            while (game.GateDanger < 14 && game.Phase == Stage.Night) game.Step(default);
            return;
        }
        if (pose == "loss")
        {
            ToggleStage();
            FinishNight();
            return;
        }
        PlaceOpening();
        if (pose == "layout") return;
        ToggleStage();
        FinishNight();
        if (pose == "proof") return;
        Place(7, Gear.Flame);
        Place(2, Gear.Flame);
        ToggleStage();
        FinishNight();
        if (reel)
        {
            sound.Mute(false);
            selected = Gear.Lance;
            Save();
            ShowPage(Page.Cover);
            frame = -330;
            return;
        }
        Place(3, Gear.Lance);
        Place(6, Gear.Lance);
        ToggleStage();
        if (measuring) return;
        if (pose == "win") FinishNight();
        else
        {
            for (int i = 0; i < 360; i++) game.Step(default);
            if (pose == "pause")
            {
                world.Display(game,-1,-1,0,selected,prefs.Reduced,0);
                ShowPage(Page.Pause);
            }
        }
    }

    private void Place(int pad, Gear gear)
    {
        Vec p = Siege.Pads[pad];
        if (!game.Build(pad, gear, MathF.Atan2(-p.Y, -p.X), false))
            throw new InvalidOperationException($"Cannot build {gear} on {pad}");
    }

    private void PlaceOpening()
    {
        Place(8, Gear.Lance);
        Place(1, Gear.Repeater);
        Place(4, Gear.Mill);
    }

    private void FinishNight()
    {
        for (int i = 0; i < 6000 && game.Phase == Stage.Night; i++)
        {
            if (verify) Advance(default);
            else game.Step(default);
        }
        if (game.Phase == Stage.Night) throw new InvalidOperationException("Night did not end.");
        if (!verify && Finished) BankResult();
    }

    private void DemoFrame()
    {
        frame++;
        if (checkDisplay)
        {
            try { DisplayReplay(); }
            catch (Exception e) { GD.PushError(e.ToString()); GetTree().Quit(1); }
            return;
        }
        if (verify)
        {
            try { CheckInput(); }
            catch (Exception e) { GD.PushError(e.ToString()); GetTree().Quit(1); }
            return;
        }
        if (reel)
        {
            if (frame == -230) { Child(Page.Options); sound.Play(Cue.Page); }
            if (frame == -165) { tab = MouseTab; prefs.CustomPointer = true; ShowPage(Page.Options,tab); sound.Play(Cue.Select); }
            if (frame == -90) { tab = ImpactTab; ShowPage(Page.Options,tab); sound.Play(Cue.Select); }
            if (frame == 0) { ShowPage(Page.Closed); sound.Play(Cue.Page); }
            if (frame < 0) return;
            if (frame == 12) Click(new(1022,129), false);
            if (frame == 24) Click(new(450,108), false);
            if (frame == 55) Click(fx.Point(Siege.Pads[3]), false);
            if (frame == 98) Click(fx.Point(Siege.Pads[6]), false);
            if (frame == 82 || frame == 123) Click(new Vector2(640, 360), false);
            if (frame == 166) ToggleStage();
            // Jump to the real result of the remaining simulation for the workshop shot.
            if (frame == 956)
            {
                sound.Mute(true);
                FinishNight();
                fx.Clear();
                sound.Mute(false);
                sound.Play(game.Phase == Stage.Won ? Cue.Victory : Cue.Defeat);
            }
            if (frame == 1020) Click(new(779,218), false);
            if (frame == 1060) Click(new(1064,407), false);
            if (frame == 1120) Click(new(640,565), false);
            if (frame == 1190) sound.Mute(true);
            if (frame >= 1212) { GetTree().Quit(); return; }
            if (game.Phase == Stage.Night)
            {
                if (frame is 453 or 831) Click(fx.Point(new Vec(-5, 1)), false);
                Advance(frame < 280 ? -Vec.UnitX : Vec.Zero);
            }
            return;
        }
        if (game.Phase != Stage.Night || paused) return;
        if (frame == 13 && pose is not ("danger" or "aim"))
        {
            Vec p = new(-5,1);
            if (game.Strike(p)) { StampEffects(p); fx.Refund(game.StrikeTicks - game.StrikeLeft); }
        }
        Advance(Vec.Zero);
    }

    private void Capture()
    {
        if (++capturedAt != 18) return;
        using var image = GetViewport().GetTexture().GetImage();
        var result = image.SavePng(capture!);
        if (result != Error.Ok) GD.PushError($"Screenshot failed: {result}");
        GetTree().Quit(result == Error.Ok ? 0 : 1);
    }

    public override void _ExitTree()
    {
        foreach (var active in leases) active?.Dispose();
        preferenceLease?.Dispose();
        if (capture != null) RenderingServer.FramePostDraw -= Capture;
    }

    private void CheckInput()
    {
        void Check(bool ok, string message)
        {
            if (!ok) throw new InvalidOperationException(message);
        }
        Vector2 At(int pad) => fx.Point(Siege.Pads[pad]);
        void BookKey(Key key)
        {
            Check(hud.Navigate(key, out int action), "Workshop consumed keyboard action");
            if (action != 0) Command(action);
        }
        switch (frame)
        {
            case 2:
                CheckStudio();
                BreachWorld.VerifyMechanisms();
                SiegeAudio.VerifyMix();
                SiegeFx.VerifyImpressions();
                bool startingMotionLimit = prefs.Reduced;
                Command(6);
                Command(7);
                Check(prefs.Muted && prefs.Reduced != startingMotionLimit, "Accessibility controls");
                Command(7);
                Check(prefs.Reduced == startingMotionLimit, "Restore motion preference");
                Click(new(1020,45), false);
                Command(5);
                Check(hud.Book && game.Phase == Stage.Day, "Workshop blocks launch");
                Check(hud.Hit(new(640,565)) == -1, "No purchase without Ink");
                Click(new(640,565), false);
                Check(profile.Plates == 0 && profile.Embers == 0, "No free plate");
                Click(new(1090,649), false);
                Check(!hud.Book, "Workshop closed");
                Click(new(317, 660), false);
                Click(At(8), false);
                Check(aim == 8 && selected == Gear.Lance, "Selection");
                Click(At(8), true);
                Check(aim < 0 && game.Gold == 180, "Cancel");
                Click(At(8), false);
                Click(new Vector2(640, 360), false);
                Check(game.Buildings[8] == Gear.Lance && game.Gold == 100, "Build");
                Click(At(8), true);
                PlaceOpening();
                Click(new(1125, 665), false);
                Check(game.Phase == Stage.Night, "Start");
                for (int i = 0; i < 310; i++) game.Step(Vec.Zero);
                break;
            case 3:
                meter.Visible = true;
                Click(new(1200,95),false);
                Check(game.StrikeLeft == 0,"FPS panel blocks Seal");
                meter.Visible = false;
                Click(fx.Point(new Vec(-4, 1)), false);
                Check(game.StrikeLeft > 0, "Strike");
                ToggleStage();
                Check(paused, "Pause");
                break;
            case 4:
                studio.Navigate(Key.Enter,false);
                Check(!paused, "Resume");
                FinishNight();
                Click(new(640,108), false);
                Check(game.Proof == 2, "Choose Red Letter");
                Place(7, Gear.Flame);
                Place(2, Gear.Flame);
                ToggleStage();
                FinishNight();
                Check(game.Proof == 0, "Proof expires at dawn");
                Place(3, Gear.Lance);
                Place(6, Gear.Lance);
                ToggleStage();
                FinishNight();
                Check(game.Phase == Stage.Won && profile.Embers == game.Reward && profile.Run == null, "Win reward");
                break;
            case 5:
                int before = profile.Embers;
                for (int branch = 3; branch >= 0; branch--)
                {
                    Click(new(189 + branch * 301, 218), false);
                    Check(hud.FocusNode == branch * 4, "Tool tab opens its first plate");
                    Click(new(640,460), false);
                    Check(hud.FocusNode == branch * 4 + 2, "Inspect second specialty on current tool");
                }
                BookKey(Key.Left);
                Check(hud.FocusNode == 12, "Keyboard wraps to Seal");
                BookKey(Key.Right);
                BookKey(Key.Down);
                BookKey(Key.Enter);
                Check(hud.FocusNode == 1 && profile.Embers == before, "Keyboard only inspects specialties");
                Click(new(1064,407), false);
                Click(new(640,565), false);
                Check(hud.FocusNode == 3 && profile.Plates == 0 && profile.Embers == before, "Locked capstone");
                Click(new(216,407), false);
                BookKey(Key.Down);
                BookKey(Key.Up);
                BookKey(Key.Enter);
                BookKey(Key.Tab);
                Check(profile.Plates == 0 && profile.Embers == before, "Inspect and focus without spending");
                BookKey(Key.Enter);
                Check(profile.Plates == 1 && profile.Embers == before - 1, "Explicit keyboard purchase");
                Click(new(640,565), false);
                Check(profile.Plates == 1 && profile.Embers == before - 1, "Buy once");
                CheckProfile();
                Click(new(216,649), false);
                Click(new(1090,649), false);
                Check(game.Phase == Stage.Day && game.Buildings[8] == Gear.Lance
                    && game.Edition == 2 && game.Plates == 1, "Retried layout in next edition");
                break;
            case 6:
                Click(new(1020,45), false);
                Click(new(640,351), false);
                Click(new(640,565), false);
                Click(new(1090,649), false);
                Check(game.Plates == 3 && game.Gold == 0 && game.Buildings[8] == Gear.Lance,
                    "Apply before first night and preserve purchases");
                int bank = profile.Embers;
                for (int i = 0; i < Siege.Pads.Length; i++) game.Sell(i);
                ToggleStage();
                FinishNight();
                Check(game.Phase == Stage.Lost && profile.Embers == bank + game.Reward, "Defeat payout");
                Check(Words.Missing.Count == 0,"Unexpected fallback during siege");
                GD.Print("Siege input replay passed.");
                GetTree().Quit();
                break;
        }
    }

    private void CheckStudio()
    {
        Words.VerifyResources();
        BoardPointer.Verify();
        studio.VerifyGuideLayout();
        hud.VerifyPlateLayout();
        static void Require(bool condition,string label)
        {
            if (!condition) throw new InvalidOperationException(label);
        }
        void Enter() => studio.Navigate(Key.Enter,false);
        ShowPage(Page.Cover);
        studio.Navigate(Key.Down,false);
        Enter();
        Require(page == Page.Saves,"Keyboard slot picker");
        Enter();
        PlaceOpening();
        Save();
        var first = profile;
        LoadSlot(1);
        Require(first.Run != null && profile != first && game.Gold == 180,"Slot isolation");
        ShowPage(Page.Cover);
        studio.Navigate(Key.Down,false);
        Enter();
        Require(studio.Focus == 2,"Focus correct file after saved run");
        studio.Press(new(950,246));
        Require(page == Page.Confirm,"Confirm replacing a run");
        studio.Hover(new(744,447));
        studio.Hover(new(30,55));
        Enter();
        Require(page == Page.Confirm && studio.Focus == 0,"Restore safe keyboard focus after hover");
        studio.Navigate(Key.Right,false);
        studio.Hover(new(450,440));
        studio.Navigate(Key.Shift,false);
        Enter();
        Require(page == Page.Confirm && studio.Focus == 0,"Modifier key preserves pointer mode");
        Enter();
        Require(page == Page.Saves && first.Run != null,"Safe default on overwrite");
        studio.Press(new(450,250));
        Require(slot == 0 && game.Gold == 0 && game.Buildings[8] == Gear.Lance,"Restore confirmed layout");
        ShowPage(Page.Pause);
        Child(Page.Options);
        Enter();
        bool originalLanguage = prefs.Spanish;
        string previousTitle = Words.T("menu.action.settings");
        studio.Navigate(Key.Right,false);
        Require(prefs.Spanish != originalLanguage && Words.T("menu.action.settings") != previousTitle,"Language refresh");
        var culture = System.Globalization.CultureInfo.GetCultureInfo(prefs.Spanish ? "es-AR" : "en-US");
        var instant = new DateTime(2026,12,27,17,35,0,DateTimeKind.Utc);
        Require(Words.LocalTimestamp(instant) == instant.ToLocalTime().ToString("g",culture),"Local timestamp");
        Require(Words.Percent(85) == 0.85m.ToString("P0",culture),"Scale percent");
        Require(Words.MovementKeys.Length == 4,"Movement prompts");
        foreach (int count in new[] { 0,1,2 })
            Require(Words.DisplayCountdown(count) == (count == 1 ?
                Words.T("menu.display.seconds_one",count) : Words.T("menu.display.seconds_other",count)),"Countdown");
        studio.Navigate(Key.Left,false);
        Require(Words.T("menu.action.settings") == previousTitle,"Restore language");
        CheckOptions();
        int width = prefs.Resolution;
        bool mode = prefs.Fullscreen;
        PreviewDisplay(true,1);
        RevertDisplay();
        Require(page == Page.Options && prefs.Fullscreen == mode && prefs.Resolution == width,"Display rollback");
        Back();
        Enter();
        Require(!paused && page == Page.Closed,"Resume from options");
        LoadSlot(0,true);
        Require(game.Gold == 180,"New run resets layout");
        CheckFieldIntent();
        Require(Words.Missing.Count == 0,"Missing translation");
    }

    // Drive the menu through its public input surface on a disposable profile.
    private void CheckOptions()
    {
        static void Require(bool ok,string label)
        {
            if (!ok) throw new InvalidOperationException(label);
        }
        var original = prefs;
        prefs = new Preferences { Spanish = original.Spanish, Large = original.Large, Contrast = false };
        ApplyPreferences();
        CheckOptionIntent();
        void SelectTab(int index)
        {
            ShowPage(Page.Options,index);
            studio.Navigate(Key.Enter,false);
            Require(tab == index && studio.Focus == Sections.Length,"First active option");
        }
        for(int i=0;i<Sections.Length;i++) SelectTab(i);
        SelectTab(MouseTab);
        studio.Navigate(Key.Right,false);
        Require(prefs.CustomPointer && !pointer.Visible,"Adjustable mode stays released in options");
        studio.Navigate(Key.Down,false);
        studio.Navigate(Key.Left,false);
        Require(prefs.SensitivityX == 65 && prefs.SensitivityY == 70,"Independent sensitivity");
        studio.Press(new(1031,276));
        preferencesFailed = true;
        FinishSlider();
        Require(studio.HasStatus,"Slider save failure visible");
        preferencesFailed = false;
        FinishSlider();
        Require(!studio.HasStatus,"Slider save warning clears after retry");
        Require(prefs.SensitivityX == 200,"Pointer slider maximum");
        studio.Press(new(645,556));
        Require(!prefs.CustomPointer && prefs.SensitivityX == 70,"Pointer reset");
        SelectTab(RenderTab);
        studio.Navigate(Key.Down,false);
        studio.Navigate(Key.Right,false);
        studio.Navigate(Key.Down,false);
        studio.Navigate(Key.Right,false);
        studio.Navigate(Key.Down,false);
        studio.Navigate(Key.Right,false);
        Require(world.ShadowSize == 0 && GetViewport().Msaa3D == Viewport.Msaa.Disabled &&
            Mathf.IsEqualApprox(GetViewport().Scaling3DScale,.5f),"Manual graphics overrides");
        SelectTab(RenderTab);
        studio.Navigate(Key.Right,false);
        Require(prefs.Quality == 2 && world.ShadowSize == 4096 && GetViewport().Msaa3D == Viewport.Msaa.Msaa4X &&
            Mathf.IsEqualApprox(GetViewport().Scaling3DScale,1) && fx.ParticleLimit == 315 && world.ImpactLights,
            "Fine preset resets overrides");
        prefs.LowFlash = true;
        ApplyPreferences();
        Require(!world.ImpactLights && !fx.Trails && fx.ParticleLimit == 0,"Low flash overrides");
        prefs.LowFlash = false;
        prefs.Reduced = true;
        prefs.Alerts = 15;
        prefs.Duck = false;
        ApplyPreferences();
        Require(!world.ImpactLights && !fx.Trails && world.Recoil == 0 && fx.ParticleLimit == 0,"Reduced motion overrides");
        Require(sound.Alerts == 15 && !sound.Duck,"Independent alerts");
        prefs = original;
        ApplyPreferences();
        SelectTab(GameTab);
    }

    // Exercise the actual desktop window. Never touch player preferences.
    private void DisplayReplay()
    {
        static void Require(bool ok,string message)
        {
            if (!ok) throw new InvalidOperationException(message);
        }
        var w = GetWindow();
        switch(frame)
        {
            case 3:
                ShowPage(Page.Cover);
                Child(Page.Options);
                tab=DisplayTab;
                ShowPage(Page.Options,Sections.Length+1);
                PreviewDisplay(false,-1);
                break;
            case 18:
                GD.Print($"Window preview {w.Size}");
                Require(page == Page.Display && w.Size == new Vector2I(960,540),"Window resize");
                displayTime=.001f;
                break;
            case 36:
                Require(page == Page.Options && w.Size == oldSize,"Window rollback");
                PreviewDisplay(true,1);
                break;
            case 61:
                GD.Print($"Fullscreen preview {w.Mode} {w.Size}");
                Require(w.Mode == Window.ModeEnum.Fullscreen,"Fullscreen");
                RevertDisplay();
                break;
            case 86:
                Require(w.Mode == Window.ModeEnum.Windowed && w.Size == oldSize,"Fullscreen rollback");
                PreviewDisplay(false,-1);
                ConfirmDisplay();
                break;
            case 102:
                Require(w.Size == new Vector2I(960,540) && prefs.Resolution==0 && page == Page.Options,"Accepted display");
                GD.Print("Display replay passed.");
                GetTree().Quit();
                break;
        }
    }

    private void CheckProfile()
    {
        string file = ProjectSettings.GlobalizePath($"user://probe-{Guid.NewGuid():N}.json");
        try
        {
            Workshop.Open(file, out var first);
            using (first)
            {
                var other = Workshop.Open(file, out var second);
                using (second)
                    if (!new Workshop { Embers = 17 }.Store(file, first) || second != null || other.Store(file, second))
                        throw new InvalidOperationException("Expected one workshop writer.");
                string original = System.IO.File.ReadAllText(file);
                using var snapshot = Workshop.OpenSnapshot(file);
                if (!profile.Store(file, first) || snapshot.ReadToEnd() != original)
                    throw new InvalidOperationException("A second reader blocked the workshop writer.");
            }
            var loaded = Workshop.Open(file, out var reopened);
            using (reopened)
                if (reopened == null || loaded.Plates != 1 || loaded.Cleared != 1 || loaded.Embers != profile.Embers)
                    throw new InvalidOperationException("Profile did not round trip.");
            const string v1 = """{"Embers":10,"Ranks":[1,2,3],"Muted":true,"Reduced":true}""";
            System.IO.File.WriteAllText(file, v1);
            var migrated = Workshop.Open(file, out var owner);
            using (owner)
                if (migrated.Embers != 40 || !migrated.Store(file, owner) || System.IO.File.ReadAllText(file + ".v1.bak") != v1)
                    throw new InvalidOperationException("Unable to refund or preserve old ranks.");
            loaded = Workshop.Open(file, out var after);
            using (after)
                if (loaded.Embers != 40 || loaded.Refunded != 0 || !loaded.Muted || !loaded.Reduced)
                    throw new InvalidOperationException("Migration changed settings or paid twice.");
            foreach (string broken in new[] { "{", "{\"Embers\":12}", "{\"Ranks\":[1,2,3]}",
                """{"\uDEAD":1}""",
                """{"Version":4,"Embers":7,"Plates":0,"Cleared":2,"Muted":false,"Reduced":false}""",
                """{"Version":3,"Version":2,"Embers":100,"Embers":0,"Plates":0,"Cleared":1,"Muted":false,"Reduced":false}""",
                """{"Version":2,"Ranks":[1,2,3],"Embers":7,"Plates":0,"Cleared":2,"Muted":false,"Reduced":false}""",
                """{"Ranks":[1,2,3],"Embers":7,"Extra":2}""",
                """{"Version":3,"Embers":7,"Plates":0,"Cleared":2,"Muted":false,"Reduced":false}""",
                """{"Version":2,"Embers":7,"Plates":2,"Cleared":1,"Muted":false,"Reduced":false}""" })
            {
                System.IO.File.WriteAllText(file, broken);
                var invalid = Workshop.Open(file, out var damaged);
                using (damaged)
                    if (damaged != null || invalid.Store(file, damaged) || System.IO.File.ReadAllText(file) != broken)
                        throw new InvalidOperationException("Malformed save was considered writable.");
            }
            const string v2 = """{"Version":2,"Embers":7,"Plates":1,"Cleared":1,"Muted":false,"Reduced":true}""";
            System.IO.File.WriteAllText(file,v2);
            var secondVersion = Workshop.Open(file,out var old);
            using (old)
            {
                secondVersion.Run = new Siege(1,2).Checkpoint();
                if (!secondVersion.Store(file,old) || System.IO.File.ReadAllText(file+".v2.bak") != v2)
                    throw new InvalidOperationException("Missing v2 backup");
            }
            var current = Workshop.Open(file,out var latest);
            using (latest)
                if (current.Run == null || Siege.Restore(current.Run).Edition != 2 || current.Embers != 7 || !current.Reduced)
                    throw new InvalidOperationException("Checkpoint did not survive reload.");
            var test = new Preferences { Spanish=true, Large=true, Quality=0, Speed=1, Combat=25,
                CustomPointer=true, SensitivityX=45, SensitivityY=65, Precision=35, InvertY=true, CursorSize=125,
                RenderScale=75, ShadowLevel=1, Antialiasing=2, Recoil=50, Alerts=35, ImpactLights=false };
            using var writer = Preferences.OpenLease(file+".prefs");
            using var otherWriter = Preferences.OpenLease(file+".prefs");
            System.IO.File.WriteAllText(file+".prefs","""{"Master":55,"Quality":0,"Combat":0,"Interface":0}""");
            if (Preferences.Load(file+".prefs",current,out bool legacyOk) is not
                { Master:55, Combat:0, Interface:0, Alerts:0, CustomPointer:false, SensitivityX:70, ShadowLevel:-1 } || !legacyOk)
                throw new InvalidOperationException("Legacy preferences lost defaults.");
            System.IO.File.WriteAllText(file+".prefs","""{"SensitivityY":0}""");
            Preferences.Load(file+".prefs",current,out bool unsafeInput);
            if (unsafeInput) throw new InvalidOperationException("Unusable pointer speed accepted.");
            if (otherWriter != null || test.Store(file+".prefs",otherWriter) || !test.Store(file+".prefs",writer) ||
                Preferences.Load(file+".prefs",current,out bool writable)
                is not { Spanish:true, Large:true, Quality:0, Speed:1, Combat:25,
                    CustomPointer:true, SensitivityX:45, SensitivityY:65, Precision:35, InvertY:true, CursorSize:125,
                    RenderScale:75, ShadowLevel:1, Antialiasing:2, Recoil:50, Alerts:35, ImpactLights:false } || !writable)
                throw new InvalidOperationException("Settings did not survive reload.");
        }
        finally
        {
            System.IO.File.Delete(file);
            System.IO.File.Delete(file + ".lock");
            System.IO.File.Delete(file + ".tmp");
            System.IO.File.Delete(file + ".v1.bak");
            System.IO.File.Delete(file + ".v2.bak");
            System.IO.File.Delete(file + ".prefs");
            System.IO.File.Delete(file + ".prefs.lock");
        }
    }
}
