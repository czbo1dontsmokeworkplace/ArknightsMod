using System;
using Microsoft.Xna.Framework;

namespace ArknightsMod.Content.Projectiles.Charged;

// Profession-specific motion. Other professions retain their own shared curve.
internal static class DreadnoughtSwingMotion
{
    internal const float ReadyAngle = -MathHelper.Pi / 6;
    internal const float BackEnd = .29f, CutStart = .40f, CutEnd = .65f;
    private static float Ease(float x) { x = Math.Clamp(x, 0, 1); return x * x * (3 - 2 * x); }
    internal static float Offset(float progress) {
        float p = Math.Clamp(progress, 0, 1);
        // Lift out of the lowered grip, pause at the shoulder, cut down across the aim,
        // then rotate back towards the hip while the blade is sheathed.
        const float rest = .98f, peak = -2.24f, follow = 1.04f;
        if (p < BackEnd) return MathHelper.Lerp(rest, peak, Ease(p / BackEnd));
        if (p < CutStart) return peak;
        if (p < CutEnd) return MathHelper.Lerp(peak, follow, Ease((p - CutStart) / (CutEnd - CutStart)));
        return MathHelper.Lerp(follow, rest, Ease((p - CutEnd) / (1f - CutEnd)));
    }
    internal static float Angle(float aim, int facing, float progress) => aim + Offset(progress) * facing;
    internal static bool Striking(float p) => p >= CutStart && p < CutEnd;
    internal static float Intensity(float p) {
        if (!Striking(p)) return 0;
        float lo = CutStart, hi = CutEnd;
        return MathF.Sin(MathHelper.Pi * (p - lo) / (hi - lo));
    }
}
