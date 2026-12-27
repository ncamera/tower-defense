using Defense;
using Godot;
using System;
using System.Collections.Generic;
using Vec = System.Numerics.Vector2;

internal partial class SiegeFx
{
    // A cut can cross an entire flock. Print the strongest impressions first,
    // leaving enough empty road to read the next approach.
    private const int MarkLimit = 18, SplinterLimit = 5, FlowerLimit = 4;
    private const float MarkLife = .25f;
    private enum Fleck { Ink, Paper, Wax, Type }
    private readonly record struct Mark(Siege.Contact Hit, float End, bool Split);
    private readonly record struct Spark(Vec Start, Vector2 Drift, float Lift, Color Color,
        Fleck Kind, float End, float Life);
    private readonly List<Mark> marks = new(MarkLimit);
    private readonly List<Spark> bits = new(315);

    // The board is orthographic. Four projections update every world-space
    // anchor for the current camera impulse without one native call per fleck.
    private Vector2 origin, across, along, up;
    private void ProjectBoard()
    {
        origin = Point(Vec.Zero, 0);
        across = Point(Vec.UnitX, 0) - origin;
        along = Point(Vec.UnitY, 0) - origin;
        up = Point(Vec.Zero, 1) - origin;
    }

    private Vector2 ProjectAnchor(Vec point, float height) => origin + across * point.X + along * point.Y + up * height;

    private static int Weight(Siege.Contact hit) => (hit.Heavy ? 2 : 0) + (hit.Lethal ? 1 : 0);

    public void Contacts(List<Siege.Contact> batch)
    {
        if (batch.Count == 0) return;
        Span<int> drawn = stackalloc int[5];
        drawn.Clear();
        int splits = 0;
        foreach (var mark in marks)
            if (mark.Split) splits++;
        for (int pass = 3; pass >= 0; pass--)
        foreach (var hit in batch)
        {
            if (Weight(hit) != pass || drawn[(int)hit.Tool] >= 4) continue;
            bool crowded = false;
            bool split = hit.Lethal && splits < SplinterLimit;
            for (int i = marks.Count - 1; i >= 0; i--)
            {
                var prior = marks[i];
                float distance = Vec.DistanceSquared(prior.Hit.Position, hit.Position);
                if (prior.Split && distance < 1.5f) split = false;
                if (distance >= .78f || prior.End < now + MarkLife - .10f) continue;
                if (prior.Hit.Tool == hit.Tool && Weight(prior.Hit) >= pass)
                {
                    crowded = true;
                    break;
                }
            }
            if (crowded) continue;
            drawn[(int)hit.Tool]++;
            if (marks.Count == MarkLimit) marks.RemoveAt(0);
            marks.Add(new(hit, now + MarkLife, split));
            if (split) splits++;
            int count = hit.Heavy ? 4 : hit.Lethal ? 3 : 1;
            switch (hit.Tool)
            {
                case Siege.Source.Type: Scatter(hit.Position, count, Gold, 125, Fleck.Type); break;
                case Siege.Source.Shears: Scatter(hit.Position, count, Ivory, 152, Fleck.Paper); break;
                case Siege.Source.Wax: Scatter(hit.Position, count, Fire, 96, Fleck.Wax); break;
                case Siege.Source.Rider: Scatter(hit.Position, 1, Blue, 90, Fleck.Paper); break;
                // Seal debris is emitted once at its center, regardless of victim count.
            }
        }
    }

    // Two torn halves of a disappearing mask. The slit opens along the incoming
    // stroke, then the paper loses height and folds back onto the road.
    private void TornMask(Vector2 p, Vector2 dir, bool heavy, float age)
    {
        float spread = age * (2 - age);
        float width = (heavy ? 10 : 7) * ImpactScale;
        float height = width * (1 - age * age);
        if (height < .55f) return;
        float opacity = Mathf.Min(1, (1 - age) * 1.6f);
        float lift = (heavy ? 8 : 14) * 4 * age * (1 - age);
        var middle = p + dir * (spread * 8) + Vector2.Down * (12 * age * age - lift);
        for (int side = -1; side <= 1; side += 2)
        {
            Vector2 center = middle + dir.Orthogonal() * (side * width * spread);
            var tip = Vector2.FromAngle(side * (.48f + spread)) * height;
            var arm = tip.Orthogonal() * side;
            DrawColoredPolygon([center - tip, center + arm * .82f, center + tip,
                center - arm * .4f], new Color(Ink, opacity));
            DrawLine(center - tip, center + arm * .82f, new Color(heavy ? Fire : Blue, opacity), 3, true);
            if (age < .58f) DrawLine(center, center + arm * .4f, new Color(heavy ? Gold : Ivory, opacity), 2, true);
        }
    }

    internal static void VerifyImpressions()
    {
        var effect = new SiegeFx { ParticleLimit = 24 };
        try { CheckWave(effect); }
        finally { effect.Free(); }
    }

    private static void CheckWave(SiegeFx effect)
    {
        effect.Shoot(new Volley(0, Vec.Zero, Vec.UnitY, Gear.Lance));
        effect.Contacts([]);
        if (effect.lines.Count != 1 || effect.marks.Count != 0 || effect.bits.Count != 0)
            throw new InvalidOperationException("Empty cuts must only leave a firing path.");
        List<Siege.Contact> hits = [];
        for (int i = 0; i < Siege.ContactLimit; i++)
            hits.Add(new(Vec.Zero, Vec.UnitX, Siege.Source.Shears, i == Siege.ContactLimit - 1, true));
        effect.Contacts(hits);
        if (effect.marks.Count != 1 || !effect.marks[0].Hit.Heavy)
            throw new InvalidOperationException("A weaker cut obscured armor.");
        effect.Overprint([Vec.Zero, new(.5f, 0), new(2, 0)]);
        if (effect.bursts.Count != 2) throw new InvalidOperationException("Nearby ignitions must share a bloom.");
        for (int i = 0; i < 32; i++)
        {
            var p = new Vec(i * 2, 0);
            effect.Contacts([new(p, Vec.UnitX, Siege.Source.Type, false, true)]);
            effect.Overprint([p]);
        }
        effect.Strike(default);
        if (effect.marks.Count != MarkLimit || effect.bursts.Count != FlowerLimit ||
            effect.marks.FindAll(m => m.Split).Count > SplinterLimit || effect.bits.Count > effect.ParticleLimit)
            throw new InvalidOperationException("A dense wave exceeded its illustration budget.");
        effect.Clear();
        effect.reduced = true;
        effect.Contacts(hits);
        effect.Strike(Vec.Zero);
        effect.Kills([Vec.UnitX], Vec.UnitX);
        if (effect.ember != Vec.UnitX || effect.emberEnd <= 0)
            throw new InvalidOperationException("An isolated burn must leave an impression without sparks.");
        if (effect.bits.Count != 0 || effect.marks.Count != 1 || effect.blastEnd <= 0)
            throw new InvalidOperationException("Quiet impacts must preserve the impression without debris.");
    }

    private void DrawContact(Mark mark)
    {
        var hit = mark.Hit;
        var p = ProjectAnchor(hit.Position, hit.Heavy ? .52f : .29f);
        float remaining = Mathf.Clamp((mark.End - now) / MarkLife, 0, 1);
        float a = Math.Min(1, remaining * 2) * (LowFlash ? .72f : 1);
        float recoil = reduced || LowFlash ? 0 : MathF.Pow(remaining, 3);
        float size = (hit.Heavy ? 1.25f : 1) * (1 + recoil * .36f) * ImpactScale;
        Color ink = new(Ink, a), gold = new(LowFlash ? Blue : Gold, a), fire = new(Fire, a);
        Color cut = new(LowFlash ? Blue : Ivory, a);
        var axis = across * hit.Approach.X + along * hit.Approach.Y;
        var dir = axis.LengthSquared() > .001f ? axis.Normalized() : Vector2.Right;
        var side = dir.Orthogonal();
        if (mark.Split && !reduced && !LowFlash)
            TornMask(p, dir, hit.Heavy, 1 - remaining);
        switch (hit.Tool)
        {
            case Siege.Source.Type:
                // The same letterform as the striker, pressed at a slight angle.
                DrawSetTransform(p, -.15f + recoil * .25f, Vector2.One * size);
                DrawRect(new(-6, -7, 13, 15), ink);
                DrawRect(new(-6, -7, 13, 15), gold, false, 1.5f);
                DrawLine(new(-4, -4), new(5, -4), gold, 2);
                DrawLine(new(0, -4), new(0, 5), gold, 2.5f);
                DrawSetTransform(Vector2.Zero);
                break;
            case Siege.Source.Shears:
                // Two opposing snips close across the firing direction.
                for (int i = -1; i <= 1; i += 2)
                {
                    var d = (side * 10 + dir * i * (4 + 4 * recoil)) * size;
                    var notch = p - dir * 3 * size;
                    DrawLine(p - d, p + d, ink, 4, true);
                    DrawColoredPolygon([p - d, p + d, notch], cut);
                }
                break;
            case Siege.Source.Wax:
                // A falling bead leaves a thin neck attached to the wick.
                var drop = p + Vector2.Down * (6 - 8 * recoil) * size;
                DrawColoredPolygon([p - Vector2.Down * 10 * size,
                    drop + Vector2.Right * 5 * size, drop - Vector2.Right * 5 * size], ink);
                DrawCircle(drop, 6 * size, ink);
                DrawCircle(drop, 4.5f * size, fire);
                if (!LowFlash) DrawCircle(drop - new Vector2(1, 2), 1.6f * size, gold);
                break;
            case Siege.Source.Seal:
                DrawCircle(p, 7 * size, ink, false, 3);
                DrawCircle(p, 6 * size, fire, false, 2);
                break;
            case Siege.Source.Rider:
                DrawLine(p - (dir + side) * 6 * size, p, ink, 3);
                DrawLine(p - (dir - side) * 6 * size, p, ink, 3);
                break;
        }
    }

    private void Scatter(Vec p, int amount, Color color, float speed, Fleck kind, bool major = false)
    {
        if (reduced || LowFlash || ParticleLimit <= 0) return;
        int cap = major ? ParticleLimit : ParticleLimit * 2 / 3;
        for (int i = 0; i < amount && bits.Count < cap; i++)
        {
            float life = .24f + rng.NextSingle() * .22f;
            float delay = rng.NextSingle() * .045f;
            var drift = Vector2.FromAngle(rng.NextSingle() * Mathf.Tau) * (speed * (.30f + rng.NextSingle() * .70f));
            drift.Y *= .72f;
            float lift = (major ? 40 : 24) * (.4f + .6f * rng.NextSingle());
            bits.Add(new(p, drift, lift, color, kind, now + life + delay, life));
        }
    }

    private void DrawFleck(Spark b)
    {
        float age = b.Life - (b.End - now);
        if (age < 0) return;
        float t = age / b.Life;
        // A short parabolic flight, one subdued bounce and a final stain.
        bool landed = t > .74f;
        float u = landed ? (t - .74f) / .26f : t / .74f;
        float height = b.Lift * 4 * u * (1 - u) * (landed ? .12f : 1);
        var ground = ProjectAnchor(b.Start, .12f) + b.Drift * (age * (1 - .31f * t));
        var p = ground + Vector2.Up * height;
        float a = Math.Min(1, (1 - t) * 2.3f);
        Color tint = new(b.Color, a);
        if (b.Kind == Fleck.Wax)
        {
            DrawCircle(ground, 2, new Color(Ink, .35f * a));
            DrawCircle(p, 2.8f, tint);
            if (!landed) DrawCircle(p - Vector2.One, 1.2f, new Color(Gold, a));
        }
        else if (b.Kind == Fleck.Type)
            DrawRect(new(p - Vector2.One * 2, Vector2.One * 4), tint);
        else
        {
            var axis = Vector2.FromAngle(b.Drift.Angle() + t * 6) * (b.Kind == Fleck.Ink ? 2 : 3.8f);
            DrawLine(p - axis, p + axis, tint, 2.4f);
        }
    }
}
