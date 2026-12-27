using Defense;
using Godot;
using System;
using System.Collections.Generic;
using Vec = System.Numerics.Vector2;

internal partial class SiegeFx
{
    private const int MarkLimit = 40;
    private const float MarkLife = .22f;
    private enum Fleck { Ink, Paper, Wax, Type }
    private readonly record struct Mark(Siege.Contact Hit, float End);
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

    public void Contacts(List<Siege.Contact> batch)
    {
        if (batch.Count == 0) return;
        // Keep one punch per cluster and tool. Process armored victims first
        // so a line of small enemies cannot hide the most important hits.
        Span<int> drawn = stackalloc int[5];
        drawn.Clear();
        for (int pass = 0; pass < 2; pass++)
        foreach (var hit in batch)
        {
            if (hit.Heavy != (pass == 0) || drawn[(int)hit.Tool] >= 6) continue;
            bool crowded = false;
            for (int i = marks.Count - 1; i >= 0 && marks[i].End > now + MarkLife - .07f; i--)
            {
                var prior = marks[i].Hit;
                if (prior.Tool != hit.Tool || hit.Heavy && !prior.Heavy) continue;
                if (Vec.DistanceSquared(prior.Position, hit.Position) < .48f)
                {
                    crowded = true;
                    break;
                }
            }
            if (crowded) continue;
            drawn[(int)hit.Tool]++;
            if (marks.Count == MarkLimit) marks.RemoveAt(0);
            marks.Add(new(hit, now + MarkLife));
            int count = hit.Heavy ? 6 : hit.Lethal ? 4 : 2;
            switch (hit.Tool)
            {
                case Siege.Source.Type: Scatter(hit.Position, count, Gold, 125, Fleck.Type); break;
                case Siege.Source.Shears: Scatter(hit.Position, count, Ivory, 152, Fleck.Paper); break;
                case Siege.Source.Wax: Scatter(hit.Position, count, Fire, 96, Fleck.Wax); break;
                case Siege.Source.Rider: Scatter(hit.Position, 2, Blue, 90, Fleck.Paper); break;
                // Seal debris is emitted once at its center, regardless of victim count.
            }
        }
    }

    private void DrawContact(Mark mark)
    {
        var hit = mark.Hit;
        var p = ProjectAnchor(hit.Position, hit.Heavy ? .52f : .29f);
        float remaining = (mark.End - now) / MarkLife;
        float a = Math.Min(1, remaining * 2) * (LowFlash ? .72f : 1);
        float recoil = reduced || LowFlash ? 0 : MathF.Pow(remaining, 3);
        float size = (hit.Heavy ? 1.25f : 1) * (1 + recoil * .36f) * ImpactScale;
        Color ink = new(Ink, a), gold = new(LowFlash ? Blue : Gold, a), fire = new(Fire, a);
        Color cut = new(LowFlash ? Blue : Ivory, a);
        var axis = across * hit.Approach.X + along * hit.Approach.Y;
        var dir = axis.LengthSquared() > .001f ? axis.Normalized() : Vector2.Right;
        var side = dir.Orthogonal();
        switch (hit.Tool)
        {
            case Siege.Source.Type:
                // Offset relief and a square punched out of the plate.
                float r = 6 * size;
                DrawRect(new(p - Vector2.One * r, Vector2.One * (2 * r)), ink, false, 3);
                DrawRect(new(p - Vector2.One * (r - 1) - Vector2.Down, Vector2.One * (2 * r - 2)), gold, false, 2);
                break;
            case Siege.Source.Shears:
                // Two opposing snips close across the firing direction.
                for (int i = -1; i <= 1; i += 2)
                {
                    var d = (side * 10 + dir * i * (4 + 3 * recoil)) * size;
                    DrawLine(p - d, p + d, ink, 4, true);
                    DrawLine(p - d, p + d, cut, 2, true);
                }
                break;
            case Siege.Source.Wax:
                var tail = p + Vector2.Down * size * (10 - 6 * recoil);
                DrawCircle(p, 6 * size, ink, false, 2);
                DrawCircle(p, 4 * size, fire);
                DrawLine(p, tail, fire, 3);
                DrawCircle(tail, 2.5f * size, fire);
                if (!LowFlash) DrawCircle(p - new Vector2(1, 2), 1.6f * size, gold);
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
