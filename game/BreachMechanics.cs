using Defense;
using Godot;
using System;

public partial class BreachWorld
{
    private struct Stroke(Volley shot)
    {
        public readonly float Angle = Mathf.Atan2(shot.To.Y - shot.From.Y, shot.To.X - shot.From.X);
        private float remaining = 1;
        private bool fresh = true;

        public float Advance(float dt, float duration, bool quiet)
        {
            // Keep one contact frame even when several simulation ticks preceded the draw.
            if (quiet) remaining = 0;
            else if (!fresh) remaining = Mathf.Max(0, remaining - dt / duration);
            fresh = false;
            return 1 - remaining;
        }

        // A repeat can cross empty road while the machine's sweep has moved on.
        public readonly float Facing(float live, float phase) => phase >= 1 ? live :
            Mathf.LerpAngle(Angle, live, Mathf.SmoothStep(.35f, 1, phase));

        public (float Phase, float Angle, float Snip) TowerPose(Gear kind, float live, float dt, bool quiet, float recoil)
        {
            float duration = kind switch { Gear.Lance => .29f, Gear.Flame => .21f, _ => .085f };
            float phase = Advance(dt, duration, quiet);
            return (phase, Facing(live, phase), kind == Gear.Lance ? recoil * BladeStroke(phase) : 0);
        }
    }

    // Local +X is the printing face. Catch the slider behind its rest position.
    private static float HammerStroke(float t) => t >= 1 ? 0 :
        .34f - .66f * Mathf.SmoothStep(.07f, .51f, t) + .32f * Mathf.SmoothStep(.62f, 1, t);

    private static float BladeStroke(float t) => t >= 1 ? 0 :
        .26f - .34f * Mathf.SmoothStep(.31f, .69f, t) + .08f * Mathf.SmoothStep(.69f, 1, t);

    private static (float Compression, float Flick) WaxStroke(float t)
    {
        if (t >= 1) return default;
        float stretch = Mathf.SmoothStep(.12f, .49f, t);
        float settle = Mathf.SmoothStep(.49f, 1, t);
        return (1 - 1.4f * stretch + .4f * settle,
            -.33f * stretch + .42f * Mathf.SmoothStep(.49f, .8f, t) - .09f * Mathf.SmoothStep(.8f, 1, t));
    }

    private static float WingStroke(float t) => t >= 1 ? 0 :
        1 - 1.36f * Mathf.SmoothStep(0, .57f, t) + .36f * Mathf.SmoothStep(.57f, 1, t);

    internal static void VerifyMechanisms()
    {
        var repeat = new Stroke(new Volley(0, new(3, 2), new(3, 9), Gear.Lance));
        var (first, angle, snip) = repeat.TowerPose(Gear.Lance, -.7f, .1f, quiet: false, recoil: 0);
        if (!Mathf.IsEqualApprox(angle, Mathf.Pi / 2) || snip != 0)
            throw new InvalidOperationException("Zero recoil must preserve the repeat heading without closing the blades.");
        float hold = repeat.Advance(.06f, .29f, false);
        if (first != 0 || !Mathf.IsEqualApprox(repeat.Facing(-.7f, hold), Mathf.Pi / 2)
            || repeat.Advance(0, .29f, false) != hold || BladeStroke(hold) != BladeStroke(first)
            || BladeStroke(.69f) >= 0)
            throw new InvalidOperationException("Shears lost their repeat direction, hold or spring.");
        if (HammerStroke(first) <= 0 || HammerStroke(.55f) >= 0 || WingStroke(.57f) >= 0
            || WaxStroke(first).Compression <= 0 || WaxStroke(.49f).Flick >= 0 || WaxStroke(.8f).Flick <= 0)
            throw new InvalidOperationException("Missing weapon strike or follow-through.");
        float rest = repeat.Advance(0, .29f, true);
        var (compression, flick) = WaxStroke(rest);
        if (rest != 1 || repeat.Advance(0, .29f, false) != rest || repeat.Facing(-.7f, rest) != -.7f
            || !Mathf.IsZeroApprox(HammerStroke(rest)) || !Mathf.IsZeroApprox(BladeStroke(rest))
            || !Mathf.IsZeroApprox(compression) || !Mathf.IsZeroApprox(flick) || !Mathf.IsZeroApprox(WingStroke(rest)))
            throw new InvalidOperationException("Quiet mode retained a firing pose.");
    }
}
