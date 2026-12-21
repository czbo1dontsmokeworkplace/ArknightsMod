using ArknightsMod.Content.Items.Weapons.Guard.Crusher;
using ArknightsMod.Content.Projectiles.Charged;
using Microsoft.Xna.Framework;
using System;

namespace ArknightsMod.Content.Projectiles.Guard.Crusher;

// Screen coordinates: positive rotation is clockwise. Downcuts turn left CCW / right CW;
// an uppercut reverses that direction. Gravity mirroring is supplied by the caller's facing.
internal static class CrusherSwingMotion
{
    internal static int RotationDirection(CrusherKind kind, int facing) => kind == CrusherKind.Ulpianus ? -facing : facing;
    internal static float ReleaseDuration(CrusherKind kind, float attackSpeed) => BladeSwingTemplate.Duration(attackSpeed);
    internal static float Angle(CrusherKind kind, float aim, int facing, float progress)
    {
        if (kind is not (CrusherKind.Quartz or CrusherKind.Hoederer))
            return BladeSwingTemplate.Angle(aim, RotationDirection(kind, facing), progress);
        // The pose and swept hitbox share a short follow-through and damped stop.
        float t = Math.Clamp(progress, 0, 1);
        float tilt = MathHelper.SmoothStep(-2.05f, 1.33f, Math.Clamp((t - .13f) / .55f, 0, 1));
        if (t > .68f)
        {
            float stop = (t - .68f) / .32f;
            tilt += .075f * MathF.Sin(stop * 4 * MathF.PI) * (1 - stop);
        }
        return aim + tilt * facing;
    }
}
