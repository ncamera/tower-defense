using Defense;
using Godot;
using System;
using System.IO;
using static Words;

public partial class Cinderwatch
{
    private readonly Workshop[] slots = [new(),new(),new()];
    private readonly FileStream?[] leases = new FileStream?[3];
    private FileStream? preferenceLease;
    private readonly string[] paths = new string[3];
    private readonly bool[] failed = new bool[3];
    private int slot, tab, focusBefore, parentFocus;
    private Studio studio = null!;
    private Page page, parent, previous;
    private bool quick, preferencesWritable = true, preferencesFailed;
    private string preferenceFile = "", prompt = "", promptTitle = "";
    private Action? accept;
    private Preferences prefs = new();
    private int progress;
    private bool Isolated => automated || quick;
    private bool Temporary => quick || !automated && (leases[slot] == null || failed[slot]);

    private void OpenStudio()
    {
        if (!Isolated)
        {
            for (int i=0;i<slots.Length;i++)
            {
                paths[i] = ProjectSettings.GlobalizePath(i == 0 ? "user://workshop.json" : $"user://workshop-{i+1}.json");
                slots[i] = Workshop.Open(paths[i],out leases[i]);
                if (slots[i].SavedUtc > slots[slot].SavedUtc) slot = i;
            }
            preferenceFile = ProjectSettings.GlobalizePath("user://options.json");
            preferenceLease = Preferences.OpenLease(preferenceFile);
            prefs = Preferences.Load(preferenceFile,slots[0],out preferencesWritable);
            preferencesWritable &= preferenceLease != null;
        }
        else
        {
            prefs.Spanish = Array.IndexOf(OS.GetCmdlineUserArgs(),"--es") >= 0;
            Words.Expanded = Array.IndexOf(OS.GetCmdlineUserArgs(),"--pseudo") >= 0;
            prefs.Reduced = prefs.LowFlash = Array.IndexOf(OS.GetCmdlineUserArgs(),"--quiet") >= 0;
            prefs.CustomPointer = Array.IndexOf(OS.GetCmdlineUserArgs(),"--pen") >= 0;
            prefs.Large = prefs.Contrast = Array.IndexOf(OS.GetCmdlineUserArgs(),"--accessible") >= 0;
            if (measuring) { prefs.Quality = measureQuality; prefs.Limit = measureCap; prefs.Vsync = false; }
        }
        profile = slots[slot];
        studio = new Studio();
        AddChild(studio);
        ApplyPreferences(true);
    }

    private void LoadSlot(int index, bool startOver = false)
    {
        slot = index;
        profile = slots[index];
        Array.Clear(opening);
        hud.NextEdition = profile.Run?.Edition ?? Math.Min(Defense.PrintTree.MaxEdition,profile.Cleared+1);
        hud.FocusNode = 0;
        ResetRun();
        if (!startOver && profile.Run is { } saved)
        {
            game = Siege.Restore(saved);
            Say(T("menu.notice.restored",game.Night));
        }
        else Save();
        ShowPage(Page.Closed);
        if (profile.Refunded > 0) Say(T("menu.notice.refund",profile.Refunded),6);
        if (Temporary) Say(T("menu.notice.temporary"),5);
    }

    private void ShowPage(Page next, int focus = 0, string note = "")
    {
        if (studio == null) return;
        if (sliderDirty && page == Page.Options && next != Page.Options) SavePreferences();
        if (next != Page.Options || page != next) studio.EndDrag();
        page = next;
        paused = next != Page.Closed;
        pointer.Configure(prefs,!paused && !automated);
        bool showBoard = !paused || next == Page.Pause || next is Page.Options or Page.Help && parent == Page.Pause;
        world.Visible = showBoard;
        studio.JacketBackground = !showBoard;
        fx.Visible = hud.Visible = next == Page.Closed;
        hud.SessionOnly = Temporary;
        if (next == Page.Closed)
        {
            studio.Visible = false;
            return;
        }
        if (next == Page.Cover && Temporary) note = T("menu.notice.temporary");
        if (preferencesFailed || !preferencesWritable) note = T("menu.notice.preferences");
        if (next == Page.Cover)
        {
            bool resume = profile.Run != null;
            string detail = resume ? T("menu.cover.resume",slot+1,profile.Run!.Night) : "";
            studio.Begin(next,prefs,"",detail,0);
            studio.Add(new(76,304,364,61),T(resume ? "menu.action.continue" : "menu.action.play"),_ => LoadSlot(slot),RowStyle.Primary,icon:Emblem.Play);
            studio.Add(new(76,383,364,52),T("menu.action.files"),_ => {
                int row = slot;
                for (int i=0;i<slot;i++) if (slots[i].Run != null) row++;
                ShowPage(Page.Saves,row);
            },icon:Emblem.Files);
            studio.Add(new(76,444,364,52),T("menu.action.settings"),_ => Child(Page.Options),icon:Emblem.Settings);
            studio.Add(new(76,505,364,52),T("menu.action.help"),_ => Child(Page.Help),icon:Emblem.Help);
            studio.Add(new(76,566,364,52),T("menu.action.quit"),_ => QuitPrompt(),icon:Emblem.Quit);
        }
        else if (next == Page.Saves)
        {
            studio.Begin(next,prefs,T("menu.action.files"),T("menu.files.choose"),0);
            for(int i=0;i<3;i++)
            {
                int index=i;
                var p=slots[i];
                string label = p.Run != null ? T("menu.files.run",p.Run.Night,p.Run.Edition)
                    : p.SavedUtc == default ? T("menu.files.empty") : T("menu.files.next");
                string details = leases[i] == null && !Isolated || failed[i] ? T("menu.files.read_only") :
                    p.SavedUtc == default ? T("menu.files.new") :
                    T("menu.files.stats",p.Embers,System.Numerics.BitOperations.PopCount((uint)p.Plates),
                        LocalTimestamp(p.SavedUtc));
                studio.Add(new(135,211+115*i,p.Run != null ? 742 : 1003,95),T("menu.files.slot",i+1,label),_=>LoadSlot(index),RowStyle.Slot,details);
                if (p.Run != null)
                    studio.Add(new(899,228+115*i,239,57),T("menu.files.start"),_=> Ask(T("menu.files.start"),
                        T("menu.files.replace",index+1),
                        ()=>LoadSlot(index,true)),icon:Emblem.Restart);
            }
            studio.Add(new(134,606,245,48),T("menu.action.back"),_=>Back(),RowStyle.Return);
        }
        else if (next == Page.Help)
        {
            studio.Begin(next,prefs,T("menu.action.help"),T("menu.help.summary"),0);
            studio.Add(new(134,606,245,48),T("menu.action.back"),_=>Back(),RowStyle.Return);
        }
        else if (next == Page.Pause)
        {
            string detail = Temporary ? T("menu.notice.temporary") :
                Finished ? T("menu.pause.finished") : game.Phase == Stage.Night ?
                T("menu.pause.restore",game.Night) : T("menu.pause.confirmed");
            studio.Begin(next,prefs,T("menu.pause.title"),detail,0);
            int y=204;
            void Item(string label,Emblem icon,Action action,bool primary=false)
            {
                studio.Add(new(380,y,520,54),T(label),_=>action(),primary ? RowStyle.Primary : RowStyle.Link,icon:icon);
                y+=69;
            }
            Item("menu.action.resume",Emblem.Play,()=>ShowPage(Page.Closed),true);
            if (game.Phase == Stage.Day && !Temporary)
                Item("menu.action.save",Emblem.Files,()=> { Save(); ShowPage(Page.Pause,1,T(Temporary ? "menu.save.failed" : "menu.save.success")); });
            if (game.Phase == Stage.Night && profile.Run != null)
                Item("menu.action.restart",Emblem.Restart,()=>Ask(T("menu.action.restart"),T("menu.pause.restart"),()=>LoadSlot(slot)));
            Item("menu.action.settings",Emblem.Settings,()=>Child(Page.Options));
            Item("menu.action.help",Emblem.Help,()=>Child(Page.Help));
            Item("menu.action.home",Emblem.Home,()=>Leave(false));
            Item("menu.action.quit",Emblem.Quit,QuitPrompt);
        }
        else if (next == Page.Options) SettingsRows();
        else
        {
            bool display = next == Page.Display;
            studio.Begin(next,prefs,display ? T("menu.display.title") : promptTitle,
                display ? DisplayCountdown(Mathf.CeilToInt(displayTime)) : prompt,0);
            studio.Add(new(374,416,244,59),T(display ? "menu.display.revert" : "menu.action.cancel"),_=>Back(),RowStyle.Return);
            studio.Add(new(652,416,250,59),T(display ? "menu.display.keep" : "menu.action.confirm"),_=> {
                if (display) ConfirmDisplay();
                else accept?.Invoke();
            },display ? RowStyle.Primary : RowStyle.Danger);
        }
        studio.End(focus,note);
    }

    private void Ask(string heading,string message,Action action)
    {
        previous=page;
        focusBefore=studio.Focus;
        promptTitle=heading;
        prompt=message;
        accept=action;
        ShowPage(Page.Confirm);
    }

    private void Child(Page screen)
    {
        parent=page;
        parentFocus=studio.Focus;
        tab=0;
        ShowPage(screen);
    }

    private void Leave(bool quit)
    {
        void DoLeave()
        {
            if (quit) CloseGame();
            else ShowPage(Page.Cover);
        }
        if (game.Phase == Stage.Day) Save();
        if (Temporary && !quick)
            Ask(T("menu.leave.unsaved"),T("menu.leave.read_only"),DoLeave);
        else if (game.Phase == Stage.Night || quit)
            Ask(T(quit ? "menu.action.quit" : "menu.action.home"),quick ? T("menu.leave.temporary") :
                game.Phase == Stage.Night ? T("menu.pause.restore",game.Night) :
                T("menu.leave.prompt"),DoLeave);
        else DoLeave();
    }

    private void QuitPrompt()
    {
        if (page == Page.Cover) Ask(T("menu.action.quit"),T("menu.leave.prompt"),CloseGame);
        else Leave(true);
    }

    private void Back()
    {
        switch(page)
        {
            case Page.Cover: QuitPrompt(); break;
            case Page.Saves: ShowPage(Page.Cover,1); break;
            case Page.Help:
            case Page.Options: ShowPage(parent,parentFocus); break;
            case Page.Confirm: ShowPage(previous,focusBefore); break;
            case Page.Display: RevertDisplay(); break;
            case Page.Pause: ShowPage(Page.Closed); break;
        }
    }

    private bool previewByKey;

    private void EndBoardPreview()
    {
        if (!studio.ShowingBoard) return;
        studio.Preview(false);
        world.Visible = !studio.JacketBackground;
    }

    private bool PreviewInput(InputEvent e)
    {
        if (!studio.CanPreview || studio.Dragging) return false;
        bool key = e is InputEventKey { Keycode: Key.P, Echo: false };
        bool mouse = e is InputEventMouseButton { ButtonIndex: MouseButton.Left };
        if (studio.ShowingBoard)
        {
            if ((previewByKey ? key : mouse) && !e.IsPressed() ||
                e is InputEventKey { Keycode: Key.Escape, Pressed: true } ||
                e is InputEventMouseButton { ButtonIndex: MouseButton.Right, Pressed: true })
                EndBoardPreview();
            return true;
        }
        if (!e.IsPressed() || !(key || mouse && Studio.PreviewButton.HasPoint(((InputEventMouseButton)e).Position)))
            return false;
        if (sliderDirty) FinishSlider();
        previewByKey = key;
        world.Visible = true;
        world.Display(game,-1,aim,previewAngle,ActiveTool,prefs.Reduced,0);
        studio.Preview(true);
        return true;
    }

    private void MenuInput(InputEvent e)
    {
        if (PreviewInput(e)) return;
        int oldCombat = prefs.Combat, oldAlerts = prefs.Alerts;
        void Feedback()
        {
            if (studio.Dragging) return;
            if (oldCombat != prefs.Combat) sound.Play(Cue.Bolt);
            else if (oldAlerts != prefs.Alerts) sound.Play(Cue.Ready);
            else sound.Play(Cue.Select);
        }
        if (e is InputEventMouseButton { Pressed:false, ButtonIndex:MouseButton.Left })
        {
            if (sliderDirty) FinishSlider();
            else studio.EndDrag();
            return;
        }
        if (e is InputEventMouseMotion motion)
        {
            if (studio.Hover(motion.Position)) sound.Play(Cue.Hover);
            return;
        }
        if (e is InputEventMouseButton { Pressed:true } b)
        {
            if (b.ButtonIndex == MouseButton.Right) Back();
            else if (b.ButtonIndex == MouseButton.Left && studio.Press(b.Position)) Feedback();
        }
        if (e is InputEventKey { Pressed:true } key)
        {
            if (key.Echo && key.Keycode is not (Key.Up or Key.Down or Key.Left or Key.Right)) return;
            if (key.Keycode == Key.Escape) Back();
            else if (studio.Navigate(key.Keycode,key.ShiftPressed)) Feedback();
        }
    }
}
