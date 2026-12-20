using System;
using Microsoft.Xna.Framework;
using Terraria;

namespace ArknightsMod.Content.Items.Weapons.Endfield.Arsenal;

// Angle and projected reach share a single time sample for animation, trails and swept hits.
internal readonly record struct BladePose(float Angle, float Length)
{
    internal Vector2 Tip => Angle.ToRotationVector2() * Length;
}

internal static class BladeMotion
{
    // 0–4 normal, 5–8 Twilight, 9–10 furnace, 11–14 greatsword.
    internal static (float Start, float End) Window(int move) => move switch
    {
        0 or 5 => (.14f, .44f),
        1 or 6 => (.18f, .53f),
        2 or 7 => (.26f, .51f),
        3 => (.12f, .58f),
        4 => (.33f, .63f),
        8 => (.19f, .68f),
        9 or 10 => (.24f, .57f),
        11 => (.31f, .72f),
        12 => (.12f, .76f),
        13 => (.27f, .73f),
        _ => (.54f, .79f)
    };

    private static float Ease(float n) => MathHelper.SmoothStep(0, 1, Math.Clamp(n, 0, 1));

    internal static float Cut(int move, float time)
    {
        var (start, end) = Window(move);
        float t = Math.Clamp((time - start) / (end - start), 0, 1);
        return move switch
        {
            2 or 7 => 1 - (1 - t) * (1 - t) * (1 - t),
            4 or 14 => t * t * (1.65f - .65f * t),
            12 => t * (.55f + t * (1.35f - .9f * t)),
            13 => t * t * (2 - t),
            _ => Ease(t)
        };
    }

    internal static BladePose Pose(Vector2 axis, int move, float time)
    {
        var (start, end) = Window(move);
        float u = Cut(move, time);
        float wind = 1 - Ease(time / start);
        float settle = Ease((time - end) / (1 - end));
        float side = axis.X < 0 ? -1 : 1;
        float basis = axis.ToRotation();
        BladePose Local(float angle, float reach) => new(basis + side * angle, reach);

        if (move is 2 or 7)
        {
            float lunge = u * (1 - .58f * settle);
            return Local(.16f * wind - .12f * settle, 69 + (move == 7 ? 135 : 97) * lunge);
        }
        if (move == 3)
        {
            var blade = new Vector2(57 + 92 * u, 77 * (2 * u - 1));
            return Local(blade.ToRotation() + .36f * wind + .2f * settle, blade.Length() - settle * 45);
        }
        if (move is 12 or 8)
        {
            // A horizontal spin viewed edge-on. Keep angles unwrapped across the rear crossing.
            float angle = move == 12 ? 1.77f - 6.12f * u - .27f * settle : -2.14f + 5.86f * u;
            float x = MathF.Cos(angle), y = MathF.Sin(angle) * (move == 12 ? .51f : .31f);
            float projected = MathF.Atan2(y, x);
            if (angle < -MathF.PI) projected -= MathHelper.TwoPi;
            if (angle > MathF.PI) projected += MathHelper.TwoPi;
            return Local(projected, (move == 12 ? 152 : 206) * MathF.Sqrt(x * x + y * y));
        }
        if (move == 14)
        {
            // Draw up slowly, drop through the target, then recoil very slightly on contact.
            float bounce = MathF.Sin(settle * MathF.PI) * .115f;
            return Local(-1.96f + .93f * wind + 2.38f * u - bounce, 137 + 20 * u);
        }
        float lift = MathF.Sin(MathF.PI * u);
        return move switch
        {
            0 => Local(-.79f + 1.32f * u + .25f * wind + .2f * settle, 94 + 31 * lift),
            1 => Local(1.32f - 2.72f * u - .44f * wind + .24f * settle, 104 + 14 * lift),
            4 => Local(-1.78f + 2.54f * u + .56f * wind - .16f * settle, 113 + 32 * u),
            5 => Local(1.14f - 2.25f * u - .45f * wind - .2f * settle, 142 + 50 * lift),
            6 => Local(-1.52f + 2.68f * u + .4f * wind, 163 + 37 * lift),
            9 or 10 => Local(.89f - 1.48f * u - .54f * wind - .36f * settle, 116 + 41 * lift),
            11 => Local(1.04f - 2.8f * u - .46f * wind + .28f * settle, 131 + 15 * lift),
            _ => Local(-2.35f + 3.29f * u + .8f * wind - .28f * settle, 116 + 34 * lift)
        };
    }

    internal static Vector2 Cross(Vector2 axis, float u)
    {
        Vector2 normal = new(-axis.Y, axis.X);
        return axis * (57 + 92 * u) + normal * ((1 - 2 * u) * 77 * (axis.X < 0 ? -1 : 1));
    }
}
