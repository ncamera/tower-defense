using Godot;
using System;
using System.IO;
using System.Text.Json;
using File = System.IO.File;

internal sealed class Preferences
{
    public bool Spanish { get; set; } = OS.GetLocaleLanguage() == "es";
    public int Speed { get; set; } = 2;
    public bool FocusPause { get; set; } = true;
    public bool Sweep { get; set; }
    public bool Hints { get; set; } = true;
    public int Master { get; set; } = 85;
    public int Combat { get; set; } = 85;
    public int Interface { get; set; } = 90;
    public bool Muted { get; set; }
    public bool Reduced { get; set; }
    public bool LowFlash { get; set; }
    public bool Shake { get; set; } = true;
    public bool Contrast { get; set; }
    public bool Large { get; set; }
    public bool Fullscreen { get; set; }
    public int Resolution { get; set; } = 1;
    public int Quality { get; set; } = 1;
    public int Limit { get; set; } = 60;
    public bool Vsync { get; set; } = true;
    public int Particles { get; set; } = 100;
    public bool CustomPointer { get; set; }
    public int SensitivityX { get; set; } = 70;
    public int SensitivityY { get; set; } = 70;
    public int CursorSize { get; set; } = 100;
    public int Precision { get; set; } = 40;
    public bool InvertY { get; set; }
    public bool ShowFps { get; set; }
    public bool ShowCounts { get; set; } = true;
    public bool Trails { get; set; } = true;
    public bool MuteBackground { get; set; } = true;
    public int Alerts { get; set; } = 90;
    public bool Duck { get; set; } = true;
    public int ShakeStrength { get; set; } = 75;
    public int ImpactScale { get; set; } = 100;
    public int Recoil { get; set; } = 100;
    public int Brightness { get; set; } = 100;
    public bool ImpactLights { get; set; } = true;
    // -1 follows the selected preset. Explicit overrides survive other edits.
    public int ShadowLevel { get; set; } = -1;
    public int Antialiasing { get; set; } = -1;
    public int RenderScale { get; set; } = -1;
    public static readonly int[] Scales = [50,67,75,85,100,125,150];
    public int EffectiveScale() => RenderScale < 0 ? Quality switch { 0 => 67, 1 => 85, _ => 100 } : RenderScale;
    public int EffectiveAA() => Antialiasing < 0 ? Quality : Antialiasing;
    public int EffectiveShadows() => ShadowLevel < 0 ? Quality : ShadowLevel;
    public bool AllowLight() => ImpactLights && !LowFlash && !Reduced && !Contrast && Quality > 0;
    public int ParticleBudget() => Reduced || LowFlash ? 0 : (Quality switch { 0 => 0, 1 => 100, _ => 315 }) * Particles / 100;
    public static readonly int[] Widths = [960,1280,1600,1920,2560,3840];
    public static readonly int[] Limits = [30,60,75,90,120,144,165,180,240,0];
    public static readonly int[] Speeds = [50,75,100,125,150];

    public static Preferences Load(string path, Workshop original, out bool writable)
    {
        writable = true;
        var initial = new Preferences { Muted = original.Muted, Reduced = original.Reduced };
        try
        {
            if (!File.Exists(path)) return initial;
            using var snapshot = Workshop.OpenSnapshot(path);
            using var document = JsonDocument.Parse(snapshot.ReadToEnd());
            var p = document.RootElement.Deserialize<Preferences>();
            // Legacy alerts shared combat and interface channels. Do not unmute them.
            if (p != null && !document.RootElement.TryGetProperty(nameof(Alerts),out _))
                p.Alerts = Math.Min(p.Combat,p.Interface);
            if (p != null && p.Quality is >= 0 and <= 2 && (uint)p.Speed < Speeds.Length
                && (uint)p.Resolution < Widths.Length && Array.IndexOf(Limits,p.Limit) >= 0
                && p.Master is >= 0 and <= 100 && p.Combat is >= 0 and <= 100
                && p.Interface is >= 0 and <= 100 && p.Particles is >= 0 and <= 100
                && p.SensitivityX is >= 25 and <= 200 && p.SensitivityY is >= 25 and <= 200
                && p.Precision is >= 10 and <= 90 && p.CursorSize is >= 75 and <= 200
                && p.Alerts is >= 0 and <= 100 && p.ShakeStrength is >= 0 and <= 100
                && p.Recoil is >= 0 and <= 100 && p.ImpactScale is >= 50 and <= 150
                && p.Brightness is >= 75 and <= 125 && p.ShadowLevel is >= -1 and <= 2
                && p.Antialiasing is >= -1 and <= 3
                && (p.RenderScale == -1 || Array.IndexOf(Scales,p.RenderScale) >= 0))
                return p;
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException) { }
        writable = false;
        return initial;
    }

    internal static FileStream? OpenLease(string path)
    {
        try
        {
            return new FileStream(path + ".lock", FileMode.OpenOrCreate,
                System.IO.FileAccess.ReadWrite, FileShare.None);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return null; }
    }

    public bool Store(string path, FileStream? writer)
    {
        if (writer == null || !writer.CanWrite || writer.Name != Path.GetFullPath(path+".lock")) return false;
        try
        {
            File.WriteAllText(path + ".tmp", JsonSerializer.Serialize(this));
            if (File.Exists(path)) File.Replace(path+".tmp",path,null);
            else File.Move(path+".tmp",path);
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            GD.PushWarning(e.Message);
            return false;
        }
    }
}
