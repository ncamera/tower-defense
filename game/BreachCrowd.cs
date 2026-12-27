using Defense;
using Godot;
using static Godot.Vector3;

public partial class BreachWorld
{
    private void Upload(Siege s, bool reduced)
    {
        if (grunts.InstanceCount < s.Count) grunts.InstanceCount = s.Count;
        if (giants.InstanceCount < s.Count) giants.InstanceCount = s.Count;
        int heavy = 0, light = 0;
        foreach (var unit in s.Horde)
        {
            var mesh = unit.Heavy ? giants : grunts;
            int index = unit.Heavy ? heavy++ : light++;
            var p = At(unit.Position);
            // The cosmetic seed stays with a unit when the horde list is compacted.
            float seed = (unit.GetHashCode() & 255) / 255f;
            // Distance along the road drives both feet, so slow and pause also slow the gait.
            float beat = reduced ? 0 : Mathf.Sin(p.X * (unit.Heavy ? 4.2f : 8.6f) + seed * Mathf.Tau);
            float lift = unit.Heavy ? .032f * beat * beat : .065f * Mathf.Abs(beat);
            p.Y = .08f + .11f * Mathf.Clamp(-p.X - 11.4f, 0, 1) + lift;
            float yaw = .37f * Mathf.Cos(p.X * .33f);
            var basis = new Basis(Up, yaw + (unit.Heavy ? .05f : .16f) * beat)
                * new Basis(Right, beat * (unit.Heavy ? .14f : .09f));
            float hit = unit.HitTicks / 5f;
            if (!reduced && hit > 0)
            {
                float stagger = hit * hit * Recoil;
                // Rigid helmets rock back as a piece. Paper imps crumple at the waist.
                if (unit.Heavy) basis *= new Basis(Back, .19f * stagger);
                else
                {
                    basis *= new Basis(Back, .31f * stagger);
                    basis = basis.Scaled(new(1 + .14f * stagger, 1 - .28f * stagger, 1 + .13f * stagger));
                }
            }
            if (unit.Heavy) basis = basis.Scaled(One * 1.52f);
            mesh.SetInstanceTransform(index, new Transform3D(basis, p));
            // Two flags in blue keep the shared crowd shader and one upload per instance.
            float flags = (unit.Heavy ? .5f : 0) + (unit.BurnTicks > 0 ? .25f : 0);
            mesh.SetInstanceCustomData(index, new Color(LowFlash ? hit * .19f : hit, seed, flags, beat));
        }
        giants.VisibleInstanceCount = heavy;
        grunts.VisibleInstanceCount = light;
    }
}
