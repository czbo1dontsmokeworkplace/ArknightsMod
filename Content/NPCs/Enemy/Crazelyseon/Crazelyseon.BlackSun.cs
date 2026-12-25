using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;

namespace ArknightsMod.Content.NPCs.Enemy.Crazelyseon;

// A single stationary projectile describes two banks of four parallel cuts.
// Its origin, initial axis, turn and clock are all part of the existing packet.
internal static class BlackSun
{
    internal const int First = 46, Second = 102, Hold = 12, Lifetime = Second + Hold + 19;
    internal const float Reach = 1410f, Width = 68f;
    internal static bool Live(int age) =>
        age is >= First and < First + Hold or >= Second and < Second + Hold;

    internal static Vector2 Axis(CrazelyseonHazard shot, bool second) =>
        second ? shot.Axis.RotatedBy(shot.Turn) : shot.Axis;

    internal static Vector2 Midpoint(Vector2 center, Vector2 axis, int lane, bool second)
    {
        float offset = Math.Abs(lane) == 1 ? (second ? 472 : 324) : (second ? 1072 : 902);
        return center + new Vector2(-axis.Y, axis.X) * (Math.Sign(lane) * offset);
    }

    internal static bool Hits(CrazelyseonHazard shot, Rectangle target)
    {
        bool second = shot.Age >= Second;
        Vector2 axis = Axis(shot, second), end = axis * Reach;
        for (int lane = -2; lane <= 2; lane++)
        {
            if (lane == 0) continue;
            Vector2 mid = Midpoint(shot.Projectile.Center, axis, lane, second);
            float hit = 0;
            if (Collision.CheckAABBvLineCollision(target.TopLeft(), target.Size(),
                mid - end, mid + end, Width, ref hit)) return true;
        }
        return false;
    }
}

public sealed partial class CrazelyseonVisuals
{
    // Composite before the devices and ordinary shots. The narrow luminous rails
    // stay put during the wind-up while the dark irises close along the path.
    private static void DrawBlackSun(SpriteBatch batch, CrazelyseonHazard shot, float time)
    {
        for (int bank = 0; bank < 2; bank++)
        {
            bool second = bank == 1;
            float age = shot.SampleTime - (second ? BlackSun.Second : BlackSun.First);
            if (age < -BlackSun.First || age >= BlackSun.Hold + 19) continue;
            float telegraph = Crazelyseon.Smooth((age + BlackSun.First) / 11f);
            float closing = Crazelyseon.Smooth(1f + age / BlackSun.First);
            float tail = Crazelyseon.Smooth((age - BlackSun.Hold) / 19f);
            float blaze = age < 0 ? 0f : 1f - tail;
            float alpha = telegraph * (1f - tail) * (.55f + .45f * closing);
            Vector2 axis = BlackSun.Axis(shot, second);
            float angle = axis.ToRotation();
            Color edge = BurstTone(second ? Iris : Ice, age, 9f);
            const float height = 202f;
            for (int lane = -2; lane <= 2; lane++)
            {
                if (lane == 0) continue;
                Vector2 mid = BlackSun.Midpoint(shot.Projectile.Center, axis, lane, second);
                if (!InView(mid, BlackSun.Reach + height)) continue;
                Layer(batch, mid, new Vector2(BlackSun.Reach * 2f, height), angle,
                    Material.Fracture, time + lane, edge, alpha, BlackSun.Width / height, closing, live: blaze);

                float spacing = MathHelper.Lerp(779f, 0f, closing) + 1040f * tail;
                float size = 116f + 74f * closing + blaze * 60f;
                for (int side = -1; side <= 1; side += 2)
                {
                    if (side == 1 && spacing < 1f) continue;
                    Vector2 eye = mid + axis * (side * spacing);
                    if (!InView(eye, size)) continue;
                    Layer(batch, eye, new Vector2(size, size * .82f), angle, Material.Mandorla, time,
                        edge, alpha, .62f, side * (time * 1.3f + closing * 3f), 7f, blaze);
                    Layer(batch, eye, new Vector2(size * .82f, size * .57f), angle,
                        Material.Knot, time, edge, alpha, live: blaze);
                }
            }
        }
    }
}
