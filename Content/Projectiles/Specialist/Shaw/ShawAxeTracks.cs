using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;

namespace ArknightsMod.Content.Projectiles.Specialist.Shaw;

// Canonical motion is authored to the right, +Y down. Transform source points, effects,
// sprite orientation and collision through the same frame. No left/up/down animation copies.
internal readonly record struct ShawAim(int Face, float Pitch, int GravitySign)
{
    internal static ShawAim From(Vector2 aim, int fallbackFace, float gravity = 1f)
    {
        int face = MathF.Abs(aim.X) <= 0.0001f ? (fallbackFace < 0 ? -1 : 1) : (aim.X < 0 ? -1 : 1);
        int gravitySign = gravity < 0f ? -1 : 1;
        float pitch = !float.IsFinite(aim.X) || !float.IsFinite(aim.Y) || aim.LengthSquared() < .00001f
            ? 0f : MathF.Atan2(aim.Y * gravitySign, MathF.Abs(aim.X));
        return new(face, pitch, gravitySign);
    }

    internal Vector2 Map(Vector2 local)
    {
        float c = MathF.Cos(Pitch), s = MathF.Sin(Pitch);
        return new(Face * (local.X * c - local.Y * s), GravitySign * (local.X * s + local.Y * c));
    }
    internal Vector2 Axis(float localAngle = 0f) => Map(new(MathF.Cos(localAngle), MathF.Sin(localAngle)));
    internal float SpriteRotation(float localAngle, float textureAxis) =>
        Face * GravitySign * (Pitch + localAngle - textureAxis);
    internal SpriteEffects Effects => (Face < 0 ? SpriteEffects.FlipHorizontally : SpriteEffects.None)
        | (GravitySign < 0 ? SpriteEffects.FlipVertically : SpriteEffects.None);
    internal Vector2 TextureGrip(Vector2 grip, int width, int height) =>
        new(Face < 0 ? width - grip.X : grip.X, GravitySign < 0 ? height - grip.Y : grip.Y);

    internal Vector2 Hand(Player player, float localArmAngle = 0f, bool poseArm = false)
    {
        float angle = Axis(localArmAngle).ToRotation();
        // Composite arm converts through player gravity internally.
        float arm = GravitySign < 0 ? -angle - MathHelper.PiOver2 : angle - MathHelper.PiOver2;
        const Player.CompositeArmStretchAmount stretch = Player.CompositeArmStretchAmount.Full;
        if (poseArm) player.SetCompositeArmFront(true, stretch, arm);
        return player.GetFrontHandPosition(stretch, arm) + new Vector2(0f, player.gfxOffY);
    }
}

// Position and rotation samples from the combined Shaw item in Lost and Found, at 30 fps.
internal static class ShawAxeTracks
{
    private static readonly Vector3[] BackAttackBegin =
    [
        new(19f, 8f, 2.400f),
        new(18f, 6f, -1.803f),
        new(16f, 3f, -1.573f),
        new(14f, 0f, -1.322f),
        new(13f, -3f, -1.086f),
        new(12f, -4f, -0.934f)
    ];

    private static readonly Vector3[] BackAttackEnd =
    [
        new(12f, -4f, -0.934f),
        new(12f, -3f, -1.016f),
        new(15f, 1f, -1.426f),
        new(18f, 6f, -1.789f),
        new(19f, 7f, -1.919f),
        new(19f, 8f, 2.400f)
    ];

    private static readonly Vector3[] BackAttackLoop =
    [
        new(12f, -4f, -0.934f),
        new(12f, -5f, -1.002f),
        new(12f, -5f, -1.115f),
        new(13f, -6f, -1.203f),
        new(13f, -6f, -1.261f),
        new(13f, -6f, -1.301f),
        new(13f, -7f, -1.323f),
        new(13f, -7f, -1.335f),
        new(13f, -7f, -1.342f),
        new(18f, -15f, -0.838f),
        new(30f, -15f, 0.598f),
        new(27f, -1f, 1.300f),
        new(14f, 9f, 2.135f),
        new(14f, 9f, 2.135f),
        new(14f, 9f, 2.135f),
        new(14f, 9f, 2.135f),
        new(14f, 9f, 2.135f),
        new(15f, 8f, 2.211f),
        new(18f, 8f, 2.350f),
        new(18f, 7f, 2.386f),
        new(18f, 7f, 2.348f),
        new(18f, 5f, 2.221f),
        new(18f, 3f, 1.973f),
        new(15f, -1f, 0.665f),
        new(13f, -3f, -0.476f),
        new(12f, -4f, -0.934f)
    ];

    private static readonly Vector3[] BackSkillRight =
    [
        new(17f, -3f, 0f),
        new(20f, 12f, -0.013f),
        new(20f, 12f, -0.013f),
        new(20f, 12f, -0.013f),
        new(20f, 12f, -0.013f),
        new(20f, 12f, -0.013f),
        new(20f, 12f, -0.013f),
        new(21f, 12f, -0.013f),
        new(21f, 10f, -0.013f),
        new(21f, 9f, -0.013f),
        new(22f, 7f, -0.013f),
        new(22f, 6f, -0.013f),
        new(22f, 5f, -0.013f),
        new(23f, 4f, -0.013f),
        new(23f, 4f, -0.013f),
        new(23f, 3f, -0.013f),
        new(23f, 3f, -0.013f),
        new(23f, 3f, -0.013f),
        new(22f, 2f, -0.013f),
        new(20f, 2f, -0.013f),
        new(20f, 2f, -0.013f),
        new(20f, 2f, -0.013f),
        new(20f, 2f, -0.013f),
        new(20f, 2f, -0.013f),
        new(21f, 2f, -0.013f),
        new(21f, 1f, -0.013f),
        new(22f, 1f, -0.013f),
        new(23f, 2f, -0.013f),
        new(23f, 2f, -0.013f),
        new(22f, 4f, -0.013f),
        new(22f, 7f, -0.013f),
        new(21f, 10f, -0.013f),
        new(20f, 12f, -0.013f),
        new(20f, 12f, -0.013f),
        new(19f, 12f, -0.013f),
        new(19f, 12f, -0.013f),
        new(19f, 12f, -0.013f),
        new(19f, 12f, -0.013f),
        new(20f, 12f, -0.013f),
        new(20f, 12f, -0.013f),
        new(17f, -3f, -0.007f)
    ];

    private static readonly Vector3[] BackSkillUp =
    [
        new(17f, -3f, 0f),
        new(20f, 12f, -0.013f),
        new(20f, 12f, -0.013f),
        new(20f, 12f, -0.013f),
        new(20f, 12f, -0.013f),
        new(20f, 12f, -0.013f),
        new(20f, 12f, -0.013f),
        new(21f, 12f, -0.140f),
        new(21f, 10f, -0.262f),
        new(21f, 8f, -0.377f),
        new(22f, 6f, -0.482f),
        new(22f, 5f, -0.574f),
        new(22f, 3f, -0.650f),
        new(22f, 2f, -0.710f),
        new(22f, 1f, -0.754f),
        new(22f, 0f, -0.783f),
        new(22f, 0f, -0.799f),
        new(22f, -1f, -0.804f),
        new(21f, 1f, -0.804f),
        new(19f, 3f, -0.804f),
        new(18f, 3f, -0.804f),
        new(18f, 3f, -0.804f),
        new(19f, 2f, -0.804f),
        new(19f, 1f, -0.804f),
        new(20f, 1f, -0.804f),
        new(20f, 0f, -0.804f),
        new(21f, -1f, -0.804f),
        new(22f, -1f, -0.804f),
        new(23f, -1f, -0.769f),
        new(23f, 1f, -0.670f),
        new(22f, 6f, -0.511f),
        new(21f, 10f, -0.307f),
        new(20f, 12f, -0.109f),
        new(20f, 12f, -0.013f),
        new(19f, 12f, -0.013f),
        new(19f, 12f, -0.013f),
        new(19f, 12f, -0.013f),
        new(19f, 12f, -0.013f),
        new(20f, 12f, -0.013f),
        new(20f, 12f, -0.013f),
        new(17f, -3f, -0.007f)
    ];

    private static readonly Vector3[] FrontAttackBegin =
    [
        new(19f, 8f, 2.400f),
        new(18f, 6f, -1.803f),
        new(16f, 3f, -1.573f),
        new(14f, 0f, -1.322f),
        new(13f, -3f, -1.086f),
        new(12f, -4f, -0.934f)
    ];

    private static readonly Vector3[] FrontAttackEnd =
    [
        new(12f, -4f, -0.934f),
        new(12f, -3f, -1.016f),
        new(15f, 1f, -1.426f),
        new(18f, 6f, -1.789f),
        new(19f, 7f, -1.919f),
        new(19f, 8f, 2.400f)
    ];

    private static readonly Vector3[] FrontAttackLoop =
    [
        new(12f, -4f, -0.934f),
        new(12f, -5f, -1.002f),
        new(12f, -5f, -1.115f),
        new(13f, -6f, -1.203f),
        new(13f, -6f, -1.261f),
        new(13f, -6f, -1.301f),
        new(13f, -7f, -1.323f),
        new(13f, -7f, -1.335f),
        new(13f, -7f, -1.342f),
        new(18f, -15f, -0.838f),
        new(22f, -13f, 0.598f),
        new(24f, 3f, 1.300f),
        new(14f, 9f, 2.135f),
        new(14f, 9f, 2.135f),
        new(14f, 9f, 2.135f),
        new(14f, 9f, 2.135f),
        new(14f, 9f, 2.135f),
        new(15f, 8f, 2.211f),
        new(18f, 8f, 2.350f),
        new(18f, 7f, 2.386f),
        new(18f, 7f, 2.348f),
        new(18f, 5f, 2.221f),
        new(18f, 3f, 1.973f),
        new(15f, -1f, 0.665f),
        new(13f, -3f, -0.476f),
        new(12f, -4f, -0.934f)
    ];

    private static readonly Vector3[] FrontSkillDown =
    [
        new(17f, -3f, 0f),
        new(20f, 12f, -0.013f),
        new(20f, 12f, -0.013f),
        new(20f, 12f, -0.013f),
        new(20f, 12f, -0.013f),
        new(20f, 12f, -0.013f),
        new(20f, 12f, -0.013f),
        new(20f, 12f, 0.073f),
        new(20f, 11f, 0.155f),
        new(19f, 9f, 0.233f),
        new(19f, 8f, 0.303f),
        new(19f, 7f, 0.365f),
        new(19f, 6f, 0.417f),
        new(19f, 5f, 0.458f),
        new(19f, 4f, 0.487f),
        new(19f, 4f, 0.506f),
        new(19f, 3f, 0.517f),
        new(18f, 3f, 0.521f),
        new(17f, 2f, 0.521f),
        new(16f, 1f, 0.521f),
        new(15f, 1f, 0.521f),
        new(15f, 1f, 0.521f),
        new(16f, 1f, 0.521f),
        new(16f, 1f, 0.521f),
        new(17f, 2f, 0.521f),
        new(17f, 2f, 0.521f),
        new(18f, 2f, 0.521f),
        new(19f, 2f, 0.521f),
        new(19f, 2f, 0.497f),
        new(19f, 4f, 0.430f),
        new(19f, 7f, 0.323f),
        new(19f, 10f, 0.185f),
        new(19f, 12f, 0.052f),
        new(20f, 12f, -0.013f),
        new(19f, 12f, -0.013f),
        new(19f, 12f, -0.013f),
        new(19f, 12f, -0.013f),
        new(19f, 12f, -0.013f),
        new(20f, 12f, -0.013f),
        new(20f, 12f, -0.013f),
        new(17f, -3f, -0.007f)
    ];

    private static readonly Vector3[] FrontSkillRight =
    [
        new(17f, -3f, 0f),
        new(20f, 12f, -0.013f),
        new(20f, 12f, -0.013f),
        new(20f, 12f, -0.013f),
        new(20f, 12f, -0.013f),
        new(20f, 12f, -0.013f),
        new(20f, 12f, -0.013f),
        new(21f, 12f, -0.013f),
        new(21f, 10f, -0.013f),
        new(21f, 9f, -0.013f),
        new(22f, 7f, -0.013f),
        new(22f, 6f, -0.013f),
        new(22f, 5f, -0.013f),
        new(23f, 4f, -0.013f),
        new(23f, 4f, -0.013f),
        new(23f, 3f, -0.013f),
        new(23f, 3f, -0.013f),
        new(23f, 3f, -0.013f),
        new(22f, 2f, -0.013f),
        new(20f, 2f, -0.013f),
        new(20f, 2f, -0.013f),
        new(20f, 2f, -0.013f),
        new(20f, 2f, -0.013f),
        new(20f, 2f, -0.013f),
        new(21f, 2f, -0.013f),
        new(21f, 1f, -0.013f),
        new(22f, 1f, -0.013f),
        new(23f, 2f, -0.013f),
        new(23f, 2f, -0.013f),
        new(22f, 4f, -0.013f),
        new(22f, 7f, -0.013f),
        new(21f, 10f, -0.013f),
        new(20f, 12f, -0.013f),
        new(20f, 12f, -0.013f),
        new(19f, 12f, -0.013f),
        new(19f, 12f, -0.013f),
        new(19f, 12f, -0.013f),
        new(19f, 12f, -0.013f),
        new(20f, 12f, -0.013f),
        new(20f, 12f, -0.013f),
        new(17f, -3f, -0.007f)
    ];

    internal static Vector3 Sample(ShawAim aim, bool axe, float frame)
    {
        bool rear = aim.Face < 0;
        if (!axe)
        {
            if (rear) return At(aim.Pitch < -.33f ? BackSkillUp : BackSkillRight, frame);
            return At(aim.Pitch > .33f ? FrontSkillDown : FrontSkillRight, frame);
        }
        Vector3 pose = frame < 10 ? At(rear ? BackAttackBegin : FrontAttackBegin, frame)
            : frame < 60 ? At(rear ? BackAttackLoop : FrontAttackLoop, frame - 10)
            : At(rear ? BackAttackEnd : FrontAttackEnd, frame - 60);

        // Fit the long haft to Terraria's shorter arm. The blade crosses the aim axis on tick 32
        // and rests in front of the player instead of rotating back through the floor.
        const float windup = -.84f;
        if (pose.Z > windup) pose.Z = windup + (pose.Z - windup) * .42f;
        return pose;
    }

    private static Vector3 At(Vector3[] samples, float frame)
    {
        float t = Math.Clamp(frame * .5f, 0, samples.Length - 1);
        int i = Math.Min(samples.Length - 2, (int)t);
        return Vector3.Lerp(samples[i], samples[i + 1], t - i);
    }
}
