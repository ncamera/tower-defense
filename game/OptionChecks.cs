using Godot;
using System;

public partial class Cinderwatch
{
    // Exercise real menu hit regions on the replay's temporary preferences.
    private void CheckOptionIntent()
    {
        var original = prefs;
        int originalTab = tab, originalFocus = studio.Focus;
        bool originalSweep = sweep;
        prefs = new Preferences { Spanish = original.Spanish, Large = original.Large, ShadowLevel = 0 };
        ApplyPreferences();
        void Options(int section)
        {
            tab = section;
            ShowPage(Page.Options,Sections.Length);
        }

        Options(RenderTab);
        studio.Press(new(540,220));
        if (prefs.Quality != 1 || prefs.ShadowLevel != 0 || studio.ActiveAt(new(540,220)))
            throw new InvalidOperationException("Label click erased graphics overrides.");
        int tick = game.Tick;
        int focus = studio.Focus;
        MenuInput(new InputEventKey { Keycode = Key.P, Pressed = true });
        MenuInput(new InputEventKey { Keycode = Key.Right, Pressed = true });
        if (!studio.ShowingBoard || !world.Visible || !paused || prefs.Quality != 1)
            throw new InvalidOperationException("Preview changed settings or resumed combat.");
        MenuInput(new InputEventKey { Keycode = Key.P });
        if (studio.ShowingBoard || game.Tick != tick || studio.Focus != focus)
            throw new InvalidOperationException("Keyboard preview failed to restore settings.");
        MenuInput(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = true,
            Position = Studio.PreviewButton.GetCenter() });
        if (!studio.ShowingBoard) throw new InvalidOperationException("Preview button missed.");
        MenuInput(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Position = new(540,220) });
        if (studio.ShowingBoard || game.Tick != tick || studio.Focus != focus)
            throw new InvalidOperationException("Pointer preview release modified the focused option.");
        Options(DisplayTab);
        MenuInput(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = true,
            Position = new(915,500) });
        MenuInput(new InputEventMouseButton { ButtonIndex = MouseButton.Left });
        MenuInput(new InputEventKey { Keycode = Key.P, Pressed = true });
        if (!studio.ShowingBoard || sliderDirty || prefs.Brightness != 75 || world.Brightness != .75f)
            throw new InvalidOperationException("Immediate preview after a brightness drag failed.");
        MenuInput(new InputEventKey { Keycode = Key.P });
        int before = renderChanges;
        Options(SoundTab);
        studio.Update(.08f,true);
        float entry = studio.Entry;
        if (entry is <= 0 or >= 1 || !studio.ActiveAt(new(915,276)))
            throw new InvalidOperationException("Slider unavailable during the opening stroke.");
        studio.Press(new(915,276));
        if (studio.Entry != entry)
            throw new InvalidOperationException("Volume adjustment restarted the opening stroke.");
        if (prefs.Master != 0 || !studio.Dragging)
            throw new InvalidOperationException("Master slider missed its left endpoint.");
        FinishSlider();
        studio.Update(1,true);
        if (!studio.Settled) throw new InvalidOperationException("Opening stroke did not settle.");
        studio.Hover(new(1131,332));
        studio.Update(.08f,true);
        if (studio.Settled || studio.Entry != 1)
            throw new InvalidOperationException("Moving focus should swing only the lantern.");
        studio.Update(1,true);
        if (!studio.Settled) throw new InvalidOperationException("Focus lantern did not settle.");
        studio.Press(new(1131,276));
        if (prefs.Master != 5 || renderChanges != before)
            throw new InvalidOperationException("Volume change affected rendering.");

        Options(GameTab);
        studio.Press(new(540,276));
        if (studio.Focus != Sections.Length+1 || prefs.Speed != 2)
            throw new InvalidOperationException("Label click did not focus the speed row.");
        studio.Navigate(Key.Right,false);
        studio.Press(new(877,276));
        if (prefs.Speed != 2) throw new InvalidOperationException("Left chevron must decrement.");
        studio.Press(new(990,388));
        if (!prefs.Sweep || !sweep) throw new InvalidOperationException("Sweep toggle missed the active tray.");

        prefs.Reduced = true;
        prefs.Recoil = 65;
        ApplyPreferences();
        Options(ImpactTab);
        studio.Update(.01f,false);
        if (!studio.Settled) throw new InvalidOperationException("Reduced motion still animates focus.");
        if (studio.Press(new(1131,276)) || prefs.Recoil != 65 || world.Recoil != 0)
            throw new InvalidOperationException("Disabled recoil edited the stored value.");
        prefs.Reduced = false;
        ApplyPreferences();
        if (!Mathf.IsEqualApprox(world.Recoil,.65f))
            throw new InvalidOperationException("Recoil did not recover after reduced motion.");

        if (NextResolution(1690,1,4) != 3 || NextResolution(1690,-1,4) != 2 ||
            NextResolution(1920,1,4) != 0 || NextResolution(960,-1,4) != 3)
            throw new InvalidOperationException("Resolution stepping ignored the current window.");
        float priorTime = displayTime;
        displayTime = 12;
        ShowPage(Page.Display);
        Vector2 keep = new(740,440);
        if (!studio.Hover(keep)) throw new InvalidOperationException("Keep button not found.");
        studio.UpdateCountdown(Words.DisplayCountdown(11));
        studio.UpdateCountdown(Words.DisplayCountdown(10));
        if (studio.Hover(keep)) throw new InvalidOperationException("Countdown reset stationary hover.");
        displayTime = priorTime;
        prefs = original;
        ApplySweepDefault(originalSweep);
        ApplyPreferences();
        tab = originalTab;
        ShowPage(Page.Options,originalFocus);
    }
}
