using Godot;
using Defense;
using System;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using File = System.IO.File;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
internal sealed class Workshop
{
    [JsonRequired] public int Embers { get; set; }
    [JsonRequired] public int Version { get; set; } = 3;
    [JsonRequired] public int Plates { get; set; }
    [JsonRequired] public int Cleared { get; set; }
    [JsonRequired]
    public bool Muted { get; set; }
    [JsonRequired]
    public bool Reduced { get; set; }
    public Checkpoint? Run { get; set; }
    public DateTime SavedUtc { get; set; }
    internal int Refunded { get; private set; }
    private int migratingFrom;

    [JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
    private sealed class Legacy
    {
        [JsonRequired] public int Embers { get; set; }
        [JsonRequired] public int[] Ranks { get; set; } = [];
        public bool Muted { get; set; }
        public bool Reduced { get; set; }
    }

    private bool Valid() => Embers is >= 0 and <= 100000090 && Cleared is >= 0 and <= PrintTree.MaxEdition
        && PrintTree.Valid(Plates) && (Run == null ||
            Run.Plates == Plates && Run.Edition <= Cleared + 1 && Siege.ValidCheckpoint(Run));

    private static Workshop? Read(string json, DateTime lastWriteUtc)
    {
        using var document = JsonDocument.Parse(json, new JsonDocumentOptions { AllowDuplicateProperties = false });
        var root = document.RootElement;
        if (root.ValueKind != JsonValueKind.Object) return null;
        if (root.TryGetProperty("Version", out _))
        {
            var saved = root.Deserialize<Workshop>();
            if (saved == null || !saved.Valid()) return null;
            bool hasRun = root.TryGetProperty(nameof(Run), out _);
            bool hasDate = root.TryGetProperty(nameof(SavedUtc), out _);
            if (saved.Version == 3)
                return hasRun && hasDate && saved.SavedUtc.Kind == DateTimeKind.Utc ? saved : null;
            if (saved.Version != 2 || hasRun || hasDate) return null;
            saved.Version = 3;
            saved.migratingFrom = 2;
            saved.SavedUtc = lastWriteUtc;
            return saved;
        }
        var old = root.Deserialize<Legacy>();
        if (old is not { Embers: >= 0 and <= 100000000, Ranks.Length: 3 }
            || !Array.TrueForAll(old.Ranks, rank => rank is >= 0 and <= 4)) return null;
        int refund = 0;
        foreach (int rank in old.Ranks) refund += 3 * rank * (rank + 1) / 2;
        return new Workshop { Embers = old.Embers + refund, Refunded = refund, migratingFrom = 1,
            Muted = old.Muted, Reduced = old.Reduced, SavedUtc = lastWriteUtc };
    }

    // Lock a stable sibling because the data file itself is replaced on each save.
    internal static Workshop Open(string path, out FileStream? lease)
    {
        lease = null;
        try
        {
            try { lease = new FileStream(path + ".lock", FileMode.OpenOrCreate, System.IO.FileAccess.ReadWrite, FileShare.None); }
            catch (IOException) { /* A second window can still play with a read-only snapshot. */ }
            if (!File.Exists(path)) return new Workshop();
            using var snapshot = OpenSnapshot(path);
            if (Read(snapshot.ReadToEnd(), File.GetLastWriteTimeUtc(path)) is Workshop saved) return saved;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            GD.PushWarning($"Workshop could not be read: {e.Message}");
        }
        // Duplicate-key detection also decodes escaped property names. An unpaired
        // UTF-16 surrogate raises InvalidOperationException in System.Text.Json.
        catch (Exception e) when (e is JsonException or InvalidOperationException)
        {
            // Leave the invalid file untouched and release its writer lease below.
        }
        lease?.Dispose();
        lease = null;
        return new Workshop();
    }

    // A second instance may still be reading the old version when the owner replaces it.
    internal static StreamReader OpenSnapshot(string path) =>
        new(new FileStream(path, FileMode.Open, System.IO.FileAccess.Read, FileShare.Read | FileShare.Delete));

    internal bool Store(string path, FileStream? lease)
    {
        if (lease == null || !lease.CanWrite || lease.Name != Path.GetFullPath(path + ".lock")
            || Version != 3 || !Valid()) return false;
        DateTime previous = SavedUtc;
        try
        {
            if (migratingFrom != 0)
            {
                string backup = path + $".v{migratingFrom}.bak";
                if (File.Exists(backup) && File.ReadAllText(backup) != File.ReadAllText(path))
                    backup += "." + Guid.NewGuid().ToString("N");
                if (!File.Exists(backup)) File.Copy(path, backup);
                migratingFrom = 0;
            }
            SavedUtc = DateTime.UtcNow;
            File.WriteAllText(path + ".tmp", JsonSerializer.Serialize(this));
            // Windows MoveFileEx can deny overwrite even when readers share deletion.
            if (File.Exists(path)) File.Replace(path + ".tmp", path, null);
            else File.Move(path + ".tmp", path);
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            SavedUtc = previous;
            GD.PushWarning($"Workshop could not be saved: {e.Message}");
            return false;
        }
    }
}
