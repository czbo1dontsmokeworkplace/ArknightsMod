using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;

namespace ArknightsMod.Content.Projectiles;

// Canonical motion is authored to the right, +Y down. Transform source points, effects,
// sprite orientation and collision through the same frame. No left/up/down animation copies.
internal readonly record struct CastAim(int Face, float Pitch, int GravitySign)
{
    internal static CastAim From(Vector2 aim, int fallbackFace, float gravity = 1f)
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
