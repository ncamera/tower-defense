using Defense;
using Godot;
using System;
using System.Collections.Generic;
using Vec = System.Numerics.Vector2;

// The attack previews share the simulation's angular and width constants.
internal partial class SiegeFx : Control
{
    private readonly record struct Trace(Vector2 A, Vector2 B, Gear Tool, bool Bounce, float Life, float End);
    private readonly record struct Burst(Vector2 Center, float End);
    private readonly record struct Spark(Vector2 Start, Vector2 Vel, Color Color, float End, float Life);
    private readonly record struct Pop(Vector2 Start, int Count, float End);
    private readonly List<Trace> lines = new();
    private readonly List<Burst> bursts = new();
    private readonly List<Spark> bits = new();
    private readonly List<Pop> pops = new();
    private readonly Random rng = new(118);
    public int ParticleLimit { get; set; } = 315;
    private FontVariation caption = null!;
    public bool LargeText { get; set; }
    public bool HighContrast { get; set; }
    public bool LowFlash { get; set; }
    private Color Ink => HighContrast ? Colors.Black : new(0x182336ffu);
    private Color Blue => HighContrast ? new(0x00346affu) : new(0x284d73ffu);
    private Color Fire => HighContrast ? new(0x861e0dffu) : new(0xb43d20ffu);
    private static readonly Color Gold = new("edb54e"), Ivory = new("fff4d2");
    private int refundTicks;
    private float refundEnd;
    private float now, blastEnd;
    private Vector2 blast;
    private int lastGroup;
    private bool reduced;
    private Siege game = null!;
    private Camera3D camera = null!;
    private int aim, hover;
    private float angle;
    private bool sweep, target;
    private Gear gear;
    private Vec mouse;

    public void Initialize(Camera3D view)
    {
        camera = view;
        caption = PrintFonts.Body(700);
        MouseFilter = MouseFilterEnum.Ignore;
    }

    public Vector2 Point(Vec p, float y = .12f) => camera.UnprojectPosition(new Vector3(p.X, y, p.Y));
    public void Clear()
    {
        lines.Clear();
        bursts.Clear();
        refundEnd = 0;
        bits.Clear();
        pops.Clear();
        lastGroup = 0;
        blastEnd = 0;
    }

    public void Display(Siege s, int pad, int over, Gear selection, float direction,
        bool scan, Vec cursor, bool targeting, bool lowMotion, float dt)
    {
        game = s;
        aim = pad;
        hover = over;
        gear = selection;
        angle = direction;
        sweep = scan;
        mouse = cursor;
        target = targeting;
        reduced = lowMotion;
        now += dt;
        int limit = reduced || LowFlash ? 0 : Math.Max(0, ParticleLimit);
        if (bits.Count > limit) bits.RemoveRange(limit, bits.Count - limit);
        for (int i = bits.Count - 1; i >= 0; i--)
        {
            if (bits[i].End > now) continue;
            bits[i] = bits[^1];
            bits.RemoveAt(bits.Count - 1);
        }
        for (int i = lines.Count - 1; i >= 0; i--)
            if (lines[i].End <= now) lines.RemoveAt(i);
        while (bursts.Count > 0 && bursts[0].End <= now) bursts.RemoveAt(0);
        while (pops.Count > 0 && pops[0].End <= now) pops.RemoveAt(0);
        QueueRedraw();
    }

    public void Shoot(Volley shot)
    {
        Vec d = shot.To - shot.From;
        Vec start = shot.From + (!shot.Bounce && shot.Pad >= 0 && d.LengthSquared() > 1 ? Vec.Normalize(d) * .9f : Vec.Zero);
        Vector2 a = Point(start, shot.Bounce ? .31f : 1.04f), b = Point(shot.To, .31f);
        float life = shot.Kind == Gear.Lance ? .21f : shot.Bounce ? .17f : .13f;
        if (lines.Count < 60) lines.Add(new(a, b, shot.Kind, shot.Bounce, life, now + life));
        if (reduced || LowFlash || ParticleLimit <= 0) return;
        if (shot.Kind == Gear.Flame)
            for (int i = 0; i < 6; i++) Scatter(a.Lerp(b, rng.NextSingle()), 1, Fire, 52);
        else if (shot.Kind == Gear.Lance)
            for (int i = 0; i < 16; i++) Scatter(a.Lerp(b, rng.NextSingle()), 1, i % 3 == 0 ? Blue : Ivory, 80);
        else Scatter(b, shot.Bounce ? 9 : 3, Gold, 85);
    }

    public void Overprint(List<Vec> centers)
    {
        foreach (var p in centers)
        {
            if (bursts.Count >= 16) break;
            var center = Point(p, .36f);
            bursts.Add(new(center, now + .32f));
            Scatter(center, 11, Fire, 140);
        }
    }

    public void Refund(int ticks)
    {
        refundTicks = ticks;
        refundEnd = ticks > 0 ? now + 1.15f : 0;
    }

    private void Scatter(Vector2 p, int amount, Color color, float speed)
    {
        if (reduced || LowFlash) return;
        for (int i = 0; i < amount && bits.Count < ParticleLimit; i++)
        {
            float life = .18f + rng.NextSingle() * .22f;
            var v = Vector2.FromAngle(rng.NextSingle() * Mathf.Tau) * (speed * (.3f + rng.NextSingle()));
            bits.Add(new(p, v - Vector2.Down * 46, color, now + life, life));
        }
    }

    public void Build(Vec p) => Scatter(Point(p, .45f), 20, Ivory, 110);
    public void Strike(Vec p)
    {
        blast = Point(p);
        blastEnd = now + .64f;
        Scatter(blast, 55, Fire, 310);
    }

    public void Kills(List<Vec> deaths)
    {
        foreach (Vec pos in deaths) Scatter(Point(pos, .28f), 3, Ink, 82);
        var origin = Point(deaths[0], .5f);
        if (pops.Count > 0 && now < pops[^1].End - .53f)
        {
            var prev = pops[^1];
            pops[^1] = prev with { Count = prev.Count + deaths.Count };
        }
        else
        {
            lastGroup++;
            pops.Add(new(origin + Vector2.Right * (lastGroup % 3 - 1) * 16, deaths.Count, now + .68f));
        }
    }

    public override void _Draw()
    {
        if (game == null) return;
        if (game.Phase == Stage.Day)
        {
            for (int i = 0; i < Siege.Pads.Length; i++)
                if (i != aim && game.Buildings[i] is not (Gear.Empty or Gear.Mill))
                    Guide(i, game.Buildings[i], game.Aim[i], game.Sweep[i], i == hover ? .95f : .33f);
            if (aim >= 0) Guide(aim, gear, angle, sweep, 1);
        }
        foreach (var line in lines) DrawShot(line);
        foreach (var burst in bursts)
        {
            float a = (burst.End - now) / .32f;
            float r = reduced || LowFlash ? 26 : 44 - 34 * a * a;
            if (!LowFlash) Rays(burst.Center, r, r + 22 * a, 11, new Color(Fire, a), 3);
            DrawCircle(burst.Center, r * .9f, new Color(Gold, a * (LowFlash ? .14f : .48f)));
            DrawCircle(burst.Center, r, new Color(Ink, a), false, 2, true);
        }
        if (blastEnd > now) Seal((blastEnd - now) / .64f);
        if (refundEnd > now && game.Phase == Stage.Night)
        {
            float a = (refundEnd - now) / 1.15f;
            Label(new(415, 575 + (reduced ? 0 : a * 12)), Words.T("hud.effect.refund", refundTicks / 60f), Ivory, a);
        }
        foreach (var b in bits)
        {
            float t = b.Life - (b.End - now);
            var p = b.Start + b.Vel * t + Vector2.Down * (180 * t * t);
            DrawLine(p, p + b.Vel * .034f, new Color(b.Color, 1 - t / b.Life), 3);
        }
        foreach (var pop in pops)
        {
            float a = (pop.End - now) / .68f;
            float t = 1 - a;
            if (!reduced && !LowFlash && ParticleLimit > 0)
            {
                var comet = pop.Start.Lerp(new Vector2(666,57), t*t) + Vector2.Up * (112 * t * a);
                DrawCircle(comet, 4, Fire);
                DrawCircle(comet, 2.2f, Ivory);
            }
            if (pop.Count < 4 || LowFlash) continue;
            var at = pop.Start + Vector2.Up * (reduced ? 10 : 12 + t * 46);
            Label(at, Words.T("hud.effect.kills", pop.Count), pop.Count > 6 ? Gold : Ivory, a);
        }
        if (target && game.StrikeLeft == 0) PreviewSeal();
    }

    private void PreviewSeal()
    {
        var pos = Point(mouse);
        float radius = Siege.StrikeRadius * 40;
        int heavies = game.HeaviesAt(mouse);
        Color color = heavies > 0 ? Fire : Blue;
        Ring(pos, radius, Ivory, HighContrast ? 7 : 4);
        Ring(pos, radius, color, HighContrast ? 4 : 2);
        DrawCircle(pos, 5, Ivory, true, -1, true);
        DrawCircle(pos, 3, Ink, true, -1, true);
        if (heavies == 0) return;
        foreach (var unit in game.Horde)
        {
            if (!unit.Heavy || Vec.DistanceSquared(unit.Position, mouse) > Siege.StrikeRadius * Siege.StrikeRadius) continue;
            var dot = Point(unit.Position, .91f);
            DrawCircle(dot, 5, Ink, true, -1, true);
            DrawCircle(dot, 3, Gold, true, -1, true);
        }
        string text = Words.T(heavies == 1 ? "hud.effect.heavy_one" : "hud.effect.heavy_other",
            heavies, game.BonusTicks(heavies) / 60f);
        int size = LargeText ? 20 : 17;
        float width = caption.GetStringSize(text, fontSize: size).X + 24;
        float x = Mathf.Clamp(pos.X - width / 2, 5, 1275 - width);
        float y = pos.Y < 236 ? pos.Y + 98 : pos.Y - 128;
        DrawRect(new(x + 2, y + 3, width, 30), new Color(Ink, .42f));
        DrawRect(new(x, y, width, 30), Ink);
        DrawString(caption, new(x + 12, y + 21), text, fontSize: size, modulate: Ivory);
    }

    private void Label(Vector2 at, string text, Color color, float a)
    {
        a = Math.Min(1, a * 3);
        int size = LargeText ? 21 : 18;
        DrawStringOutline(caption, at, text, HorizontalAlignment.Left, -1, size, 5, new Color(Ink, a));
        DrawString(caption, at, text, HorizontalAlignment.Left, -1, size, new Color(color, a));
    }

    private void Rays(Vector2 p, float inner, float outer, int count, Color tint, float width)
    {
        for (int i = 0; i < count; i++)
        {
            var dir = Vector2.FromAngle(i * Mathf.Tau / count);
            DrawLine(p + dir * inner, p + dir * (i % 2 == 0 ? outer : (inner + outer) / 2), tint, width, true);
        }
    }

    private void Seal(float t)
    {
        float a = Math.Min(1, t * 1.8f);
        float r = Siege.StrikeRadius * 40;
        float impact = reduced || LowFlash ? 0 : Mathf.Max(0, 1 - (1 - t) * 4);
        if (LowFlash) a *= .48f;
        Color red = new(Fire, a), cream = new(Ivory, a);
        DrawSetTransform(blast, -.18f, new Vector2(1, .83205f));
        DrawCircle(default, r, new Color(Fire, .18f * a));
        DrawCircle(default, r, cream, false, 11, true);
        DrawCircle(default, r, red, false, 7, true);
        DrawCircle(default, r - 9, red, false, 2, true);
        Rays(default, 47, r - 13, 36, red, 4);
        if (impact > 0) Rays(default, r + 13, r + 13 + impact * 54, 22, cream, 4);
        DrawCircle(default, 40, red);
        DrawCircle(default, 43, red, false, 2, true);
        DrawColoredPolygon([new(-37,0),new(-14,-17),new(12,-18),new(37,0),new(12,18),new(-14,17)], cream);
        DrawCircle(default, 15, new Color(Ink, a));
        DrawCircle(new(5,-6), 5, cream);
        DrawSetTransform(Vector2.Zero);
    }

    private void DrawShot(Trace line)
    {
        float a = (line.End - now) / line.Life;
        Vector2 start = line.A, end = line.B;
        Vector2 dir = (end - start).Normalized(), side = dir.Orthogonal();
        Color edge = new(Ink, a), paper = new(Ivory, a);
        if (LowFlash)
        {
            DrawLine(start, end, new Color(line.Tool == Gear.Flame ? Fire : Ink, a * .72f),
                line.Tool == Gear.Flame ? 7 : 2, true);
            return;
        }
        if (line.Tool == Gear.Lance)
        {
            float gap = reduced ? 2 : 2 + 5 * a;
            DrawLine(start, end, new Color(Blue, a * .65f), 10 * a, true);
            DrawLine(start, end, paper, 4 * a, true);
            DrawLine(start, end + side * gap, edge, 2, true);
            DrawLine(start, end - side * gap, edge, 2, true);
            Rays(start, 6, 10 + a * 12, 8, paper, 3);
        }
        else if (line.Tool == Gear.Flame)
        {
            for (int i = 0; i < 12; i++)
            {
                float f = (i + (reduced ? 0 : 1 - a)) / 12;
                Vector2 p = start.Lerp(end, f) + side * (Mathf.Sin(f * 18) * 9 * f);
                float size = 6 + 15 * f;
                DrawCircle(p, size, new Color(Fire, a * .7f));
                DrawCircle(p, size * .55f, new Color(Gold, a));
                DrawCircle(p, size * .26f, paper);
            }
        }
        else
        {
            DrawLine(start, end, edge, line.Bounce ? 6 : 4, true);
            DrawLine(start, end, new Color(line.Bounce ? Fire : Gold, a), 2.3f, true);
            if (line.Bounce) Rays(end, 6, 16, 6, edge, 2);
            DrawSetTransform(end, dir.Angle());
            DrawRect(new(-5,-5,10,10), edge);
            DrawRect(new(-3,-3,6,6), paper);
            DrawSetTransform(Vector2.Zero);
        }
    }

    private void Ring(Vector2 p, float radius, Color color, float thickness = 2)
    {
        DrawSetTransform(p, 0, new Vector2(1, .83205f));
        DrawArc(Vector2.Zero, radius, 0, Mathf.Tau, 72, color, thickness, true);
        DrawSetTransform(Vector2.Zero);
    }

    private void Guide(int pad, Gear kind, float dir, bool scan, float alpha)
    {
        Vec p = Siege.Pads[pad];
        float reach = Siege.Range(kind), half = Siege.Radius(kind);
        var tint = new Color(kind == Gear.Flame ? Fire : Blue, alpha);
        Vec f = new(MathF.Cos(dir), MathF.Sin(dir)), n = new(-f.Y, f.X);
        var start = Point(p + f * .8f);
        var end = Point(p + f * reach);
        var left = Point(p + n * half) - Point(p);
        DrawColoredPolygon([start + left, end + left, end - left, start - left], new Color(tint, alpha * .15f));
        DrawLine(start, end, tint, 2, true);
        DrawCircle(end, 4, tint);
        if (!scan) return;
        Vector2 prev = start;
        for (int i = -9; i <= 9; i++)
        {
            float theta = dir + Siege.SweepAngle * i / 9;
            var next = Point(p + new Vec(MathF.Cos(theta), MathF.Sin(theta)) * reach);
            DrawLine(prev, next, tint, 1.5f, true);
            prev = next;
        }
        DrawLine(prev, start, tint, 1.5f, true);
    }
}
