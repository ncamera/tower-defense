using Godot;
using System;
using static Words;

public partial class Cinderwatch
{
    private float displayTime;
    private int oldResolution;
    private bool oldFullscreen;
    private bool sliderDirty;
    private Cue? volumeSample;
    private Vector2I oldSize, oldPosition;
    private readonly record struct RenderSettings(int Scale,int Aa,int Quality,int Shadows,int Limit,bool Vsync);
    private RenderSettings? appliedRender;
    private int renderChanges;

    private void ApplyMute() => sound.Mute(prefs.Muted || automated && !reel || background && prefs.MuteBackground);

    private void ApplyPreferences(bool initial=false)
    {
        if (Words.Spanish != prefs.Spanish) noticeLeft = 0;
        if (initial || Words.Spanish != prefs.Spanish)
        {
            Words.Spanish = prefs.Spanish;
            DisplayServer.WindowSetTitle(T("menu.cover.name"));
        }
        sound.Master = prefs.Master;
        sound.Interface = prefs.Interface;
        sound.Combat = prefs.Combat;
        sound.Alerts = prefs.Alerts;
        sound.Duck = prefs.Duck;
        ApplyMute();
        if (prefs.Reduced || !prefs.Shake) shake = 0;
        hud.HighContrast = world.HighContrast = fx.HighContrast = prefs.Contrast;
        hud.LargeText = fx.LargeText = prefs.Large;
        meter.Large = prefs.Large;
        hud.Hints = prefs.Hints;
        world.LowFlash = fx.LowFlash = prefs.LowFlash;
        world.Recoil = prefs.Reduced ? 0 : prefs.Recoil / 100f;
        world.Brightness = prefs.Brightness / 100f;
        world.ImpactLights = prefs.AllowLight();
        fx.ShowCounts = prefs.ShowCounts;
        fx.ParticleLimit = prefs.ParticleBudget();
        fx.Trails = prefs.Trails && fx.ParticleLimit > 0;
        fx.ImpactScale = prefs.ImpactScale / 100f;
        if (initial && !Isolated) ApplyWindow();
        ApplyQuality();
    }

    private void ApplyQuality()
    {
        var next = new RenderSettings(prefs.EffectiveScale(),prefs.EffectiveAA(),prefs.Quality,
            prefs.EffectiveShadows(),prefs.Limit,prefs.Vsync);
        var old = appliedRender;
        if (next == old) return;
        if (next.Scale != old?.Scale) GetViewport().Scaling3DScale = next.Scale / 100f;
        if (next.Aa != old?.Aa) GetViewport().Msaa3D = (Viewport.Msaa)next.Aa;
        if (next.Quality != old?.Quality || next.Shadows != old?.Shadows)
            world.Quality(next.Quality,next.Shadows);
        if (!automated || measuring)
        {
            if (next.Limit != old?.Limit) Engine.MaxFps = next.Limit;
            if (next.Vsync != old?.Vsync && DisplayServer.GetName() != "headless")
                DisplayServer.WindowSetVsyncMode(next.Vsync ? DisplayServer.VSyncMode.Enabled : DisplayServer.VSyncMode.Disabled);
        }
        appliedRender = next;
        renderChanges++;
    }

    private void SavePreferences()
    {
        sliderDirty = false;
        volumeSample = null;
        if (!Isolated && preferencesWritable) preferencesFailed = !prefs.Store(preferenceFile,preferenceLease);
    }

    private void FinishSlider()
    {
        studio.EndDrag();
        if (volumeSample is Cue cue && !background) sound.Play(cue);
        SavePreferences();
        if (page == Page.Options) ShowPage(Page.Options,studio.Focus);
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
        if (sliderDirty) SavePreferences();
        oldResolution = prefs.Resolution;
        oldFullscreen = prefs.Fullscreen;
        oldPosition = GetWindow().Position;
        oldSize = GetWindow().Size;
        if (mode) prefs.Fullscreen = !prefs.Fullscreen;
        else prefs.Resolution = NextResolution(oldSize.X,direction,WindowSizes());
        focusBefore = studio.Focus;
        displayTime = 12;
        ApplyWindow();
        ShowPage(Page.Display);
    }

    // A manually resized window may be between presets or outside the list.
    private static int NextResolution(int width,int direction,int count)
    {
        for (int i = 0; i < count; i++)
        {
            int index = direction > 0 ? i : count - i - 1;
            if (direction > 0 ? Preferences.Widths[index] > width : Preferences.Widths[index] < width)
                return index;
        }
        return direction > 0 ? 0 : count - 1;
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

    private const int GameTab = 0, MouseTab = 1, SoundTab = 2, DisplayTab = 3,
        RenderTab = 4, ImpactTab = 5, AccessTab = 6;
    private static readonly string[] Sections = ["menu.tab.game","menu.tab.mouse","menu.tab.sound",
        "menu.tab.graphics","menu.tab.render","menu.tab.impact","menu.tab.access"];

    private void SettingsRows()
    {
        string help = tab switch
        {
            MouseTab => prefs.CustomPointer ? "menu.mouse.hint" : "menu.mouse.native_hint",
            RenderTab => "menu.render.hint",
            DisplayTab => "menu.graphics.hint",
            SoundTab => "menu.sound.hint",
            ImpactTab => "menu.impact.hint",
            AccessTab => "menu.access.hint",
            _ => "menu.options.hint"
        };
        studio.Begin(Page.Options,prefs,T("menu.action.settings"),T(help),tab);
        studio.CanPreview = tab is DisplayTab or RenderTab;
        studio.PreviewPen = tab == MouseTab && prefs.CustomPointer;
        for (int i = 0; i < Sections.Length; i++)
        {
            int item = i;
            studio.Add(new(132,197+i*56,250,47),T(Sections[i]),_=>{
                tab = item;
                ShowPage(Page.Options,Sections.Length);
            },RowStyle.Tab,icon:item switch
            {
                GameTab => Emblem.Game, MouseTab => Emblem.Mouse, SoundTab => Emblem.Sound,
                DisplayTab => Emblem.Display, RenderTab => Emblem.Render, ImpactTab => Emblem.Impact,
                AccessTab => Emblem.Access, _ => Emblem.None
            });
        }
        int y = 197;
        void Changed()
        {
            ApplyPreferences();
            SavePreferences();
            ShowPage(Page.Options,studio.Focus);
        }
        void Option(string name,string value,Action<int> action,int bar=-1,bool display=false,
            Action<float>? slide=null,string? blocked=null,bool? toggle=null)
        {
            studio.Add(new(446,y,703,47),T(name),blocked != null ? null : step=>{
                action(step);
                if (!display) Changed();
            },RowStyle.Option,blocked == null || display ? value : T("menu.options.saved",value),
                bar,slide,blocked == null ? "" : T(blocked),toggle);
            y+=56;
        }
        void Toggle(string name,bool current,Action change,string? blocked=null) =>
            Option(name,T(current ? "menu.options.on" : "menu.options.off"),_=>change(),blocked:blocked,toggle:current);
        void Level(string name,int current,Action<int> set,int min=0,int max=100,string? blocked=null,Cue? sample=null)
        {
            Option(name,Percent(current),d=>set(Math.Clamp(current+d*5,min,max)),
                (current-min)*100/(max-min),slide:ratio=>{
                    int next = min + Mathf.RoundToInt(ratio*(max-min)/5)*5;
                    if (next == current) return;
                    set(next);
                    // Update the preview live. Commit once on release.
                    ApplyPreferences();
                    sliderDirty = true;
                    volumeSample = sample;
                    ShowPage(Page.Options,studio.Focus);
                },blocked:blocked);
        }
        string Auto(bool automatic,string value) => automatic ? T("menu.render.auto",value) : value;
        string? motion = prefs.Reduced ? "menu.lock.motion" : null;
        string? particles = motion ?? (prefs.LowFlash ? "menu.lock.flash" :
            prefs.Quality == 0 ? "menu.lock.economy" : null);

        switch(tab)
        {
            case GameTab:
                Option("menu.options.language",T(prefs.Spanish ? "menu.options.spanish" : "menu.options.english"),_=>prefs.Spanish=!prefs.Spanish);
                Option("menu.game.speed",Percent(Preferences.Speeds[prefs.Speed]),d=>prefs.Speed=Cycle(prefs.Speed,d,Preferences.Speeds.Length));
                Toggle("menu.game.focus",prefs.FocusPause,()=>prefs.FocusPause=!prefs.FocusPause);
                Toggle("menu.game.sweep",prefs.Sweep,()=>{
                    prefs.Sweep = !prefs.Sweep;
                    ApplySweepDefault(prefs.Sweep);
                });
                Toggle("menu.game.hints",prefs.Hints,()=>prefs.Hints=!prefs.Hints);
                Toggle("menu.game.counts",prefs.ShowCounts,()=>prefs.ShowCounts=!prefs.ShowCounts);
                break;
            case MouseTab:
                string? system = prefs.CustomPointer ? null : "menu.lock.pointer";
                Option("menu.mouse.mode",T(prefs.CustomPointer ? "menu.mouse.custom" : "menu.mouse.native"),_=>prefs.CustomPointer=!prefs.CustomPointer);
                Level("menu.mouse.x",prefs.SensitivityX,v=>prefs.SensitivityX=v,25,200,system);
                Level("menu.mouse.y",prefs.SensitivityY,v=>prefs.SensitivityY=v,25,200,system);
                Level("menu.mouse.precision",prefs.Precision,v=>prefs.Precision=v,10,90,system);
                Level("menu.mouse.size",prefs.CursorSize,v=>prefs.CursorSize=v,75,200,system);
                Toggle("menu.mouse.invert",prefs.InvertY,()=>prefs.InvertY=!prefs.InvertY,system);
                studio.Add(new(446,y,703,47),T("menu.mouse.reset"),_=>{
                    prefs.CustomPointer = prefs.InvertY = false;
                    prefs.SensitivityX = prefs.SensitivityY = 70;
                    prefs.Precision = 40;
                    prefs.CursorSize = 100;
                    Changed();
                },icon:Emblem.Restart);
                break;
            case SoundTab:
                Toggle("menu.sound.mute",prefs.Muted,()=>prefs.Muted=!prefs.Muted);
                Level("menu.sound.volume",prefs.Master,v=>prefs.Master=v,sample:Cue.Select);
                Level("menu.sound.combat",prefs.Combat,v=>prefs.Combat=v,sample:Cue.Bolt);
                Level("menu.sound.interface",prefs.Interface,v=>prefs.Interface=v,sample:Cue.Select);
                Level("menu.sound.alerts",prefs.Alerts,v=>prefs.Alerts=v,sample:Cue.Ready);
                Toggle("menu.sound.duck",prefs.Duck,()=>prefs.Duck=!prefs.Duck);
                Toggle("menu.sound.background",prefs.MuteBackground,()=>prefs.MuteBackground=!prefs.MuteBackground);
                break;
            case DisplayTab:
                Option("menu.graphics.display",T(prefs.Fullscreen ? "menu.graphics.fullscreen" : "menu.graphics.windowed"),d=>PreviewDisplay(true,d),display:true);
                Vector2I size = GetWindow().Size;
                Option("menu.graphics.size",prefs.Fullscreen ? T("menu.graphics.native") : T("menu.graphics.dimensions",size.X,size.Y),
                    d=>PreviewDisplay(false,d),display:true,blocked:prefs.Fullscreen ? "menu.lock.fullscreen" :
                    WindowSizes()==1 ? "menu.lock.size" : null);
                Toggle("menu.graphics.sync",prefs.Vsync,()=>prefs.Vsync=!prefs.Vsync);
                Option("menu.graphics.limit",prefs.Limit==0 ? T("menu.graphics.unlimited") : T("menu.graphics.rate",prefs.Limit),
                    d=>prefs.Limit=Preferences.Limits[Cycle(Array.IndexOf(Preferences.Limits,prefs.Limit),d,Preferences.Limits.Length)]);
                Toggle("menu.graphics.fps",prefs.ShowFps,()=>prefs.ShowFps=!prefs.ShowFps);
                Level("menu.graphics.brightness",prefs.Brightness,v=>prefs.Brightness=v,75,125);
                break;
            case RenderTab:
                Option("menu.graphics.quality",T(prefs.Quality switch {0=>"menu.graphics.economy",1=>"menu.graphics.balanced",_=>"menu.graphics.fine"},
                    Percent(prefs.EffectiveScale())),d=>{
                        prefs.Quality=Cycle(prefs.Quality,d,3);
                        prefs.ShadowLevel=prefs.Antialiasing=prefs.RenderScale=-1;
                    });
                Option("menu.render.scale",Auto(prefs.RenderScale<0,Percent(prefs.EffectiveScale())),d=>{
                    int i=Cycle(Array.IndexOf(Preferences.Scales,prefs.RenderScale)+1,d,Preferences.Scales.Length+1);
                    prefs.RenderScale=i==0 ? -1 : Preferences.Scales[i-1];
                });
                string shadows=T(prefs.EffectiveShadows() switch { 0=>"menu.options.off",1=>"menu.render.medium",_=>"menu.render.high" });
                Option("menu.render.shadows",Auto(prefs.ShadowLevel<0,shadows),d=>prefs.ShadowLevel=Cycle(prefs.ShadowLevel+1,d,4)-1);
                string aa=prefs.EffectiveAA()==0 ? T("menu.options.off") : T("menu.render.samples",1 << prefs.EffectiveAA());
                Option("menu.render.aa",Auto(prefs.Antialiasing<0,aa),d=>prefs.Antialiasing=Cycle(prefs.Antialiasing+1,d,5)-1);
                Level("menu.graphics.particles",prefs.Particles,v=>prefs.Particles=v,blocked:particles);
                Toggle("menu.render.lights",prefs.ImpactLights,()=>prefs.ImpactLights=!prefs.ImpactLights,
                    particles ?? (prefs.Contrast ? "menu.lock.contrast" : null));
                break;
            case ImpactTab:
                Level("menu.impact.marks",prefs.ImpactScale,v=>prefs.ImpactScale=v,50,150);
                Level("menu.impact.recoil",prefs.Recoil,v=>prefs.Recoil=v,blocked:motion);
                Toggle("menu.impact.trails",prefs.Trails,()=>prefs.Trails=!prefs.Trails,
                    particles ?? (prefs.ParticleBudget() == 0 ? "menu.lock.particles" : null));
                Toggle("menu.access.shake",prefs.Shake,()=>prefs.Shake=!prefs.Shake,motion);
                Level("menu.impact.strength",prefs.ShakeStrength,v=>prefs.ShakeStrength=v,
                    blocked:motion ?? (!prefs.Shake ? "menu.lock.shake" : null));
                break;
            case AccessTab:
                Toggle("menu.access.text",prefs.Large,()=>prefs.Large=!prefs.Large);
                Toggle("menu.access.contrast",prefs.Contrast,()=>prefs.Contrast=!prefs.Contrast);
                Toggle("menu.access.motion",prefs.Reduced,()=>prefs.Reduced=!prefs.Reduced);
                Toggle("menu.access.flash",prefs.LowFlash,()=>prefs.LowFlash=!prefs.LowFlash);
                break;
        }
        studio.Add(new(134,606,245,48),T("menu.action.back"),_=>Back(),RowStyle.Return);
    }
}
