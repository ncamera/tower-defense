using Godot;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;

internal static class Words
{
    private static readonly Dictionary<string,CompositeFormat> English = Load(".en.json");
    private static readonly Dictionary<string,CompositeFormat> SpanishText = Load(".es.json");
    public static readonly HashSet<string> Missing = new();
    public static bool Expanded { get; set; }
    public static bool Spanish
    {
        get;
        set
        {
            field = value;
            TranslationServer.SetLocale(value ? "es_AR" : "en_US");
        }
    }
    public static CultureInfo Culture => CultureInfo.GetCultureInfo(Spanish ? "es-AR" : "en-US");

    private static Dictionary<string,CompositeFormat> Load(string suffix)
    {
        var result = new Dictionary<string,CompositeFormat>(StringComparer.Ordinal);
        var assembly = typeof(Words).Assembly;
        foreach (string name in assembly.GetManifestResourceNames())
        {
            if (!name.EndsWith(suffix,StringComparison.Ordinal)) continue;
            using var file = assembly.GetManifestResourceStream(name) ?? throw new InvalidDataException(name);
            using var catalog = JsonDocument.Parse(file);
            foreach (var item in catalog.RootElement.EnumerateObject())
            {
                string? message = item.Value.GetString();
                if (string.IsNullOrWhiteSpace(message) || !result.TryAdd(item.Name,CompositeFormat.Parse(message)))
                    throw new InvalidDataException($"Invalid message {item.Name} in {name}");
            }
        }
        if (result.Count == 0) throw new InvalidDataException(suffix);
        return result;
    }

    public static string T(string id, params object[] args)
    {
        if (id.Length == 0) return "";
        if (!(Spanish ? SpanishText : English).TryGetValue(id,out var value))
        {
            if (Missing.Add(id)) GD.PushWarning($"Untranslated: {id}");
            if (!English.TryGetValue(id,out value)) return id;
        }
        string message = Render(id,value,args);
        // Stress the custom canvas after formatting, keeping variable syntax intact.
        if (!Expanded) return message;
        return "[" + message + new string('~',(message.Length + 3) / 4) + "]";
    }

    private static string Render(string id,CompositeFormat value,object[] args)
    {
        if (value.MinimumArgumentCount != args.Length)
            throw new FormatException($"Message {id} needs {value.MinimumArgumentCount} arguments, got {args.Length}.");
        if (args.Length != 0) return string.Format(Culture,value,args);
        // A literal-only CompositeFormat can return its original escaped text.
        string literal = value.Format;
        return literal.AsSpan().IndexOfAny('{','}') < 0 ? literal : string.Format(Culture,literal,args);
    }

    public static string DisplayCountdown(int seconds) =>
        T(seconds == 1 ? "menu.display.seconds_one" : "menu.display.seconds_other",seconds);
    public static string Percent(int percent) => (percent / 100m).ToString("P0",Culture);
    public static string LocalTimestamp(DateTime utc) => utc.ToLocalTime().ToString("g",Culture);

    private static int layout = -1;
    private static string movement = "WASD";
    public static string MovementKeys
    {
        get
        {
            if (DisplayServer.GetName() == "headless") return movement;
            int current = DisplayServer.KeyboardGetCurrentLayout();
            if (current == layout) return movement;
            layout = current;
            var result = new StringBuilder(4);
            foreach (Key key in new[] { Key.W, Key.A, Key.S, Key.D })
            {
                long label = (long)DisplayServer.KeyboardGetLabelFromPhysical(key);
                result.Append(label is > 32 and <= char.MaxValue && !char.IsSurrogate((char)label)
                    ? (char)label : (char)key);
            }
            return movement = result.ToString();
        }
    }

    public static void VerifyResources()
    {
        if (Render("",CompositeFormat.Parse("{{}}"),[]) != "{}")
            throw new InvalidDataException("Escaped braces changed during rendering.");
        bool rejected = false;
        try { Render("",English.Values.First(format => format.MinimumArgumentCount > 0),[]); }
        catch (FormatException) { rejected = true; }
        if (!rejected) throw new InvalidDataException("Missing format arguments were accepted.");
        if (English.Count != SpanishText.Count) throw new InvalidDataException("Incomplete catalogs");
        var body = GD.Load<FontFile>("res://Signika.ttf");
        var display = GD.Load<FontFile>("res://Grenze.ttf");
        string sample = English["menu.cover.name"].Format;
        using var reading = PrintFonts.Body();
        using var action = PrintFonts.Body(700);
        if (reading.GetStringSize(sample,fontSize:80).X == action.GetStringSize(sample,fontSize:80).X)
            throw new InvalidDataException("Font weight did not affect the interface.");
        foreach (var (id,source) in English)
        {
            var translation = SpanishText[id];
            if (source.MinimumArgumentCount != translation.MinimumArgumentCount)
                throw new InvalidDataException($"Format mismatch {id}");
            foreach (string message in new[] { source.Format,translation.Format })
            {
                foreach (char c in message)
                    if (!char.IsWhiteSpace(c) && (!body.HasChar(c) || !display.HasChar(c)))
                        throw new InvalidDataException($"Font coverage {id} U+{(int)c:X4}");
            }
        }
        GD.Print($"Verified {English.Count} bilingual messages and both font faces.");
    }
}
