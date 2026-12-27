using Godot;
using static Words;
using Defense;
using System;
using Vec = System.Numerics.Vector2;

public partial class Cinderwatch : Node3D
{
    private Siege game = null!;
    private Workshop profile = new();
    private bool paused, sweep;
    private Gear selected = Gear.Repeater;
    private int aim = -1, lastHover;
    // Editing borrows the gun's controls without overwriting the next build.
    private bool editingSweep;
    private float previewAngle;
    private bool Editing => aim >= 0 && game.Buildings[aim] != Gear.Empty;
    private Gear ActiveTool => Editing ? game.Buildings[aim] : selected;
    private bool ActiveSweep => Editing ? editingSweep : sweep;
    private void ApplySweepDefault(bool enabled) => sweep = enabled;
    private float shake, noticeLeft;
    private string notice = "";
    private readonly (Gear gear, float angle, bool sweep)[] opening = new (Gear, float, bool)[Siege.Pads.Length];
    private BreachWorld world = null!;
    private SiegeHud hud = null!;
    private SiegeFx fx = null!;
    private Camera3D camera = null!;
    private SiegeAudio sound = null!;
    private BoardPointer pointer = null!;
    private FrameMeter meter = null!;
    private bool background;
    private bool Finished => game.Phase is Stage.Won or Stage.Lost;
    private static readonly Vector3 Eye = new(0, 30, 20);

    public override void _Ready()
    {
        var args = OS.GetCmdlineUserArgs();
        if (Array.IndexOf(args, "--classic") >= 0 || Array.IndexOf(args, "--bench") >= 0)
        {
            SetProcess(false);
            SetPhysicsProcess(false);
            SetProcessUnhandledInput(false);
            AddChild(GD.Load<PackedScene>("res://Outpost.tscn").Instantiate());
            return;
        }

        ReadOptions(args);
        camera = new Camera3D { Projection = Camera3D.ProjectionType.Orthogonal, Size = 18, Near = 15, Far = 56, Position = Eye };
        AddChild(camera);
        camera.LookAt(Vector3.Zero);
        world = new BreachWorld();
        AddChild(world);
        world.Create();
        fx = new SiegeFx();
        AddChild(fx);
        fx.Initialize(camera);
        hud = new SiegeHud { InstantResults = verify };
        AddChild(hud);
        meter = new FrameMeter { Visible = false };
        hud.Meter = meter;
        AddChild(meter);
        pointer = new BoardPointer();
        AddChild(pointer);
        sound = new SiegeAudio(this);
        OpenStudio();
        if (!automated) GetTree().AutoAcceptQuit = false;
        ResetRun();
        ShowPage(Isolated ? Page.Closed : Page.Cover);
        if (automated) PrepareDemo();
        else if (quick) Say(T("menu.notice.temporary"),4);
    }

    public override void _Notification(int what)
    {
        if (sound == null || studio == null || automated || !IsProcessing()) return;
        if (what == NotificationApplicationFocusOut || what == NotificationApplicationFocusIn)
        {
            background = what == NotificationApplicationFocusOut;
            if (background)
            {
                studio.EndDrag();
                EndBoardPreview();
            }
            ApplyMute();
        }
        if (what == NotificationApplicationFocusOut && prefs.FocusPause &&
            page == Page.Closed && game.Phase == Stage.Night) ShowPage(Page.Pause);
        if (what == NotificationWMCloseRequest)
        {
            if (page is Page.Closed or Page.Pause || parent == Page.Pause && page is Page.Options or Page.Help or Page.Display)
                Save();
            CloseGame();
        }
    }

    private void CloseGame()
    {
        pointer.Shutdown();
        if (sliderDirty) SavePreferences();
        // Allow the audio mixer to release any overlapping hits before engine shutdown.
        SetProcess(false);
        SetPhysicsProcess(false);
        SetProcessUnhandledInput(false);
        sound.Mute(true);
        GetTree().CreateTimer(.12).Timeout += () => GetTree().Quit();
    }

    private void ResetRun()
    {
        pointer.ResetPosition();
        hud.Book = false;
        hud.Cleared = profile.Cleared;
        hud.NextEdition = Math.Clamp(hud.NextEdition, 1, Math.Min(Defense.PrintTree.MaxEdition, profile.Cleared + 1));
        game = new Siege(profile.Plates, hud.NextEdition);
        for (int i = 0; i < opening.Length; i++)
        {
            var gun = opening[i];
            if (gun.gear != Gear.Empty) game.Build(i, gun.gear, gun.angle, gun.sweep);
        }
        selected = Gear.Repeater;
        paused = false;
        sweep = prefs.Sweep;
        aim = -1;
        lastHover = previousCooldown = 0;
        shake = noticeLeft = 0;
        progress = 0;
        fx.Clear();
    }

    private void Save()
    {
        if (game.Phase == Stage.Day) profile.Run = game.Checkpoint();
        if (Finished) profile.Run = null;
        if (Isolated) return;
        failed[slot] = !profile.Store(paths[slot], leases[slot]);
        hud.SessionOnly = Temporary;
        if (Temporary) Say(T("menu.notice.save"),5);
    }

    private void Say(string text, float seconds = 1.55f)
    {
        notice = text;
        noticeLeft = seconds;
    }

    private Vec Ground(Vector2 pixel)
    {
        var ray = camera.ProjectRayNormal(pixel);
        var origin = camera.ProjectRayOrigin(pixel);
        var p = origin - ray * (origin.Y / ray.Y);
        return new(p.X, p.Z);
    }

    private int Pad(Vector2 pixel)
    {
        for (int i = 0; i < Siege.Pads.Length; i++)
        {
            Vector2 p = fx.Point(Siege.Pads[i], .17f);
            if (pixel.DistanceTo(p) < 39 || (game.Buildings[i] != Gear.Empty &&
                pixel.DistanceTo(p + Vector2.Up * 29) < 28)) return i;
        }
        return -1;
    }

    private float Direction(Vec cursor)
    {
        if (aim < 0) return 0;
        Vec d = cursor - Siege.Pads[aim];
        if (d.LengthSquared() < .2f)
        {
            if (Editing) return game.Aim[aim];
            return SiegeFx.OpeningAngle(aim);
        }
        return MathF.Atan2(d.Y, d.X);
    }

    private float PreviewAngle(Vec cursor, bool onField)
    {
        if (aim < 0) return 0;
        if (onField) previewAngle = Direction(cursor);
        return previewAngle;
    }

    private void Cancel()
    {
        aim = -1;
        noticeLeft = 0;
        sound.Play(Cue.Cancel);
    }

    private void ToggleStage()
    {
        if (Finished) return;
        noticeLeft = 0;
        if (game.Phase == Stage.Day)
        {
            if (aim >= 0) { Say(T("menu.notice.aim")); return; }
            if (game.Night == 1)
                for (int i = 0; i < opening.Length; i++)
                    opening[i] = (game.Buildings[i], game.Aim[i], game.Sweep[i]);
            Save();
            game.StartNight();
            sound.Play(Cue.Night);
        }
        else
        {
            ShowPage(paused ? Page.Closed : Page.Pause);
            sound.Play(Cue.Select);
        }
    }

    private void Command(int id)
    {
        if (id == 17) ShowPage(Page.Pause);
        else if (id is 6 or 7)
        {
            if (id == 6) prefs.Muted = !prefs.Muted;
            else prefs.Reduced = !prefs.Reduced;
            ApplyPreferences();
            SavePreferences();
            sound.Play(Cue.Select);
            Say(T(id == 6 ? prefs.Muted ? "menu.notice.muted" : "menu.notice.unmuted" :
                prefs.Reduced ? "menu.notice.reduced" : "menu.notice.normal"));
        }
        else if (id == 9 && game.Phase == Stage.Day && game.Night == 1)
        {
            aim = -1;
            noticeLeft = 0;
            hud.Book = !hud.Book;
            sound.Play(Cue.Page);
        }
        else if (Finished || hud.Book)
        {
            if (Finished && !hud.ResultsReady) return;
            if (id == 8 && Finished) { ResetRun(); Save(); sound.Play(Cue.Page); return; }
            if (id is >= 20 and <= 35) { hud.FocusNode = id - 20; sound.Play(Cue.Select); return; }
            if (id == 10)
            {
                int max = Math.Min(Defense.PrintTree.MaxEdition, profile.Cleared + 1);
                if (max == 1) { sound.Play(Cue.Denied); return; }
                hud.NextEdition = 1 + hud.NextEdition % max;
                sound.Play(Cue.Page);
                RefreshEdition();
                return;
            }
            if (id != 36) return;
            int index = hud.FocusNode;
            if (!Defense.PrintTree.CanBuy(profile.Plates, index, profile.Embers)) { sound.Play(Cue.Denied); return; }
            profile.Embers -= Defense.PrintTree.Nodes[index].Cost;
            profile.Plates |= 1 << index;
            sound.Play(Cue.Upgrade, 1 + index % 4 * .09f);
            RefreshEdition();
            Save();
        }
        else if (id == 18 && game.Phase == Stage.Day && aim < 0)
        {
            if (world.Chime <= .45f)
            {
                world.RingBell();
                sound.Play(Cue.Chime);
            }
        }
        else if (id == 5) ToggleStage();
        else if (game.Phase == Stage.Day)
        {
            noticeLeft = 0;
            if (id is >= 1 and <= 4)
            {
                if (id == (int)Gear.Mill && game.Night == 3)
                {
                    Say(T("hud.hint.final_night"));
                    sound.Play(Cue.Denied);
                    return;
                }
                aim = -1;
                selected = (Gear)id;
                sound.Play(Cue.Select, .91f + .05f * id);
            }
            if (id == 12 && ActiveTool != Gear.Mill)
            {
                if (Editing) editingSweep = !editingSweep;
                else sweep = !sweep;
                sound.Play(Cue.Select);
            }
            if (id == 13) Cancel();
            if (id is >= 14 and <= 16)
            {
                int next = game.Proof == id - 13 ? 0 : id - 13;
                if (game.SetProof(next))
                    sound.Play(next == 0 ? Cue.Cancel : Cue.Upgrade, 1 + .05f * (id - 14));
            }
        }
    }

    // First-day purchases apply immediately while preserving even unsaved placements.
    private void RefreshEdition()
    {
        if (Finished) return;
        var previous = game;
        game = new Siege(profile.Plates, hud.NextEdition);
        for (int i = 0; i < Siege.Pads.Length; i++)
            if (previous.Buildings[i] != Gear.Empty)
                game.Build(i, previous.Buildings[i], previous.Aim[i], previous.Sweep[i]);
    }

    private void Click(Vector2 pixel, bool right, bool doubleClick = false)
    {
        int id = hud.Hit(pixel);
        // A second press on Cancel can arrive after the night button has returned.
        if (id == 5 && doubleClick) return;
        if (right && aim >= 0) { Cancel(); return; }
        if (id != 0) { if (!right) Command(id); return; }
        if (Finished || paused || hud.Book) return;
        var p = Ground(pixel);
        if (game.Phase == Stage.Night)
        {
            if (right) return;
            if (!game.Strike(p)) { sound.Play(Cue.Denied); return; }
            StampEffects(p);
            int bonus = game.StrikeTicks - game.StrikeLeft;
            fx.Refund(bonus);
            if (bonus > 0) sound.Play(Cue.Imprint,1.1f);
            sound.Play(Cue.Blast);
            shake = .125f;
            return;
        }

        int pad = Pad(pixel);
        if (right)
        {
            if (pad >= 0 && game.Sell(pad)) { sound.Play(Cue.Sell); fx.Build(Siege.Pads[pad]); }
            return;
        }
        noticeLeft = 0;
        if (aim < 0)
        {
            if (pad < 0) { Say(T("menu.notice.site")); return; }
            var existing = game.Buildings[pad];
            if (existing == Gear.Mill) { Say(T("menu.notice.sell")); return; }
            if (existing != Gear.Empty) editingSweep = game.Sweep[pad];
            else if (game.Night == 3 && selected == Gear.Mill)
            {
                Say(T("hud.hint.final_night"));
                sound.Play(Cue.Denied);
                return;
            }
            else if (game.Gold < Siege.Cost(selected))
            {
                sound.Play(Cue.Denied);
                Say(T("menu.notice.gold"));
                return;
            }
            aim = pad;
            previewAngle = Direction(p);
            if (ActiveTool != Gear.Mill) { sound.Play(Cue.Select); return; }
        }
        if (game.Build(aim, ActiveTool, Direction(p), ActiveSweep))
        {
            sound.Play(Cue.Build);
            fx.Build(Siege.Pads[aim]);
            aim = -1;
        }
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (automated || pointer == null || pointer.Consume(e)) return;
        if (paused) { MenuInput(e); return; }
        if (e is InputEventMouseButton { Pressed: true } button &&
            button.ButtonIndex is MouseButton.Left or MouseButton.Right)
            Click(pointer.Resolve(button.Position), button.ButtonIndex == MouseButton.Right, button.DoubleClick);
        if (e is not InputEventKey { Pressed: true, Echo: false } key) return;
        if ((hud.Book || Finished) && hud.Navigate(key.Keycode,out int action))
        {
            if (action != 0) Command(action);
            else sound.Play(Cue.Hover);
            return;
        }
        Command(key.Keycode switch {
            Key.Key1 => 1, Key.Key2 => 2, Key.Key3 => 3, Key.Key4 => 4,
            Key.Space => 5, Key.M => 6, Key.V => 7, Key.R => 8, Key.Tab => 12,
            Key.B => 9, Key.Escape when hud.Book => 9,
            Key.Escape when aim >= 0 => 13, Key.Escape => 17,
            _ => 0
        });
    }

    public override void _PhysicsProcess(double delta)
    {
        if (automated || game.Phase != Stage.Night || paused) return;
        float Axis(Key positive, Key negative) => (Input.IsPhysicalKeyPressed(positive) ? 1 : 0)
            - (Input.IsPhysicalKeyPressed(negative) ? 1 : 0);
        Vec move = new(Axis(Key.D, Key.A) + Axis(Key.Right, Key.Left),Axis(Key.S, Key.W) + Axis(Key.Down, Key.Up));
        progress += Preferences.Speeds[prefs.Speed];
        while (progress >= 100 && game.Phase == Stage.Night)
        {
            progress -= 100;
            Advance(move);
        }
    }

    private void StampEffects(Vec position)
    {
        fx.Strike(position);
        world.Pulse(position,true);
        fx.Contacts(game.Contacts);
        sound.Contacts(game.Contacts);
    }

    private void Advance(Vec move)
    {
        int hp = game.Hp;
        game.Step(move);
        fx.Contacts(game.Contacts);
        sound.Contacts(game.Contacts);
        if (game.StrikeLeft == 0 && game.Tick > 1 && previousCooldown > 0) sound.Play(Cue.Ready);
        previousCooldown = game.StrikeLeft;
        if (game.SealEcho is Vec stamp)
        {
            fx.Strike(stamp);
            world.Pulse(stamp,true);
            sound.Play(Cue.Blast, 1.23f);
            shake = Math.Max(shake, .072f);
        }
        if (game.Bursts.Count > 0)
        {
            fx.Overprint(game.Bursts);
            world.Pulse(game.Bursts[0],false);
            sound.Play(Cue.Rupture, .98f + Math.Min(5, game.Bursts.Count) * .05f);
            shake = Math.Max(shake, .043f);
        }
        foreach (var shot in game.Shots)
        {
            fx.Shoot(shot);
            if (!shot.Bounce) world.Fire(shot);
            sound.Play(shot.Bounce ? Cue.Skip : shot.Pad < 0 ? Cue.Bow : shot.Kind switch {
                Gear.Lance => Cue.Lance, Gear.Flame => Cue.Fire, _ => Cue.Bolt
            }, 1 + ((game.Tick + 3 * shot.Pad) % 11 - 5) * .019f);
        }
        if (game.Deaths.Count != 0)
        {
            fx.Kills(game.Deaths, game.IndirectDeath);
            if (game.IndirectDeath.HasValue) sound.IndirectDeath();
        }
        if (hp != game.Hp) { shake = Math.Max(shake, .068f); sound.Play(Cue.Breach); }
        if (game.Phase == Stage.Day)
        {
            if (game.Night == 3 && selected == Gear.Mill) selected = Gear.Repeater;
            sound.Play(Cue.Dawn);
            Say(T("menu.notice.bonus",game.Night),2.4f);
            Save();
        }
        if (Finished)
        {
            BankResult();
            sound.Play(game.Phase == Stage.Won ? Cue.Victory : Cue.Defeat);
            Save();
        }
    }

    private void BankResult()
    {
        profile.Embers = Math.Min(100000090, profile.Embers + game.Reward);
        if (game.Phase == Stage.Won) profile.Cleared = Math.Max(profile.Cleared, game.Edition);
        hud.Cleared = profile.Cleared;
    }

    private int previousCooldown;
    public override void _Process(double delta)
    {
        float dt = measuring || capture != null || reel ? 1f / 60 : (float)delta;
        if (measuring) MeasureFrame();
        else if (automated) DemoFrame();
        if (pointer == null) return;
        if (sliderDirty && (!studio.Dragging || !Input.IsMouseButtonPressed(MouseButton.Left)))
            FinishSlider();
        meter.Visible = prefs.ShowFps && !paused && !hud.Book && !Finished;
        var pixel = pointer.Resolve(GetViewport().GetMousePosition());
        hud.Pointer = pixel;
        if (paused)
        {
            if (studio.ShowingBoard && !automated &&
                !(previewByKey ? Input.IsKeyPressed(Key.P) : Input.IsMouseButtonPressed(MouseButton.Left)))
                EndBoardPreview();
            if (page == Page.Display)
            {
                int before = Mathf.CeilToInt(displayTime);
                displayTime -= dt;
                if (displayTime <= 0) RevertDisplay();
                else if (before != Mathf.CeilToInt(displayTime)) studio.UpdateCountdown(DisplayCountdown(Mathf.CeilToInt(displayTime)));
            }
            studio.Update(dt,!prefs.Reduced);
            Input.SetDefaultCursorShape(studio.ActiveAt(pixel) ? Input.CursorShape.PointingHand : Input.CursorShape.Arrow);
            return;
        }
        // Hit tests and the reticle must use the same transform as this frame.
        shake = Math.Max(0, shake - dt * .72f);
        float jolt = prefs.Reduced || !prefs.Shake ? 0 : shake * prefs.ShakeStrength / 100f;
        camera.Position = Eye + new Vector3(Mathf.Sin(game.Tick * 2.9f), 0, Mathf.Cos(game.Tick * 2.1f)) * jolt;
        int button = automated ? -1 : hud.Hit(pixel);
        int over = button == 0 && game.Phase == Stage.Day && aim < 0 && !hud.Book ? Pad(pixel) : -1;
        if (capture != null && pose == "blueprint" || reel && frame is >= 28 and < 55)
            over = 3;
        int hot = over >= 0 ? 40 + over : button;
        if (hot != lastHover && hot > 0) sound.Play(Cue.Hover, .95f + hot % 5 * .04f);
        lastHover = hot;
        Input.SetDefaultCursorShape(hot > 0 ? Input.CursorShape.PointingHand :
            hot == 0 && (aim >= 0 || game.Phase == Stage.Night) ? Input.CursorShape.Cross : Input.CursorShape.Arrow);
        Vec cursor = reel || measuring ? Vec.Zero : Ground(pixel);
        bool preview = reel && frame is > 290 and < 453 or > 695 and < 831 || capture != null && pose is "danger" or "aim";
        if (preview) cursor = pose == "danger" ? new Vec(8,0) : new Vec(-5,1);
        float angle = PreviewAngle(cursor, button == 0 || automated);
        hud.Clock = fx.Clock = new CombatClock(Preferences.Speeds[prefs.Speed]);
        world.Display(game, over, aim, angle, ActiveTool, prefs.Reduced, paused ? 0 : dt);
        fx.Display(game, aim, over, ActiveTool, angle, ActiveSweep, cursor, (button == 0 || preview) && game.Phase == Stage.Night,
            prefs.Reduced, paused ? 0 : dt);
        noticeLeft -= dt;
        hud.Display(game, ActiveTool, over, aim, ActiveSweep, paused, prefs.Muted, prefs.Reduced || prefs.LowFlash,
            profile.Embers, profile.Plates, noticeLeft > 0 ? notice : "", dt);
    }
}
