using Defense;
using Godot;
using System;
using System.Buffers.Binary;
using System.Collections.Generic;

internal enum Cue
{
    Hover, Select, Cancel, Build, Sell, Denied, Bolt, Lance, Fire, Bow,
    Ink, Splat, Armor, Fracture, Blast, Skip, Rupture, Breach, Night, Dawn, Victory, Defeat, Upgrade, Ready, Page, Imprint, Chime
}

// Short original one-shots built once at startup. No sample files or per-kill players.
internal sealed class SiegeAudio
{
    private const string Bus = nameof(SiegeAudio);
    private readonly AudioStreamWav[] sounds = new AudioStreamWav[Enum.GetValues<Cue>().Length];
    private readonly AudioStreamPlayer[] voices = new AudioStreamPlayer[14];
    private readonly ulong[] next = new ulong[Enum.GetValues<Cue>().Length];
    private int ui, warning, accentCount;
    private ulong duckUntil;
    private bool muted;
    public int Master = 85, Combat = 85, Interface = 90, Alerts = 90;
    public bool Duck = true;

    public SiegeAudio(Node parent)
    {
        // Keep the limiter local to this scene. The classic mode uses Master directly.
        int bus = AudioServer.BusCount;
        AudioServer.AddBus();
        AudioServer.SetBusName(bus, Bus);
        AudioServer.AddBusEffect(bus, new AudioEffectHardLimiter { CeilingDb = -1.5f, Release = .09f });
        parent.TreeExited += () =>
        {
            int index = AudioServer.GetBusIndex(Bus);
            if (index > 0) AudioServer.RemoveBus(index);
        };
        foreach (Cue cue in Enum.GetValues<Cue>()) sounds[(int)cue] = Make(cue);
        for (int i = 0; i < voices.Length; i++)
        {
            voices[i] = new AudioStreamPlayer { Bus = Bus };
            parent.AddChild(voices[i]);
        }
    }

    public void Mute(bool value)
    {
        muted = value;
        if (muted) foreach (var voice in voices) voice.Stop();
    }

    internal void Contacts(List<Siege.Contact> batch)
    {
        if (Accent(batch) is Cue cue) Play(cue);
    }

    internal void IndirectDeath() => Play(Cue.Splat);

    private static Cue? Accent(List<Siege.Contact> batch)
    {
        if (batch.Count == 0) return null;
        var best = batch[0];
        foreach (var hit in batch)
        {
            if (hit.Heavy != best.Heavy ? hit.Heavy : hit.Lethal) best = hit;
            if (best.Heavy && best.Lethal) break;
        }
        return (best.Heavy, best.Lethal) switch {
            (true, true) => Cue.Fracture, (true, false) => Cue.Armor,
            (false, true) => Cue.Splat, _ => Cue.Ink
        };
    }

    // Independent lanes keep a ricochet or a chain of hits from stealing the stamp.
    private static int Lane(Cue cue) => cue switch {
        Cue.Bolt => 0, Cue.Lance => 1, Cue.Fire => 2, Cue.Bow => 3,
        Cue.Skip => 4, Cue.Rupture => 5, Cue.Imprint => 6, Cue.Blast => 7,
        Cue.Ink or Cue.Splat or Cue.Armor or Cue.Fracture => 8,
        Cue.Breach or Cue.Ready or Cue.Night or Cue.Dawn or Cue.Defeat or Cue.Victory => 12,
        _ => 9
    };

    // Reserve the largest transients for the Seal and alerts. The bus catches
    // coincident peaks after pitch resampling, even with ducking disabled.
    private static int Peak(int lane) => lane switch {
        0 => 2850, 7 => 7400, 8 => 3900, < 7 => 3400, < 12 => 4600, _ => 6800
    };

    private static bool Reserve(Cue cue, ulong now, ulong[] times, bool muted, float volume)
    {
        // All material variants and unmatched deaths share the Ink timer.
        bool accent = Lane(cue) == 8;
        int slot = (int)(accent ? Cue.Ink : cue);
        if (muted || volume <= 0 || now < times[slot]) return false;
        times[slot] = now + (ulong)(cue switch {
            Cue.Hover => 75, Cue.Bolt or Cue.Lance => 110, Cue.Fire => 200,
            Cue.Bow => 170, Cue.Breach => 260, Cue.Skip => 90, Cue.Rupture => 155,
            _ => accent ? 128 : 38
        });
        return true;
    }

    internal static void VerifyMix()
    {
        Siege.Contact ink = new(default, default, Siege.Source.Type, false, false);
        var armor = ink with { Heavy = true };
        if (Accent([]) != null || Accent([ink]) != Cue.Ink
            || Accent([ink with { Lethal = true }, armor, ink]) != Cue.Armor
            || Accent([armor, armor with { Lethal = true }, ink]) != Cue.Fracture
            || Accent([ink, ink with { Lethal = true }]) != Cue.Splat)
            throw new InvalidOperationException("Contact priority failed.");
        var times = new ulong[Enum.GetValues<Cue>().Length];
        if (Reserve(Cue.Splat, 0, times, true, 1) || Reserve(Cue.Splat, 0, times, false, 0)
            || !Reserve(Cue.Splat, 0, times, false, 1) || Reserve(Cue.Armor, 127, times, false, 1)
            || !Reserve(Cue.Fracture, 128, times, false, 1) || Reserve(Cue.Splat, 128, times, false, 1)
            || !Reserve(Cue.Splat, 256, times, false, 1))
            throw new InvalidOperationException("Indirect death shared cooldown or silence failed.");
        foreach (ulong speed in new ulong[] { 100, 150 })
        {
            Array.Clear(times);
            ulong repeat = 12 * 1000 * 100 / (60 * speed);
            if (!Reserve(Cue.Lance, 0, times, false, 1) || Reserve(Cue.Lance, 1, times, false, 1)
                || !Reserve(Cue.Lance, repeat, times, false, 1))
                throw new InvalidOperationException("Shears repeat was lost or unbounded.");
        }
        int bus = AudioServer.GetBusIndex(Bus);
        if (bus < 1 || AudioServer.GetBusEffectCount(bus) != 1
            || AudioServer.GetBusEffect(bus, 0) is not AudioEffectHardLimiter { CeilingDb: <= -1 }
            || Lane(Cue.Breach) != 12 || Lane(Cue.Fracture) >= 9
            || Peak(Lane(Cue.Breach)) <= Peak(Lane(Cue.Bolt)))
            throw new InvalidOperationException("Siege voice budget failed.");
    }

    public void Play(Cue cue, float pitch = 1)
    {
        int id = (int)cue;
        ulong now = Time.GetTicksMsec();
        // The last two voices are reserved for warnings and readiness.
        int lane = Lane(cue);
        bool alert = lane == 12;
        bool battle = lane < 9;
        float volume = Master * (alert ? Alerts : battle ? Combat : Interface) / 10000f;
        if (!Reserve(cue, now, next, muted, volume)) return;
        if (lane == 8) pitch = .94f + (++accentCount * 5 % 9) * .015f;
        if (alert && Duck)
        {
            if (now >= duckUntil)
                for (int i = 0; i < 9; i++)
                    if (voices[i].Playing) voices[i].VolumeDb -= 7;
            duckUntil = now + 310;
        }
        var voice = voices[lane + (alert ? warning++ % 2 : battle ? 0 : ui++ % 3)];
        voice.Stream = sounds[id];
        voice.VolumeDb = Mathf.LinearToDb(volume) - (cue is Cue.Hover or Cue.Skip ? 5 : 0);
        if (battle && Duck && now < duckUntil) voice.VolumeDb -= 7;
        voice.PitchScale = pitch;
        voice.Play();
    }

    private static AudioStreamWav Make(Cue cue)
    {
        const int rate = 24000;
        float duration = cue switch {
            Cue.Hover => .04f, Cue.Bolt => .096f, Cue.Skip => .075f, Cue.Select or Cue.Cancel => .085f,
            Cue.Lance => .098f, Cue.Bow => .145f, Cue.Fire => .175f, Cue.Rupture => .14f,
            Cue.Ink or Cue.Splat or Cue.Armor or Cue.Fracture => .115f,
            Cue.Blast or Cue.Night or Cue.Victory or Cue.Defeat => .82f,
            Cue.Chime => 2.6f, Cue.Breach or Cue.Dawn or Cue.Upgrade => .50f, _ => .26f
        };
        byte[] data = new byte[(int)(duration * rate) * 2];
        int peak = Peak(Lane(cue));
        var random = new Random(197 + (int)cue);
        float brushed = 0, low = 0, body = 0;
        for (int i = 0; i < data.Length / 2; i++)
        {
            float t = i / (float)rate;
            float noise = random.NextSingle() * 2 - 1;
            brushed += .45f * (noise - brushed);
            low += .17f * (brushed - low);
            body += .07f * (low - body);
            float rasp = low - body, edge = brushed - low;
            float tone = cue switch {
                Cue.Hover => Ping(t, 810, 125),
                Cue.Select => Ping(t, 550, 54) + .45f * Ping(t - .012f, 1130, 50),
                Cue.Cancel => Ping(t, 410, 52, -1150),
                Cue.Denied => .7f * Ping(t, 172, 14, -240) + .5f * Ping(t, 194, 17, -240),
                Cue.Build => Ping(t, 138, 23, -310) + .52f * Ping(t-.04f, 415, 27)
                    + .42f * noise * Env(t, 64) + .3f * Ping(t-.065f, 1034, 30),
                Cue.Page => (low * 1.7f + noise * .25f) * (Env(t, 20) + .8f * Env(t - .064f, 23))
                    + .54f * Ping(t - .13f, 149, 34, -550),
                // Wood stop followed by the harder face of the type block.
                Cue.Bolt => .94f * low * Env(t, 105) + .82f * Ping(t, 163, 48, -430)
                    + .44f * Ping(t, 393, 71) + .85f * Ping(t-.027f, 248, 43, -380)
                    + .48f * Ping(t-.027f, 592, 56) + .24f * Ping(t-.028f, 1116, 87)
                    + (.41f * brushed + 1.1f * low) * Env(t-.027f, 96),
                // Two sliding edges close against the rivet.
                Cue.Lance => (rasp + .47f * edge) * Env(t, 24)
                    + edge * (Env(t, 106) + 1.2f * Env(t-.024f, 88))
                    + .65f * Ping(t-.024f, 334, 44) + .49f * Ping(t-.024f, 1567, 24)
                    + .26f * Ping(t-.025f, 1601, 29) + .26f * Ping(t-.026f, 3547, 34),
                Cue.Fire => (2.7f * body + .55f * low) * Env(t, 19) + .64f * Ping(t, 138, 29, -720)
                    + (.56f * edge + 1.3f * rasp) * Math.Min(1, t * 30) * Env(t, 11)
                    + edge * (.64f * Env(t-.041f, 169) + .47f * Env(t-.092f, 172) + .3f * Env(t-.113f, 212)),
                Cue.Bow => (.44f * brushed + 1.4f * low) * Env(t, 91) + .66f * Ping(t, 211, 27, -440)
                    + .5f * Ping(t, 425, 32, -880) + .33f * Ping(t, 646, 49, -1320)
                    + .21f * Ping(t, 873, 57, -1760) + .91f * rasp * Env(t-.018f, 25),
                Cue.Skip => .9f * edge * Env(t, 87) + .54f * Ping(t, 945, 67, -3900)
                    + (low + .37f * brushed) * Env(t-.018f, 122),
                Cue.Rupture => Ping(t, 188, 24, -1020) + 2.2f * low * Env(t, 20)
                    + .54f * brushed * (Env(t, 120) + Env(t-.049f, 127) + Env(t-.087f, 91)),
                // Wet slap and droplets, or a short plate knock and scattering shards.
                Cue.Ink or Cue.Splat => (2.1f * low + .36f * brushed) * Env(t, 57)
                    + .67f * Ping(t, 244, 58, -3400) + .36f * Ping(t-.016f, 557, 92, 9600)
                    + (cue == Cue.Splat ? 2.6f * body * Env(t-.013f, 31) + Ping(t-.014f, 142, 39, -1120)
                        + 1.8f * rasp * (Env(t-.032f, 80) + Env(t-.064f, 113)) : 0),
                Cue.Armor or Cue.Fracture => .68f * Ping(t, 391, 40) + .58f * Ping(t, 859, 22)
                    + .29f * Ping(t, 898, 29) + .38f * Ping(t, 2474, 32) + .79f * brushed * Env(t, 110)
                    + (cue == Cue.Fracture ? .84f * Ping(t-.017f, 162, 39, -1200)
                        + .52f * Ping(t-.035f, 1671, 41) + .32f * Ping(t-.053f, 3494, 56)
                        + (.67f * brushed + 1.25f * rasp) * (Env(t-.017f, 81) + Env(t-.053f, 98) + Env(t-.077f, 139)) : 0),
                Cue.Blast => 1.35f * Ping(t, 147, 22, -980) + 1.15f * Ping(t-.012f, 78, 8, -57)
                    + .55f * Ping(t-.012f, 155, 12, -114) + .43f * Ping(t, 486, 46)
                    + (1.84f * low + .48f * brushed) * Env(t, 62) + 2.4f * body * Env(t, 6)
                    + .63f * Ping(t-.046f, 237, 37) + 1.2f * low * Env(t-.046f, 55)
                    + .64f * rasp * Env(t-.114f, 13) + .59f * Ping(t-.141f, 106, 16, -171),
                // A single cracked bell with paired, slightly detuned bronze modes.
                Cue.Chime => .46f * Ping(t, 202, 1.8f) + .35f * Ping(t, 204, 2.1f)
                    + .34f * Ping(t, 478, 2.6f) + .22f * Ping(t, 781, 3.7f)
                    + .28f * Ping(t, 1191, 5.4f) + (low + body) * Env(t, 38),
                Cue.Breach => .72f * Ping(t, 103, 9, -90) + .38f * Ping(t, 197, 10, -130) + low * Env(t, 15),
                Cue.Night => .74f * Ping(t, 104, 4, -24) + .41f * Ping(t, 208, 5, -48) + low * Env(t, 7),
                Cue.Defeat => Ping(t, 159, 5, -90) + .52f * Ping(t-.09f, 118, 5, -65),
                Cue.Ready => .58f * Ping(t, 823, 20) + .3f * Ping(t, 1687, 25),
                Cue.Imprint => .8f * Ping(t, 105, 17, -182) + 1.4f * low * Env(t, 18)
                    + .4f * Ping(t-.04f, 965, 32) + (brushed + low) * Env(t-.076f, 65),
                Cue.Sell => .72f * Ping(t, 1220, 24) + .38f * Ping(t-.034f, 1840, 26),
                Cue.Dawn => .6f * Ping(t, 611, 10) + .22f * Ping(t-.08f, 1222, 11),
                Cue.Upgrade => .68f * Ping(t, 299, 15, 240) + .33f * Ping(t-.036f, 1692, 16)
                    + .44f * noise * Env(t, 72),
                _ => .66f * Ping(t, 438, 7) + .5f * Ping(t-.032f, 878, 8)
                    + .38f * Ping(t-.061f, 1313, 9) + .19f * Ping(t-.079f, 2092, 11)
            };
            var sample = (short)(peak * MathF.Tanh(tone * 1.43f) * Math.Min(1, (duration-t)*160));
            BinaryPrimitives.WriteInt16LittleEndian(data.AsSpan(i * 2), sample);
        }
        return new AudioStreamWav { Format = AudioStreamWav.FormatEnum.Format16Bits, MixRate = rate, Data = data };
    }

    private static float Env(float t, float decay) => t <= 0 ? 0 : Math.Min(1, t * 620) * MathF.Exp(-t * decay);
    private static float Ping(float t, float hz, float decay, float slide = 0) =>
        MathF.Sin(MathF.Tau * t * (hz + slide * t * .5f)) * Env(t, decay);
}
