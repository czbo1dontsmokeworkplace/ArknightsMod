using System;
using Microsoft.Xna.Framework;
using static ArknightsMod.Content.Items.Weapons.Endfield.EndfieldFx;

namespace ArknightsMod.Content.Items.Weapons.Endfield.Arsenal;

internal static class RimeArt
{
    private static readonly Color Shadow = new(13, 35, 91);
    private static readonly Color Cobalt = new(45, 104, 221);
    private static readonly Color Glacier = new(43, 193, 250);
    private static readonly Color Frostbite = new(101, 249, 249);
    private static readonly Color Silver = new(226, 248, 255);

    private static float Sat(float x) => Math.Clamp(x, 0f, 1f);
    private static float Ease(float x) => MathHelper.SmoothStep(0, 1, Sat(x));
    private static float Rise(float x) => 1 - MathF.Pow(1 - Sat(x), 3);
    private static Vector2 Perp(Vector2 v) => new(-v.Y, v.X);
    private static Vector2 Down(Vector2 axis) => axis.X < 0 ? -Perp(axis) : Perp(axis);
    private static float Angle(Vector2 v) => MathF.Atan2(v.Y, v.X);
    private static float Noise(int seed) => MathF.Abs(MathF.Sin(seed * 13.73f) * 4987.53f) % 1f;

    // Shards keep their initial velocity as the burst ages, with individual spin and gravity.
    private static void Shatter(Vector2 c, float t, int seed, float radius, int count)
    {
        if (t < 0 || t >= 1) return;
        float fade = 1 - Ease((t - .35f) / .65f);
        for (int i = 0; i < count; i++)
        {
            float k = Noise(seed + 19 * i);
            float a = i * 2.39996f + k * .7f;
            Vector2 ray = new(MathF.Cos(a), MathF.Sin(a));
            Vector2 p = c + radius * (ray * ((.41f + k * .78f) * Rise(t) + .11f) +
                Vector2.UnitY * (.61f * t * t - .29f * t));
            float length = radius * (.028f + .073f * k);
            float spin = a + t * (k - .5f) * 14;
            Vector2 d = new Vector2(MathF.Cos(spin), MathF.Sin(spin)) * length;
            if (i % 3 == 0) Streak(p - ray * length * 2, p, Silver, 3, fade);
            else Ice(p - d, p + d, 3 + length * .47f, i % 2 == 0 ? Cobalt : Frostbite, fade, k);
            if (i % 8 == 2) Flash(p, new(30, 21), Silver, fade * .66f, spin);
        }
    }

    private static void GhostSword(Vector2 guard, Vector2 dir, float opacity, float phase)
    {
        Vector2 n = Perp(dir);
        Vector2 butt = guard - dir * 32, tip = guard + dir * 121;
        Beam(butt, guard, Cobalt, 9, opacity);
        Ice(butt + dir * 6, butt - dir * 13, 10, Frostbite, opacity, .7f);
        Glow(guard + dir * 47, new(175, 55), Glacier, opacity * .39f, Angle(dir));
        Ice(guard - dir * 4, tip, 24, Cobalt, opacity, .22f);
        Ice(guard, tip, 10, Frostbite, opacity * .8f, .83f);
        for (int sign = -1; sign <= 1; sign += 2)
        {
            Vector2 wing = guard + n * (30 * sign) - dir * 9;
            Ice(guard - n * (sign * 7), wing, 12, Glacier, opacity, .62f);
            Ice(guard, guard + n * (sign * 13) + dir * 28, 8, Silver, opacity, .41f);
            Streak(tip, guard + n * (sign * 12) + dir * 27, Silver, 2.6f, opacity);
        }
        Flash(guard, new(49, 30), Silver, opacity, Angle(dir));
        Span<Vector2> trail = stackalloc Vector2[16];
        for (int i = 0; i < trail.Length; i++)
        {
            float u = i / 15f;
            trail[i] = butt - dir * (64 * u) + n * (MathF.Sin(u * 6 + phase) * 12 * u);
        }
        Silk(trail, 14, Glacier, opacity * .84f, phase);
    }

    internal static void Phantom(Vector2 c, Vector2 axis, int age, int seed)
    {
        Vector2 down = Down(axis);
        float fly = Ease((age - 7) / 14f);
        float visible = Rise(age / 8f) * (1 - Ease((age - 15) / 11f));
        float cut = Rise((age - 10) / 6f) * (1 - Ease((age - 15) / 20f));
        Mist(c, new(247, 158), age / 42f, Shadow, visible * .62f);
        for (int side = -1; side <= 1; side += 2)
        {
            Vector2 dir = axis * (.8f * side) + down * .6f;
            Vector2 guard = c + dir * (-149 + fly * 216);
            Vector2 normal = Perp(dir);
            Vector2 edge = c + dir * (149 * Rise((age - 10) / 7f));
            Streak(c - dir * 150, edge, Cobalt, 29, cut * .81f);
            Streak(c - dir * 145 + normal * 8, edge + normal * 5, Frostbite, 4, cut);
            Beam(c - dir * 116, edge, Silver, 6, cut * .78f);
            if (visible > .01f) GhostSword(guard, dir, visible * .9f, side * age * .28f);
        }
        Flash(c, new(157, 112), Silver, Sat(1 - Math.Abs(age - 13) / 6f), Angle(axis));
        Shatter(c, (age - 13) / 29f, seed, 105, 24);
    }

    internal static void Winter(Vector2 c, Vector2 axis, int age, int seed)
    {
        float t = Sat((age - 21) / 31f);
        float frost = Rise(age / 15f) * (1 - t);
        float split = Rise((age - 21) / 16f);
        float face = axis.X < 0 ? -1 : 1;
        Vector2 slash = new(.8f * face, .6f);
        Vector2 foot = c + Vector2.UnitY * 52;
        Mist(foot, new(283, 107), age / 52f, Cobalt, frost * .69f);
        Frost(c, new(247, 228), t, Glacier, frost * .45f);
        // Draw the flanking crystals first. The core grows last, then shears away along the cut.
        for (int i = 8; i >= 0; i--)
        {
            float k = Noise(seed + 17 * i);
            float x = (i % 2 == 0 ? 1 : -1) * ((i + 1) / 2) * .25f;
            float growth = Rise((age - (8 - i) * .91f) / 13f);
            if (growth <= 0 || split >= 1) continue;
            Vector2 start = foot + new Vector2(52 * x, -8 * k);
            Vector2 extent = new Vector2(x * 61 + 12 * (k - .5f), -153 + Math.Abs(x) * 85 + 18 * k) * growth;
            Vector2 shear = (slash * (k - .3f) - Vector2.UnitY * .55f) * (96 * split);
            float width = (49 - Math.Abs(x) * 27) * growth;
            Color color = i % 2 == 0 ? Glacier : Cobalt;
            float opacity = 1 - split * split;
            Ice(start, start + extent * (1 - split * .56f), width, color, opacity, k);
            Ice(start + extent * .25f + shear, start + extent + shear, width * .58f, color, opacity * .85f, 1 - k);
            Flash(start + extent + shear, new(35, 36), Silver, growth * opacity * .6f, x);
        }
        float cut = Rise((age - 18) / 5f) * (1 - Rise(t));
        Vector2 front = c + slash * (Rise((age - 18) / 6f) * 316 - 154);
        Beam(c - slash * 152, front, Frostbite, 19, cut * .85f);
        Streak(c - slash * 176, front, Silver, 5, cut);
        Flash(c, new(272, 63), Silver, Sat(1 - Math.Abs(age - 21) / 7f), Angle(slash));
        Shatter(c, (age - 21) / 31f, seed, 122, 42);
    }

    // The pole, hooked cutting edge and wake all sample the same moving grip.
    private readonly struct Scythe
    {
        public readonly Vector2 Grip, Pole, Hook;

        public Scythe(Vector2 c, Vector2 axis, int stroke, float frame)
        {
            Vector2 down = Down(axis);
            float progress = stroke == 2 ? Ease((frame + 12) / 26f) : Ease((frame + 9) / 18f);
            float wind = .38f * Sat((-frame - 9) / 8f);
            float angle = stroke switch
            {
                0 => -2.83f + 3.97f * progress + wind,
                1 => 2.53f - 4.92f * progress - wind,
                _ => -5.73f + 7.62f * progress + wind
            };
            Vector2 sweep = axis * MathF.Cos(angle) + down * MathF.Sin(angle);
            Vector2 cross = down * MathF.Cos(angle) - axis * MathF.Sin(angle);
            float size = stroke == 2 ? 1.17f : 1;
            Grip = c - axis * (67 - 62 * progress) + down * (stroke == 1 ? 18 - 49 * progress : -23 + 36 * progress);
            Pole = sweep * size;
            Hook = cross * (stroke == 1 ? -size : size);
        }

        public Vector2 At(float x, float y) => Grip + Pole * x + Hook * y;

        // Quadratic swept blade with a recurved tip.
        public Vector2 Edge(float u) => At(125 + 62 * u - 212 * u * u, 270 * u - 127 * u * u);
    }

    private static void DrawScythe(Scythe s, float alpha)
    {
        Vector2 heel = s.At(-90, 0), socket = s.At(125, 0);
        float angle = Angle(s.Pole);
        Beam(heel, socket, Shadow, 18, alpha);
        Beam(heel + s.Hook * 2, socket + s.Hook * 2, Frostbite, 5, alpha * .68f);
        Ice(s.At(-62, 0), s.At(-111, 0), 16, Glacier, alpha, .37f);
        Ice(s.At(61, 0), s.At(161, -9), 24, Cobalt, alpha, .67f);
        for (int i = 0; i < 4; i++)
        {
            Ice(s.At(125 - i * 8, 4), s.At(164 - 20 * i, -39 - i * 3), 16 - 2 * i,
                i % 2 == 0 ? Frostbite : Glacier, alpha, .21f * i);
            Ice(s.At(21 - i * 9, 0), s.At(-3 - i * 13, -25 + i * 2), 13, Glacier, alpha, .42f);
        }
        // Overlapping crystal facets fill the blade. Both cutting edges taper to a single point.
        Span<Vector2> inner = stackalloc Vector2[25];
        Span<Vector2> outer = stackalloc Vector2[25];
        for (int i = 0; i < inner.Length; i++)
        {
            float u = i / 24f;
            Vector2 center = s.Edge(u);
            Vector2 normal = (s.Pole * (270 - 254 * u) + s.Hook * (424 * u - 62)) / 289f;
            float half = (1 - u) * (13 + 29 * u);
            outer[i] = center + normal * half;
            inner[i] = center - normal * half;
            if (i % 2 == 0 && i < 24)
                Ice(s.Edge(Math.Max(0, u - .054f)), s.Edge(Math.Min(1, u + .19f)), 2.63f * half,
                    i % 4 == 0 ? Cobalt : Glacier, alpha, .22f + u * .45f);
        }
        Silk(outer, 16, Glacier, alpha, .51f);
        Silk(inner, 7, Silver, alpha, .38f);
        Flash(socket, new(83, 51), Silver, alpha, angle);
        Flash(inner[^1], new(59, 26), Frostbite, alpha * .89f, angle);
    }

    private static void Stroke(Vector2 c, Vector2 axis, int index, int delta, int seed)
    {
        bool last = index == 2;
        float alpha = Rise((delta + (last ? 21 : 15)) / 9f) *
            (1 - Ease((delta - (last ? 11 : 6)) / (last ? 13f : 8f)));
        if (alpha <= .002f) return;
        Scythe pose = new(c, axis, index, delta);
        float motion = Rise((delta + (last ? 12 : 9)) / 8f);
        float fade = motion * alpha;
        Span<Vector2> wake = stackalloc Vector2[43];
        Span<Vector2> rim = stackalloc Vector2[43];
        Span<Vector2> streamer = stackalloc Vector2[43];
        for (int i = 0; i < wake.Length; i++)
        {
            float u = i / 42f;
            Scythe old = new(c, axis, index, delta - u * (last ? 20 : 12));
            Vector2 offset = old.Edge(.46f) - old.Grip;
            wake[i] = old.Grip + offset * (1 - .13f * u);
            rim[i] = old.Grip + offset * (1.12f - .08f * u);
            streamer[i] = old.Grip + offset * (.79f + .05f * MathF.Sin(10 * u));
            if (i % 4 == 2 && fade > .08f)
                Ice(rim[i], rim[i] + offset * (.05f + .19f * Noise(seed + i)), 8, Glacier, fade * (1 - u), u);
        }
        Silk(wake, last ? 96 : 59, Cobalt, fade * .78f, .27f);
        Silk(rim, last ? 14 : 9, Frostbite, fade * .93f, .61f);
        Silk(streamer, 6, Glacier, fade * .79f, .85f);
        DrawScythe(pose, alpha);
        float strike = Sat(1 - Math.Abs(delta) / 6f);
        Flash(c, new Vector2(last ? 355 : 247, 62), Silver, strike * .8f, Angle(pose.Hook));
        Shatter(c, delta / (last ? 27f : 20f), seed + index, last ? 185 : 128, last ? 47 : 21);
    }

    private static void IceWave(Vector2 c, int age, int seed)
    {
        if (age < 0 || age >= 28) return;
        Vector2 floor = c + Vector2.UnitY * 68;
        float spread = Rise(age / 17f);
        float falloff = 1 - Ease((age - 14) / 14f);
        Mist(floor, new(536 * spread, 151), age / 28f, Glacier, falloff * .63f);
        for (int side = -1; side <= 1; side += 2)
        {
            for (int i = 0; i < 10; i++)
            {
                float k = Noise(23 * i + seed + side);
                float f = age - i * 1.12f;
                float fade = Rise(f / 6f) * (1 - Ease((f - 5) / 12f));
                if (fade <= .01f) continue;
                Vector2 foot = floor + new Vector2(side * (10 + 19 * i), 15 * k - i * i * .44f);
                Vector2 spike = new Vector2(side * (16 + k * 23), -25 - k * 37 - i * 4) * Rise(f / 6f);
                Ice(foot, foot + spike, 18 + k * 13, i % 2 == 1 ? Glacier : Cobalt, fade, k);
                Flash(foot + spike, new(36, 26), Silver, fade * .47f);
            }
        }
    }

    internal static void Requiem(Vector2 c, Vector2 axis, int age, int seed)
    {
        float veil = Rise(age / 17f) * Sat((114 - age) / 21f);
        Mist(c, new(517, 351), age / 114f, Shadow, .69f * veil);
        Glow(c, new(423, 291), Cobalt, .24f * veil);
        for (int i = 0; i < 14; i++)
        {
            float k = Noise(seed + i * 103);
            float u = (age / 64f + k) % 1;
            float x = (i - 6.5f) * 33 + MathF.Sin(7 * u) * 16;
            Vector2 p = c + new Vector2(x, 119 - u * 261);
            Ice(p, p + new Vector2(-3, -8 - k * 12), 4 + k * 5, Glacier,
                .78f * veil * MathF.Sin(MathHelper.Pi * u), k);
        }
        IceWave(c, age - 86, seed);
        Stroke(c, axis, 0, age - 21, seed);
        Stroke(c, axis, 1, age - 50, seed);
        Stroke(c, axis, 2, age - 86, seed);
    }
}
