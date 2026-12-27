using Defense;
using Godot;
using System;
using System.Collections.Generic;
using Vec = System.Numerics.Vector2;

internal readonly record struct CombatClock(int SpeedPercent)
{
    // Combat advances by SpeedPercent hundredths of a tick per physics step.
    internal float Seconds(int ticks) => ticks * 100f / (60 * SpeedPercent);
    internal float Countdown(int ticks) => MathF.Ceiling(Seconds(ticks) * 10) / 10;
}

// The attack previews share the simulation's angular and width constants.
internal partial class SiegeFx : Control
{
    internal CombatClock Clock { get; set; } = new(100);
    private readonly record struct Trace(Vec A, Vec B, Gear Tool, bool Bounce, bool Arrow, float Life, float End);
    private readonly record struct Burst(Vec Center, float End);
    private readonly record struct Pop(Vec Start, float Offset, int Count, float End);
    private readonly List<Trace> lines = new(60);
    private readonly List<Burst> bursts = new(FlowerLimit);
    private readonly List<Pop> pops = new(8);
    private readonly Random rng = new(118);
    public int ParticleLimit { get; set; } = 315;
    public bool ShowCounts { get; set; } = true;
    public bool Trails { get; set; } = true;
    public float ImpactScale { get; set; } = 1;
    private FontVariation caption = null!;
    public bool LargeText { get; set; }
    public bool HighContrast { get; set; }
    public bool LowFlash { get; set; }
    private Color Ink => HighContrast ? Colors.Black : new(0x0b2226ffu);
    private Color Blue => HighContrast ? new(0x00346affu) : new(0x165357ffu);
    private Color Fire => HighContrast ? new(0x861e0dffu) : new(0xb43d20ffu);
    private static readonly Color Gold = new("edb54e"), Ivory = new("fff4d2");
    private int refundTicks;
    private float refundEnd;
    private float now, blastEnd, emberEnd;
    private Vec ember;
    private Vec blast;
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
        marks.Clear();
        refundEnd = 0;
        bits.Clear();
        pops.Clear();
        lastGroup = 0;
        blastEnd = emberEnd = 0;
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
        while (marks.Count > 0 && marks[0].End <= now) marks.RemoveAt(0);
        while (pops.Count > 0 && pops[0].End <= now) pops.RemoveAt(0);
        QueueRedraw();
    }

    public void Shoot(Volley shot)
    {
        Vec d = shot.To - shot.From;
        if (d.LengthSquared() < .0001f) return;
        bool arrow = shot.Pad < 0;
        Vec dir = Vec.Normalize(d);
        float muzzle = shot.Kind switch { Gear.Lance => 1.76f, Gear.Flame => 1.36f, _ => 1.49f };
        Vec start = shot.From;
        if (!shot.Bounce && !arrow) start += dir * Math.Min(muzzle, d.Length() * .74f);
        Vec end = shot.To;
        if (shot.Kind is Gear.Lance or Gear.Flame)
        {
            // A long cut may leave the lane and re-enter it. Trim only the
            // trailing stretch of empty scenery beyond its last possible hit.
            float margin = Siege.Radius(shot.Kind) * 1.25f;
            while (Vec.Dot(end - start, dir) > .5f &&
                (end.X is < -13.6f or > 12.6f || Math.Abs(end.Y - Siege.Center(end.X)) > Siege.Width(end.X) + margin))
                end -= dir * .2f;
        }
        float life = shot.Kind == Gear.Lance ? .19f : shot.Bounce ? .15f : .11f;
        if (lines.Count < 60) lines.Add(new(start, end, shot.Kind, shot.Bounce, arrow, life, now + life));
    }

    public void Overprint(List<Vec> centers)
    {
        foreach (var p in centers)
        {
            if (bursts.Count >= FlowerLimit) break;
            bool nearby = false;
            foreach (var prior in bursts)
                if (Vec.DistanceSquared(prior.Center, p) < 2.56f) { nearby = true; break; }
            if (nearby) continue;
            bursts.Add(new(p, now + .32f));
            Scatter(p, 6, Fire, 124, Fleck.Wax, major:true);
        }
    }

    public void Refund(int ticks)
    {
        refundTicks = ticks;
        refundEnd = ticks > 0 ? now + 1.15f : 0;
    }

    public void Build(Vec p) => Scatter(p, 20, Ivory, 110, Fleck.Paper);
    public void Strike(Vec p)
    {
        blast = p;
        blastEnd = now + SealDuration;
        Scatter(p, 16, Fire, 275, Fleck.Wax, major:true);
        Scatter(p, 8, Gold, 316, Fleck.Paper, major:true);
    }

    public void Kills(List<Vec> deaths, Vec? indirect)
    {
        if (deaths.Count == 0) return;
        if (indirect is Vec position && emberEnd <= now)
        {
            ember = position;
            emberEnd = now + .26f;
        }
        // Sample the wave evenly. Hundreds of victims must not consume the
        // entire fleck budget or create a dark cloud under the stamp.
        int samples = Math.Min(deaths.Count, 6);
        for (int i = 0; i < samples; i++)
            Scatter(deaths[i * deaths.Count / samples], 2, Ink, 82, Fleck.Ink);
        if (pops.Count > 0 && now < pops[^1].End - .53f)
        {
            var prev = pops[^1];
            pops[^1] = prev with { Count = prev.Count + deaths.Count };
        }
        else
        {
            lastGroup++;
            pops.Add(new(deaths[0], (lastGroup % 3 - 1) * 16, deaths.Count, now + .68f));
        }
    }

    public override void _Draw()
    {
        if (game == null) return;
        ProjectBoard();
        if (game.Phase == Stage.Day)
        {
            if (aim >= 0) Guide(aim, gear, angle, sweep, 1);
            else if (CanPreview(game, hover, gear))
            {
                if (gear != Gear.Mill) Guide(hover, gear, OpeningAngle(hover), sweep, .86f);
            }
            else if (hover >= 0 && game.Buildings[hover] is not (Gear.Empty or Gear.Mill))
                Guide(hover, game.Buildings[hover], game.Aim[hover], game.Sweep[hover], .95f);
            else
                for (int i = 0; i < Siege.Pads.Length; i++)
                    if (game.Buildings[i] is not (Gear.Empty or Gear.Mill))
                        Guide(i, game.Buildings[i], game.Aim[i], game.Sweep[i], .26f);
        }
        foreach (var line in lines) DrawShot(line);
        foreach (var burst in bursts) Blossom(burst);
        if (blastEnd > now) Seal((blastEnd - now) / SealDuration);
        foreach (var mark in marks) DrawContact(mark);
        if (emberEnd > now)
        {
            // An extinguished wick leaves a split black lozenge even with all
            // sparks disabled. It cannot be confused with a fresh direct hit.
            float a = Mathf.Min(1, (emberEnd - now) / .26f);
            var p = ProjectAnchor(ember, .22f);
            float gap = reduced || LowFlash ? 3 : 2 + (1 - a) * 5;
            DrawSetTransform(p, -.3f, Vector2.One * ImpactScale);
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * gap;
                DrawColoredPolygon([new(x, -9), new(x + side * 7, 0), new(x, 9)], new Color(Ink, a));
                DrawLine(new(x, -7), new(x, 6), new Color(LowFlash ? Blue : Fire, a), 2, true);
            }
            DrawSetTransform(Vector2.Zero);
        }
        if (refundEnd > now && game.Phase == Stage.Night)
        {
            float a = (refundEnd - now) / 1.15f;
            Label(new(415, 575 + (reduced ? 0 : a * 12)), Words.T("hud.effect.refund", Clock.Seconds(refundTicks)), Ivory, a);
        }
        foreach (var b in bits) DrawFleck(b);
        foreach (var pop in pops)
        {
            float a = (pop.End - now) / .68f;
            float t = 1 - a;
            var origin = ProjectAnchor(pop.Start, .5f) + Vector2.Right * pop.Offset;
            if (!ShowCounts || pop.Count < 4) continue;
            var at = origin + Vector2.Up * (reduced || LowFlash ? 10 : 12 + t * 46);
            Label(at, Words.T("hud.effect.kills", pop.Count), pop.Count > 6 ? Gold : Ivory, a);
        }
        if (target && game.StrikeLeft == 0) PreviewSeal();
    }

    // A wax blossom unfolds at an ignition, not at the endpoint of a volley.
    private void Blossom(Burst burst)
    {
        float a = Mathf.Clamp((burst.End - now) / .32f, 0, 1);
        float fold = reduced || LowFlash ? .55f : 1 - a * a;
        float reach = 13 + 22 * fold;
        var red = new Color(Fire, a * (LowFlash ? .65f : .93f));
        var edge = new Color(Ink, a);
        Vector2 center = ProjectAnchor(burst.Center, .36f);
        DrawSetTransform(center, -.25f + fold * .33f, new(1, .83f));
        for (int i = 0; i < 6; i++)
        {
            Vector2 stem = Vector2.FromAngle(i * Mathf.Pi / 3);
            Vector2 petal = stem.Orthogonal() * (4 + 3 * fold) * ImpactScale;
            Vector2 basePoint = stem * (reach - 10), tip = stem * (reach + 5);
            DrawColoredPolygon([basePoint, tip - petal, tip, tip + petal], red);
            DrawLine(basePoint, tip - petal, edge, 2, true);
        }
        DrawArc(default, reach - 7, 0, Mathf.Tau, 32, edge, 2, true);
        DrawSetTransform(Vector2.Zero);
    }

    private void PreviewSeal()
    {
        var pos = Point(mouse,0);
        float radius = Siege.StrikeRadius * 40;
        int targets = 0, heavies = 0;
        foreach (var unit in game.Horde)
        {
            if (Vec.DistanceSquared(unit.Position, mouse) > Siege.StrikeRadius * Siege.StrikeRadius) continue;
            targets++;
            if (!unit.Heavy) continue;
            heavies++;
            var dot = Point(unit.Position, .91f);
            DrawCircle(dot, 5, Ink, true, -1, true);
            DrawCircle(dot, 3, Gold, true, -1, true);
        }
        Color color = heavies > 0 ? Fire : Blue;
        Ring(pos, radius, Ivory, HighContrast ? 7 : 4);
        Ring(pos, radius, color, HighContrast ? 4 : 2);
        DrawCircle(pos, 5, Ivory, true, -1, true);
        DrawCircle(pos, 3, Ink, true, -1, true);
        string text = heavies > 0
            ? Words.T(heavies == 1 ? "hud.effect.heavy_one" : "hud.effect.heavy_other",
                heavies, Clock.Seconds(game.BonusTicks(heavies)))
            : targets == 0 ? Words.T("hud.target.none")
            : Words.T(targets == 1 ? "hud.target.one" : "hud.target.other", targets);
        int size = LargeText ? 20 : 17;
        float width = caption.GetStringSize(text, fontSize: size).X + 24;
        float x = Mathf.Clamp(pos.X - width / 2, 5, 1275 - width);
        float y = pos.Y < 246 ? pos.Y + 98 : pos.Y - 128;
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

    private const float SealDuration = .84f;
    private static readonly Vector2[] EyeCut = [new(-34,0),new(-12,-15),new(10,-16),new(34,0),
        new(10,15),new(-12,16),new(-34,0)];

    private void Seal(float t)
    {
        float r = Siege.StrikeRadius * 40;
        float age = (1 - t) * SealDuration;
        // Hold the contact pose for two frames at 60 Hz, rebound and leave a
        // hollow red impression. The actual strike radius never changes.
        float impulse = reduced || LowFlash ? 0 : Mathf.Clamp(1 - (age - .033f) / .15f, 0, 1);
        float rebound = Mathf.Sin((1 - impulse) * Mathf.Tau) * impulse;
        float a = Math.Min(1, t * 2) * (LowFlash ? .58f : .65f + .35f * impulse);
        Color red = new(Fire, a);
        DrawSetTransform(ProjectAnchor(blast, 0), 0, new Vector2(1, .83205f));
        if (!LowFlash) DrawCircle(default, r, new Color(Ivory, a * .83f), false, 6 + impulse * 4, true);
        DrawCircle(default, r, red, false, 3 + impulse * 4, true);
        DrawCircle(default, r - 8, red, false, 2, true);
        Rays(default, r - 22, r - 11, 28, red, 3);
        if (impulse > 0)
        {
            float edge = r + 6 + 25 * (1 - impulse);
            // Pairs of tapering cuts echo the raised wings on the breach.
            for (int side = -1; side <= 1; side += 2)
            for (int i = -2; i <= 2; i++)
            {
                var axis = Vector2.FromAngle(i * .27f) * side;
                float length = impulse * (40 - 8 * Math.Abs(i)) * ImpactScale;
                var root = axis * edge;
                DrawColoredPolygon([root, root + axis * length - Vector2.Down * length * .42f,
                    root + axis.Orthogonal() * 8], new Color(Ink, impulse));
            }
        }
        float scale = 1 + (.15f * impulse - .17f * rebound) * ImpactScale;
        float open = reduced || LowFlash ? 1 : Mathf.SmoothStep(0, .12f, age);
        DrawSetTransform(ProjectAnchor(blast, 0), -.15f, new Vector2(scale, .83205f * (.2f + .8f * open)));
        DrawPolyline(EyeCut, red, 4, true);
        DrawCircle(default, 9, red, false, 4, true);
        DrawSetTransform(Vector2.Zero);
    }

    private void DrawShot(Trace line)
    {
        float a = (line.End - now) / line.Life;
        Vector2 start = ProjectAnchor(line.A, line.Bounce ? .31f : 1.04f), end = ProjectAnchor(line.B, .31f);
        if (start.DistanceSquaredTo(end) < 1) return;
        Vector2 dir = (end - start).Normalized(), side = dir.Orthogonal();
        bool ornate = Trails && !LowFlash;
        Color edge = new(Ink, a * (LowFlash ? .65f : .94f));
        if (line.Tool == Gear.Lance)
        {
            // Two honed edges meet along the cut. The edges recede towards
            // the hinge without delaying the actual contact at either end.
            float fold = reduced || !ornate ? 0 : 1 - a;
            Vector2 middle = start.Lerp(end, .5f - fold * .27f);
            var bevel = side * (reduced || !ornate ? 3 : 2 + 4 * (1 - fold) * a);
            DrawColoredPolygon([start, middle + bevel, end, middle - bevel], edge);
            if (ornate)
            {
                var glint = new Color(Ivory, a * .95f);
                DrawColoredPolygon([start, middle + bevel * .64f, end, middle - bevel * .55f], glint);
                DrawLine(start, middle + bevel * .64f, new Color(Blue, a), 1.5f, true);
            }
        }
        else if (line.Tool == Gear.Flame)
        {
            // A thin thread feeds separated molten beads. The pierced target
            // receives the larger droplet, never the empty end of the shot.
            DrawLine(start, end, new Color(Fire, .61f * a), 3, true);
            int beads = ornate ? 8 : 4;
            for (int i = 0; i < beads; i++)
            {
                float f = (i + (reduced || !ornate ? .5f : 1 - a)) / beads;
                Vector2 p = start.Lerp(end, f) + side * (Mathf.Sin(f * 18) * 6 * f);
                float size = 3 + 4 * (1 - f);
                DrawCircle(p, size, new Color(Fire, a * .85f));
                if (ornate) DrawCircle(p - side, size * .5f, new Color(Gold, a));
            }
        }
        else
        {
            if (line.Arrow)
            {
                DrawLine(start, end, edge, 2, true);
                if (ornate)
                {
                    var vane = start.Lerp(end, reduced ? .65f : .51f + .48f * (1 - a));
                    DrawColoredPolygon([vane + dir * 6, vane - dir * 6 + side * 3,
                        vane - dir * 3, vane - dir * 6 - side * 3], new Color(Ivory, a));
                }
                return;
            }
            DrawLine(start, end, edge, line.Bounce ? 4 : 3, true);
            if (ornate)
            {
                DrawLine(start, end, new Color(line.Bounce ? Fire : Gold, a), 1.8f, true);
                if (line.Bounce)
                {
                    var chip = start.Lerp(end, reduced ? .5f : 1 - a);
                    DrawColoredPolygon([chip + dir * 5, chip + side * 4, chip - dir * 5, chip - side * 4],
                        new Color(Gold, a));
                }
            }
        }
    }

    private void Ring(Vector2 p, float radius, Color color, float thickness = 2)
    {
        DrawSetTransform(p, 0, new Vector2(1, .83205f));
        DrawArc(Vector2.Zero, radius, 0, Mathf.Tau, 72, color, thickness, true);
        DrawSetTransform(Vector2.Zero);
    }

    internal static bool CanPreview(Siege siege, int pad, Gear kind) =>
        pad >= 0 && siege.Phase == Stage.Day && kind != Gear.Empty && siege.Buildings[pad] == Gear.Empty &&
        siege.Gold >= Siege.Cost(kind) && (kind != Gear.Mill || siege.Night < 3);

    internal static float OpeningAngle(int pad) => MathF.Atan2(-Siege.Pads[pad].Y, -Siege.Pads[pad].X);

    // Highlight just the part of the central ray that crosses the playable lane.
    // Sweeping and wide attacks can still graze targets on either side.
    private void RoadContact(Vec p, Vec f, float reach, Vector2 side, Color tint)
    {
        Vector2? entry = null;
        for (int step = 0; step <= 80; step++)
        {
            Vec at = p + f * (step * reach / 80);
            bool inside = at.X is >= -13 and <= 12 && Math.Abs(at.Y - Siege.Center(at.X)) <= Siege.Width(at.X);
            if (inside) entry ??= Point(at);
            if (entry is not Vector2 a || inside && step < 80) continue;
            var b = Point(at);
            if (a.DistanceSquaredTo(b) > 1)
            {
                DrawColoredPolygon([a + side,b + side,b - side,a - side], new Color(tint, .28f));
                DrawLine(a - side, a + side, tint, 3, true);
                DrawLine(b - side, b + side, tint, 3, true);
            }
            entry = null;
        }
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
        if (alpha > .8f)
        {
            RoadContact(p, f, reach, left, tint);
            DrawLine(start,end,Ivory,5,true);
            var axis = (end-start).Normalized();
            Vector2 side = axis.Orthogonal()*5;
            for (int i = 1; i <= 3; i++)
            {
                float offset = reduced || LowFlash ? 0 : .033f * Mathf.Sin(now * 5);
                Vector2 tip = start.Lerp(end,.23f*i + offset);
                DrawPolyline([tip-axis*8-side,tip,tip-axis*8+side],tint,3,true);
            }
            DrawCircle(end,8,Ivory,true,-1,true);
        }
        DrawLine(start, end, tint, alpha == 1 ? 2.5f : 1.5f, true);
        DrawCircle(end, 4, tint,true,-1,true);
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
