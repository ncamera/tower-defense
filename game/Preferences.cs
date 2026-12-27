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
    public static readonly int[] Widths = [960,1280,1600,1920,2560,3840];
    public static readonly int[] Limits = [30,60,90,120,144,0];
    public static readonly int[] Speeds = [50,75,100,125,150];

    public static Preferences Load(string path, Workshop original, out bool writable)
    {
        writable = true;
        var initial = new Preferences { Muted = original.Muted, Reduced = original.Reduced };
        try
        {
            if (!File.Exists(path)) return initial;
            using var snapshot = Workshop.OpenSnapshot(path);
            var p = JsonSerializer.Deserialize<Preferences>(snapshot.ReadToEnd());
            if (p != null && p.Quality is >= 0 and <= 2 && (uint)p.Speed < Speeds.Length
                && (uint)p.Resolution < Widths.Length && Array.IndexOf(Limits,p.Limit) >= 0
                && p.Master is >= 0 and <= 100 && p.Combat is >= 0 and <= 100
                && p.Interface is >= 0 and <= 100 && p.Particles is >= 0 and <= 100)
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
