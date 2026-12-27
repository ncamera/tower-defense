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
        int before = renderChanges;
        Options(SoundTab);
        studio.Press(new(915,276));
        if (prefs.Master != 0 || !studio.Dragging)
            throw new InvalidOperationException("Master slider missed its left endpoint.");
        FinishSlider();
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
