using Godot;
using System;
using static Words;

public partial class Cinderwatch
{
    private float displayTime;
    private int oldResolution;
    private bool oldFullscreen;
    private Vector2I oldSize, oldPosition;

    private void ApplyPreferences(bool initial=false)
    {
        if (Words.Spanish != prefs.Spanish) noticeLeft = 0;
        Words.Spanish = prefs.Spanish;
        DisplayServer.WindowSetTitle(T("menu.cover.name"));
        sound.Master = prefs.Master;
        sound.Interface = prefs.Interface;
        sound.Combat = prefs.Combat;
        sound.Mute(prefs.Muted || automated && !reel);
        if (prefs.Reduced || !prefs.Shake) shake = 0;
        hud.HighContrast = world.HighContrast = fx.HighContrast = prefs.Contrast;
        hud.LargeText = fx.LargeText = prefs.Large;
        hud.Hints = prefs.Hints;
        world.LowFlash = fx.LowFlash = prefs.LowFlash;
        if (initial && !Isolated) ApplyWindow();
        ApplyQuality();
    }

    private static int ScalePercent(int preset) => preset switch { 0 => 67, 1 => 85, _ => 100 };

    private void ApplyQuality()
    {
        var viewport = GetViewport();
        viewport.Scaling3DScale = ScalePercent(prefs.Quality) / 100f;
        viewport.Msaa3D = prefs.Quality switch { 0 => Viewport.Msaa.Disabled, 1 => Viewport.Msaa.Msaa2X, _ => Viewport.Msaa.Msaa4X };
        world.Quality(prefs.Quality);
        fx.ParticleLimit = (prefs.Quality switch {0 => 0, 1 => 100, _ => 315}) * prefs.Particles / 100;
        if (!automated || measuring)
        {
            Engine.MaxFps = prefs.Limit;
            if (DisplayServer.GetName() != "headless")
                DisplayServer.WindowSetVsyncMode(prefs.Vsync ? DisplayServer.VSyncMode.Enabled : DisplayServer.VSyncMode.Disabled);
        }
    }

    private void SavePreferences()
    {
        if (!Isolated && preferencesWritable) preferencesFailed = !prefs.Store(preferenceFile,preferenceLease);
    }

    private void ApplyWindow()
    {
        if (DisplayServer.GetName() == "headless") return;
        var window = GetWindow();
        window.Mode = prefs.Fullscreen ? Window.ModeEnum.Fullscreen : Window.ModeEnum.Windowed;
        if (prefs.Fullscreen) return;
        var work = DisplayServer.ScreenGetUsableRect(window.CurrentScreen);
        prefs.Resolution = Math.Min(prefs.Resolution,WindowSizes()-1);
        int width = Preferences.Widths[prefs.Resolution];
        width = Math.Min(width,Math.Max(640,Math.Min(work.Size.X-24,(work.Size.Y-56)*16/9))) / 16 * 16;
        window.Size = new(width,width*9/16);
        window.Position = work.Position+(work.Size-window.Size)/2;
    }

    private void PreviewDisplay(bool mode,int direction)
    {
        oldResolution = prefs.Resolution;
        oldFullscreen = prefs.Fullscreen;
        oldPosition = GetWindow().Position;
        oldSize = GetWindow().Size;
        if (mode) prefs.Fullscreen = !prefs.Fullscreen;
        else prefs.Resolution = Cycle(Math.Min(prefs.Resolution,WindowSizes()-1),direction,WindowSizes());
        focusBefore = studio.Focus;
        displayTime = 12;
        ApplyWindow();
        ShowPage(Page.Display);
    }

    private int WindowSizes()
    {
        if (DisplayServer.GetName() == "headless") return Preferences.Widths.Length;
        var size = DisplayServer.ScreenGetUsableRect(GetWindow().CurrentScreen).Size;
        return Math.Max(1,Array.FindLastIndex(Preferences.Widths,w=>w+24<=size.X && w*9/16+56<=size.Y)+1);
    }

    private void ConfirmDisplay()
    {
        SavePreferences();
        ShowPage(Page.Options,focusBefore);
    }

    private void RevertDisplay()
    {
        prefs.Resolution = oldResolution;
        prefs.Fullscreen = oldFullscreen;
        ApplyWindow();
        if (!oldFullscreen && DisplayServer.GetName() != "headless")
        {
            GetWindow().Size = oldSize;
            GetWindow().Position = oldPosition;
        }
        ShowPage(Page.Options,focusBefore);
    }

    private static int Cycle(int current,int step,int count) => (current + step + count) % count;

    private void SettingsRows()
    {
        studio.Begin(Page.Options,prefs,T("menu.action.settings"),T("menu.options.hint"),tab);
        string[] sections = ["menu.tab.game","menu.tab.sound","menu.tab.graphics","menu.tab.access"];
        for(int i=0;i<sections.Length;i++)
        {
            int item=i;
            studio.Add(new(132,205+i*66,250,54),T(sections[i]),_=>{
                tab=item;
                ShowPage(Page.Options,4);
            },RowStyle.Tab);
        }
        int y=198;
        void Option(string name,string value,Action<int>? action,int bar=-1,bool display=false)
        {
            studio.Add(new(446,y,703,50),T(name),action == null ? null : step=>{
                action(step);
                if (display) return;
                ApplyPreferences();
                SavePreferences();
                ShowPage(Page.Options,studio.Focus);
            },RowStyle.Option,value,bar);
            y+=57;
        }
        void Toggle(string name,bool current,Action change,bool enabled=true) =>
            Option(name,T(current ? "menu.options.on" : "menu.options.off"),enabled ? _=>change() : null);
        void Level(string name,int percent,Action<int> set) =>
            Option(name,Percent(percent),d=>set(Math.Clamp(percent+d*5,0,100)),percent);

        switch(tab)
        {
            case 0:
                Option("menu.options.language",T(prefs.Spanish ? "menu.options.spanish" : "menu.options.english"),_=>prefs.Spanish=!prefs.Spanish);
                Option("menu.game.speed",Percent(Preferences.Speeds[prefs.Speed]),d=>prefs.Speed=Cycle(prefs.Speed,d,Preferences.Speeds.Length));
                Toggle("menu.game.focus",prefs.FocusPause,()=>prefs.FocusPause=!prefs.FocusPause);
                Toggle("menu.game.sweep",prefs.Sweep,()=>prefs.Sweep=!prefs.Sweep);
                Toggle("menu.game.hints",prefs.Hints,()=>prefs.Hints=!prefs.Hints);
                break;
            case 1:
                Toggle("menu.sound.mute",prefs.Muted,()=>prefs.Muted=!prefs.Muted);
                Level("menu.sound.volume",prefs.Master,v=>prefs.Master=v);
                Level("menu.sound.combat",prefs.Combat,v=>prefs.Combat=v);
                Level("menu.sound.interface",prefs.Interface,v=>prefs.Interface=v);
                break;
            case 2:
                Option("menu.graphics.display",T(prefs.Fullscreen ? "menu.graphics.fullscreen" : "menu.graphics.windowed"),d=>PreviewDisplay(true,d),display:true);
                Vector2I size = GetWindow().Size;
                Option("menu.graphics.size",prefs.Fullscreen ? T("menu.graphics.native") : T("menu.graphics.dimensions",size.X,size.Y),
                    prefs.Fullscreen || WindowSizes()==1 ? null : d=>PreviewDisplay(false,d),display:true);
                Option("menu.graphics.quality",T(prefs.Quality switch {0=>"menu.graphics.economy",1=>"menu.graphics.balanced",_=>"menu.graphics.fine"},
                    Percent(ScalePercent(prefs.Quality))),
                    d=>prefs.Quality=Cycle(prefs.Quality,d,3));
                Toggle("menu.graphics.sync",prefs.Vsync,()=>prefs.Vsync=!prefs.Vsync);
                Option("menu.graphics.limit",prefs.Limit==0 ? T("menu.graphics.unlimited") : T("menu.graphics.rate",prefs.Limit),
                    d=>prefs.Limit=Preferences.Limits[Cycle(Array.IndexOf(Preferences.Limits,prefs.Limit),d,Preferences.Limits.Length)]);
                if (prefs.Quality == 0 || prefs.Reduced || prefs.LowFlash) Option("menu.graphics.particles",T("menu.options.off"),null);
                else Level("menu.graphics.particles",prefs.Particles,v=>prefs.Particles=v);
                break;
            case 3:
                Toggle("menu.access.text",prefs.Large,()=>prefs.Large=!prefs.Large);
                Toggle("menu.access.contrast",prefs.Contrast,()=>prefs.Contrast=!prefs.Contrast);
                Toggle("menu.access.motion",prefs.Reduced,()=>prefs.Reduced=!prefs.Reduced);
                Toggle("menu.access.shake",prefs.Shake && !prefs.Reduced,()=>prefs.Shake=!prefs.Shake,!prefs.Reduced);
                Toggle("menu.access.flash",prefs.LowFlash,()=>prefs.LowFlash=!prefs.LowFlash);
                break;
        }
        studio.Add(new(134,606,245,48),T("menu.action.back"),_=>Back(),RowStyle.Return);
    }
}
