using Godot;
using System;
using System.Buffers.Binary;

internal enum Cue
{
    Hover, Select, Cancel, Build, Sell, Denied, Bolt, Lance, Fire, Bow,
    Kill, Cash, Blast, Skip, Rupture, Breach, Night, Dawn, Victory, Defeat, Upgrade, Ready, Page, Imprint
}

// Short original one-shots built once at startup. No sample files or per-kill players.
internal sealed class SiegeAudio
{
    private readonly AudioStreamWav[] sounds = new AudioStreamWav[Enum.GetValues<Cue>().Length];
    private readonly AudioStreamPlayer[] voices = new AudioStreamPlayer[14];
    private readonly ulong[] next = new ulong[Enum.GetValues<Cue>().Length];
    private int fx, ui, warning;
    private ulong duckUntil;
    private bool muted;
    public int Master = 85, Combat = 85, Interface = 90, Alerts = 90;
    public bool Duck = true;

    public SiegeAudio(Node parent)
    {
        foreach (Cue cue in Enum.GetValues<Cue>()) sounds[(int)cue] = Make(cue);
        for (int i = 0; i < voices.Length; i++)
        {
            voices[i] = new AudioStreamPlayer();
            parent.AddChild(voices[i]);
        }
    }

    public void Mute(bool value)
    {
        muted = value;
        if (muted) foreach (var voice in voices) voice.Stop();
    }

    public void Play(Cue cue, float pitch = 1)
    {
        int id = (int)cue;
        ulong now = Time.GetTicksMsec();
        if (muted || now < next[id]) return;
        // The last two voices are reserved for warnings and readiness.
        bool alert = cue is Cue.Breach or Cue.Ready or Cue.Night or Cue.Dawn or Cue.Defeat or Cue.Victory;
        bool battle = !alert && (cue is >= Cue.Bolt and <= Cue.Rupture or Cue.Imprint);
        float volume = Master * (alert ? Alerts : battle ? Combat : Interface) / 10000f;
        if (volume <= 0) return;
        if (alert && Duck)
        {
            if (now >= duckUntil)
                for (int i = 0; i < 9; i++)
                    if (voices[i].Playing) voices[i].VolumeDb -= 7;
            duckUntil = now + 310;
        }
        next[id] = now + (ulong)(cue switch {
            Cue.Hover or Cue.Kill => 75, Cue.Bolt => 68, Cue.Fire => 165,
            Cue.Lance or Cue.Bow or Cue.Cash => 110, Cue.Breach => 260,
            Cue.Skip => 90, Cue.Rupture => 155, _ => 38
        });
        var voice = voices[alert ? 12 + warning++ % 2 : battle ? fx++ % 9 : 9 + ui++ % 3];
        voice.Stream = sounds[id];
        voice.VolumeDb = cue switch {
            Cue.Hover => -15, Cue.Fire or Cue.Bow => -14, Cue.Bolt => -16,
            Cue.Kill or Cue.Skip => -16, Cue.Lance or Cue.Rupture => -10,
            Cue.Blast or Cue.Night => -4, _ => -7
        };
        voice.VolumeDb += Mathf.LinearToDb(volume);
        if (battle && Duck && now < duckUntil) voice.VolumeDb -= 7;
        voice.PitchScale = pitch;
        voice.Play();
    }

    private static AudioStreamWav Make(Cue cue)
    {
        const int rate = 24000;
        float duration = cue switch {
            Cue.Hover => .04f, Cue.Bolt or Cue.Select or Cue.Cancel => .085f,
            Cue.Blast or Cue.Night or Cue.Victory or Cue.Defeat => .82f,
            Cue.Breach or Cue.Dawn or Cue.Upgrade => .50f, _ => .26f
        };
        byte[] data = new byte[(int)(duration * rate) * 2];
        var random = new Random(197 + (int)cue);
        float low = 0, body = 0;
        for (int i = 0; i < data.Length / 2; i++)
        {
            float t = i / (float)rate;
            float noise = random.NextSingle() * 2 - 1;
            low += .17f * (noise - low);
            body += .07f * (low - body);
            float tone = cue switch {
                Cue.Hover => Ping(t, 810, 125),
                Cue.Select => Ping(t, 550, 54) + .45f * Ping(t - .012f, 1130, 50),
                Cue.Cancel => Ping(t, 410, 52, -1150),
                Cue.Denied => .7f * Ping(t, 172, 14, -240) + .5f * Ping(t, 194, 17, -240),
                Cue.Build => Ping(t, 138, 23, -310) + .52f * Ping(t-.04f, 415, 27)
                    + .42f * noise * Env(t, 64) + .3f * Ping(t-.065f, 1034, 30),
                Cue.Bow => .65f * Ping(t, 310, 33, -540) + .44f * noise * Env(t, 35),
                Cue.Page => (low * 1.7f + noise * .25f) * (Env(t, 20) + .8f * Env(t - .064f, 23))
                    + .54f * Ping(t - .13f, 149, 34, -550),
                Cue.Bolt => .7f * noise * Env(t, 152) + Ping(t, 234, 63, -1220)
                    + .58f * Ping(t - .034f, 748, 93) + .68f * low * Env(t - .034f, 69)
                    + .65f * Ping(t-.012f, 154, 48, -810),
                Cue.Skip => Ping(t, 1740, 22, -3200) + .45f * Ping(t, 2590, 45),
                Cue.Lance => (low - body) * Env(t, 13) * 2.1f + .65f * Ping(t, 1068, 26, -2650)
                    + .75f * noise * Env(t - .05f, 61) + Ping(t - .05f, 146, 26, -410)
                    + .36f * Ping(t - .05f, 2240, 21) + .49f * noise * Env(t-.093f, 105)
                    + .34f * Ping(t-.095f, 858, 40, -2300),
                Cue.Fire => (1.5f * low + .25f * noise) * Env(t, 12) + body * Env(t - .04f, 23)
                    + .44f * Ping(t - .083f, 285, 47, -1810) + .6f * Ping(t-.036f, 122, 21, -270)
                    + .5f * (noise-low) * (Env(t-.111f,102) + Env(t-.159f,96)),
                Cue.Rupture => Ping(t, 188, 18, -1020) + 1.8f * low * Env(t, 15)
                    + .64f * noise * (Env(t, 120) + Env(t - .049f, 127) + Env(t - .087f, 91)),
                Cue.Kill => .76f * Ping(t, 450, 34, -1350) + .35f * Ping(t, 1190, 47),
                Cue.Blast => (2.5f * body + .31f * noise) * Env(t, 6) + Ping(t, 84, 7, -87)
                    + .82f * noise * Env(t, 51) + .71f * Ping(t - .07f, 132, 14, -198)
                    + .28f * Ping(t - .083f, 506, 15) + .8f * low * Env(t - .15f, 11)
                    + .87f * Ping(t-.019f, 126, 14, -408) + .46f * Ping(t-.14f, 193, 19, -280),
                Cue.Breach => .72f * Ping(t, 103, 9, -90) + .38f * Ping(t, 197, 10, -130) + low * Env(t, 15),
                Cue.Night => .74f * Ping(t, 104, 4, -24) + .41f * Ping(t, 208, 5, -48) + low * Env(t, 7),
                Cue.Defeat => Ping(t, 159, 5, -90) + .52f * Ping(t-.09f, 118, 5, -65),
                Cue.Ready => .58f * Ping(t, 823, 20) + .3f * Ping(t, 1687, 25),
                Cue.Imprint => .8f * Ping(t, 105, 17, -182) + 1.4f * low * Env(t, 18)
                    + .56f * Ping(t - .04f, 965, 23) + .47f * Ping(t - .076f, 1518, 25),
                Cue.Cash or Cue.Sell => .72f * Ping(t, 1220, 24) + .38f * Ping(t-.034f, 1840, 26),
                Cue.Dawn => .6f * Ping(t, 611, 10) + .22f * Ping(t-.08f, 1222, 11),
                Cue.Upgrade => .68f * Ping(t, 299, 15, 240) + .33f * Ping(t-.036f, 1692, 16)
                    + .44f * noise * Env(t, 72),
                _ => .66f * Ping(t, 438, 7) + .5f * Ping(t-.032f, 878, 8)
                    + .38f * Ping(t-.061f, 1313, 9) + .19f * Ping(t-.079f, 2092, 11)
            };
            var sample = (short)(14700 * MathF.Tanh(tone) * Math.Min(1, (duration-t)*260));
            BinaryPrimitives.WriteInt16LittleEndian(data.AsSpan(i * 2), sample);
        }
        return new AudioStreamWav { Format = AudioStreamWav.FormatEnum.Format16Bits, MixRate = rate, Data = data };
    }

    private static float Env(float t, float decay) => t <= 0 ? 0 : Math.Min(1, t * 620) * MathF.Exp(-t * decay);
    private static float Ping(float t, float hz, float decay, float slide = 0) =>
        MathF.Sin(MathF.Tau * t * (hz + slide * t * .5f)) * Env(t, decay);
}
