using Defense;
using Godot;
using System;
using Vec = System.Numerics.Vector2;

public partial class Cinderwatch
{
    private void CheckFieldIntent()
    {
        void SyncHud() => hud.Display(game, ActiveTool, -1, aim, ActiveSweep, false,
            prefs.Muted, prefs.Reduced, profile.Embers, profile.Plates, "", 0);
        Vector2 Site(int pad) => fx.Point(Siege.Pads[pad]);

        var original = game;
        var tray = (selected, sweep, noticeLeft, notice, previewAngle, editingSweep);
        game = new Siege();
        PlaceOpening();
        SyncHud();
        Command((int)Gear.Flame);
        ApplySweepDefault(true);
        Click(Site(1), false);
        if (ActiveTool != Gear.Repeater || ActiveSweep) throw new InvalidOperationException("Borrow the gun's fixed aim");
        SyncHud();
        var field = new Vector2(665, 387);
        var action = new Vector2(1125, 665);
        float angle = PreviewAngle(Ground(field), hud.Hit(field) == 0);
        if (hud.Hit(action) != 13 || PreviewAngle(Ground(action), hud.Hit(action) == 0) != angle)
            throw new InvalidOperationException("Pending aim stays on the field over the cancel control");
        Click(action, false);
        if (aim >= 0 || game.Phase != Stage.Day || ActiveTool != Gear.Flame || !ActiveSweep)
            throw new InvalidOperationException("Cancel replaces start and restores the tray");
        SyncHud();
        Click(action, false, doubleClick: true);
        if (game.Phase != Stage.Day) throw new InvalidOperationException("Double-clicking Cancel started a night");
        if (hud.Hit(action) != 5 || hud.Hit(new(317, 660)) != 2 || hud.Hit(new(1200, 40)) != 17)
            throw new InvalidOperationException("Day controls match the illustrated tray");
        Click(Site(1), false);
        Click(field, true);
        if (aim >= 0 || ActiveTool != Gear.Flame || !ActiveSweep)
            throw new InvalidOperationException("Right-click restores the tray");
        Click(Site(1), false);
        Command(12);
        Command(13);
        if (game.Sweep[1] || ActiveTool != Gear.Flame || !ActiveSweep)
            throw new InvalidOperationException("Cancel discards the gun edit");
        Click(Site(1), false);
        ApplySweepDefault(false);
        Command(12);
        Click(field, false);
        if (aim >= 0 || !game.Sweep[1] || game.Aim[1] != angle || ActiveTool != Gear.Flame || ActiveSweep || game.Gold != 0)
            throw new InvalidOperationException("Commit only the gun edit and retain the new tray default");

        game = new Siege();
        PlaceOpening();
        game.StartNight();
        for (int i = 0; i < 6000 && game.Phase == Stage.Night; i++) game.Step(Vec.Zero);
        if (game.Phase != Stage.Day || game.Night != 2) throw new InvalidOperationException("Proof test reached day two");
        SyncHud();
        var banner = new Vector2(640, 100);
        Click(banner, false);
        if (game.Proof != 2) throw new InvalidOperationException("Pick a proof");
        Click(banner, false);
        if (game.Proof != 0 || Siege.Restore(game.Checkpoint()).Proof != 0)
            throw new InvalidOperationException("Clear and reload a proof");
        Click(banner, false);
        Click(new(828, 100), false);
        if (game.Proof != 3) throw new InvalidOperationException("Replace a proof");
        Place(7, Gear.Flame);
        Place(2, Gear.Flame);
        game.StartNight();
        SyncHud();
        if (hud.Hit(banner) >= 0) throw new InvalidOperationException("The proof banner suppresses the Seal preview");
        foreach (var point in new Vector2[] { banner, new(600, 44), new(100, 670), new(655, 663), action })
        {
            if (hud.Hit(point) >= 0) throw new InvalidOperationException("Night readouts mask the Seal");
            Click(point, false);
        }
        if (game.StrikeLeft != 0) throw new InvalidOperationException("The proof banner never spends a Seal");
        for (int i = 0; i < 6000 && game.Phase == Stage.Night; i++) game.Step(Vec.Zero);
        if (game.Phase != Stage.Day || game.Night != 3) throw new InvalidOperationException("Press test reached day three");
        SyncHud();
        int gold = game.Gold;
        Command((int)Gear.Mill);
        if (selected == Gear.Mill || hud.Hit(new(720, 665)) >= 0)
            throw new InvalidOperationException("Final day Press is disabled");
        selected = Gear.Mill;
        Click(Site(0), false);
        if (game.Gold != gold || game.Buildings[0] != Gear.Empty)
            throw new InvalidOperationException("Stale selection cannot spend gold");
        Click(Site(4), true);
        if (game.Gold != gold + Siege.Cost(Gear.Mill)) throw new InvalidOperationException("Existing Press can still be sold");

        foreach (int speed in Preferences.Speeds)
        {
            var clock = new CombatClock(speed);
            if (clock.Countdown(1) != .1f || clock.Countdown(0) != 0) throw new InvalidOperationException("No early ready indicator");
            if (!Mathf.IsEqualApprox(clock.Seconds(60), 100f / speed) || !Mathf.IsEqualApprox(clock.Seconds(30), 50f / speed))
                throw new InvalidOperationException("Real-time cooldown and heavy refund");
        }
        game = original;
        (selected, sweep, noticeLeft, notice, previewAngle, editingSweep) = tray;
        fx.Clear();
        SyncHud();
    }
}
