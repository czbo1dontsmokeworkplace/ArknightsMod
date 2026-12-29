using System;
using Microsoft.Xna.Framework;
using Terraria;

namespace ArknightsMod.Content.NPCs.Enemy.Crazelyseon;

// Each hazard stays fixed at its networked origin. The same equations feed
// premonitions, live visuals and collision, including when joining mid-pattern.
public sealed partial class CrazelyseonHazard
{
    internal const int SeamActive = 11, MirrorTravel = 34, SpiralTravel = 79, ResonanceTravel = 53;
    internal const float SeamHalf = 1230f, SeamWidth = 34f;
    internal const float MirrorRange = 838f, MirrorRadius = 38f;
    internal const float SpiralRadius = 26f, SpiralRefuge = 222f, SpiralOuter = 935f;
    internal const float ResonanceOuter = 812f, ResonanceHalf = 13f;
    internal float ResonanceGap => Parent?.Attack == Crazelyseon.Move.Death ? .75f : .54f;

    internal bool IsRitualHazard => Kind is HazardKind.Seam or HazardKind.MirrorGate or HazardKind.MirrorShade or HazardKind.Spiral or HazardKind.Resonance;
    internal Vector2 Axis => Projectile.velocity.SafeNormalize(Vector2.UnitX);

    internal static Vector2 MirrorPosition(Vector2 center, Vector2 axis, float frame)
    {
        float t = MathHelper.Clamp(frame / (float)(MirrorTravel - 1), 0, 1);
        float distance = MathHelper.Lerp(-MirrorRange, MirrorRange, .56f * t + .44f * Crazelyseon.Smooth(t));
        return center + axis * distance;
    }

    internal Vector2 MirrorAt(float frame) => MirrorPosition(Projectile.Center, Axis, frame);

    internal Vector2 SpiralAt(float frame)
    {
        float t = MathHelper.Clamp(frame / (SpiralTravel - 1f), 0, 1);
        float radius = MathHelper.Lerp(SpiralOuter, SpiralRefuge, .34f * t + .66f * Crazelyseon.Smooth(t));
        float angle = Turn * (.44f * t + 1.41f * t * t);
        return Projectile.Center + Axis.RotatedBy(angle) * radius;
    }

    internal float WaveRadius => MathHelper.Lerp(12f, ResonanceOuter,
        MathHelper.Clamp(FlightTime / (ResonanceTravel - 1f), 0f, 1f));

    internal bool WaveOpening(Vector2 radial) =>
        Math.Abs(MathHelper.WrapAngle(radial.ToRotation() - Turn)) < ResonanceGap ||
        Math.Abs(MathHelper.WrapAngle(radial.ToRotation() - Turn - MathHelper.Pi)) < ResonanceGap;

    private bool RitualCollision(Rectangle target)
    {
        Vector2 center = Projectile.Center;
        if (Kind == HazardKind.Seam)
        {
            float point = 0;
            Vector2 edge = Axis * SeamHalf;
            return Collision.CheckAABBvLineCollision(target.TopLeft(), target.Size(), center - edge,
                center + edge, SeamWidth, ref point);
        }
        if (Kind is HazardKind.MirrorShade or HazardKind.Spiral)
        {
            Vector2 core = Kind == HazardKind.Spiral ? SpiralAt(FlightTime) : MirrorAt(FlightTime);
            float radius = Kind == HazardKind.Spiral ? SpiralRadius : MirrorRadius;
            Vector2 near = Vector2.Clamp(core, target.TopLeft(), target.BottomRight());
            return Vector2.DistanceSquared(core, near) <= radius * radius;
        }
        if (Kind == HazardKind.Resonance)
        {
            Vector2 radial = target.Center.ToVector2() - center;
            // Angle is sampled at the player's center. Keep the entire marked
            // aperture usable even if a corner of the hitbox touches its edge.
            if (WaveOpening(radial)) return false;
            float thickness = ResonanceHalf + Math.Min(16f, target.Height * .36f);
            return Math.Abs(radial.Length() - WaveRadius) <= thickness;
        }
        return false;
    }
}
