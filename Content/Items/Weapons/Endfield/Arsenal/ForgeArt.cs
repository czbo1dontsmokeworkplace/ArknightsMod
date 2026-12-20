using System;
using Microsoft.Xna.Framework;
using static ArknightsMod.Content.Items.Weapons.Endfield.EndfieldFx;

namespace ArknightsMod.Content.Items.Weapons.Endfield.Arsenal;

internal static class ForgeArt
{
    private static readonly Color Soot = new(68, 19, 29), Coal = new(139, 21, 20), Fire = new(249, 51, 9);
    private static readonly Color Copper = new(255, 126, 16), Sun = new(255, 219, 102), Ivory = new(255, 245, 194);
    private static float Sat(float value) => Math.Clamp(value, 0f, 1f);
    private static float Out(float t) => 1 - MathF.Pow(1 - Sat(t), 3);
    private static float Noise(int seed) => MathF.Abs(MathF.Sin(seed * 3.91f + 6.12f) * 1427.47f) % 1;
    private static Vector2 Unit(float a) => new(MathF.Cos(a), MathF.Sin(a));
    private static Vector2 Normal(Vector2 d) => new(-d.Y, d.X);
    private static float Angle(Vector2 v) => MathF.Atan2(v.Y, v.X);

    // Keep trajectories stable as the camera moves. The cinders slow down and turn upwards in hot air.
    private static void Cinders(Vector2 c, int seed, int count, Vector2 spread, float t, float lift)
    {
        if (t < 0 || t >= 1) return;
        for (int i = 0; i < count; i++)
        {
            float k = Noise(seed + 17 * i);
            float u = Sat(t * (.84f + .61f * k));
            Vector2 speed = Unit(i * 2.4f + seed) * spread * (.49f + .59f * k);
            Vector2 p = c + speed * Out(u) - Vector2.UnitY * (u * u * lift * (.37f + k));
            Vector2 trail = speed * ((1 - u) * (.09f + .19f * k)) - Vector2.UnitY * (u * 9);
            Streak(p - trail, p, i % 4 == 0 ? Sun : Copper, 3 + 4 * k, .9f * (1 - u) * (1 - t * t));
        }
    }

    internal static void Furnace(Vector2 c, Vector2 axis, int age, int seed, bool full)
    {
        float mirror = axis.X < 0 ? -1 : 1;
        float r = full ? 140 : 88;
        Span<Vector2> path = stackalloc Vector2[15];
        // Each volley makes a pair of curved incisions, with the second crossing the first.
        for (int wave = 0; wave < 2; wave++)
        {
            int d = age - (wave == 0 ? 5 : 13);
            if (d < -6 || d > 18) continue;
            float lit = Sat((d + 7) / 3f) * Sat((10 - d) / 7f);
            for (int i = 0; i < 2 && lit > 0; i++)
            {
                float sign = i == 0 ? 1 : -1;
                Vector2 ray = Unit(Angle(axis) + mirror * ((wave == 0 ? -.62f : .76f) + .19f * sign)) * sign;
                for (int j = 0; j < path.Length; j++)
                {
                    float u = Math.Clamp(d * .2f - j * .112f, -1.25f, 1.07f);
                    path[j] = c + (ray * u + Normal(ray) * (.41f * mirror * u * u)) * r;
                }
                Silk(path, 33, Fire, lit * .71f, wave + i * .3f);
                Silk(path, 6, Sun, lit, i);
                Vector2 dir = ray + Normal(ray) * (.67f * mirror * Math.Clamp(d * .2f, -1, 1));
                Vector2 front = path[0] + dir * 17;
                // Faceted fragments of incandescent metal.
                Ice(path[0] - dir * 25, front, 15, Fire, lit, .7f);
                Ice(path[0] - dir * 17, front, 6, Sun, lit, .3f);
                Flash(front, new(45, 24), Copper, .67f * lit, Angle(dir));
            }
            if (d < 0) continue;
            float t = d / 18f;
            Plasma(c, new Vector2(2.24f * r), t, Fire, .74f * (1 - t));
            Flash(c, new Vector2(2.65f, .73f) * r, Sun, .75f * (1 - Out(d / 9f)), Angle(axis) + (wave - .5f) * mirror);
            Cinders(c, seed + wave, 16, new Vector2(r), t, 24);
        }
        if (!full && age < 40)
        {
            float smoke = Sat((age - 10) / 7f) * Sat((40 - age) / 19f);
            Mist(c - Vector2.UnitY * age, new(165, 123), age / 40f, Soot, .7f * smoke);
        }
        if (!full || age < 14) return;
        int delta = age - 22;
        float fuse = Sat((delta + 8) / 8f);
        if (delta < 0)
        {
            for (int i = 0; i < 8; i++)
            {
                Vector2 ray = Unit(i * 2.4f + fuse * 1.5f);
                Vector2 p = c + ray * (r * (1 - fuse));
                Streak(p + ray * 57, p, Copper, 9, fuse);
            }
            Glow(c, new Vector2(182 * fuse), Fire, .74f * fuse);
            return;
        }
        float after = Sat(delta / 30f), power = 1 - after;
        Plasma(c, new Vector2(3.15f * r), after, Fire, power * .85f);
        Mist(c - Vector2.UnitY * (56 * after), new(375, 294), after, Soot, power * .98f);
        Flash(c, new(441, 181), Sun, .51f * (1 - Out(delta / 15f)), Angle(axis));
        for (int i = 0; i < 11; i++)
        {
            float k = Noise(seed + i);
            Vector2 dir = Unit(seed + i * 2.4f);
            Vector2 p = c + dir * (r * (.59f + .64f * k) * Out((delta + 2) / 15f));
            Vector2 inner = Vector2.Lerp(c, p, .27f + .73f * after);
            Streak(p, inner, i % 3 == 0 ? Copper : Fire, 23 + 38 * k, power * .64f);
            Plasma(p, new Vector2(146, 59), after, i % 2 == 0 ? Fire : Coal, power * .61f, Angle(dir));
        }
        Cinders(c, seed, 37, new(201, 147), after, 84);
    }

    internal static void Boil(Vector2 c, Vector2 axis, int age, int seed)
    {
        int d = age - 5;
        float open = Out(age / 9f), t = Sat(d / 35f), power = 1 - t;
        Vector2 foot = c + Vector2.UnitY * 36;
        Glow(foot, new(231, 55), Fire, open * power);
        // Uneven fissures run along the floor before the vent opens.
        Span<Vector2> path = stackalloc Vector2[15];
        for (int side = -1; side <= 1; side += 2)
        {
            Vector2 last = foot;
            for (int i = 1; i <= 7; i++)
            {
                float k = Noise(seed + side * 83 + i);
                Vector2 p = foot + new Vector2(side * i * 13, (k - .5f) * 19) * open;
                Beam(last, p, Copper, 6 - i * .58f, power * open);
                if (i % 2 == 0) Streak(p + new Vector2(side * 19, 18 * (k - .5f)), p, Fire, 4, open * power);
                last = p;
            }
        }
        if (d < 0) return;
        float surge = Out((d + 2) / 9f);
        Vector2 top = foot - Vector2.UnitY * (surge * (162 + 29 * t));
        Vector2 basePoint = Vector2.Lerp(foot, top, t * t);
        Mist(foot, new(281, 72), t, Soot, power);
        Mist(top, new(147, 105), t, Coal, power * .62f);
        Plasma(foot - Vector2.UnitY * 42, new(183, 208), t, Fire, power * .69f);
        Streak(top - Vector2.UnitY * 23, basePoint, Fire, 96, power * .91f);
        Streak(top, basePoint, Copper, 55, power * .68f);
        for (int i = 0; i < 5; i++)
        {
            float phase = i * 2.4f - d * .3f;
            for (int j = 0; j < path.Length; j++)
            {
                float u = j / 14f;
                float x = (8 + 21 * u) * MathF.Sin(phase + u * 5) + 5 * MathF.Sin(u * 11 - d * .37f);
                path[j] = Vector2.Lerp(basePoint, top, u * (.73f + .35f * Noise(seed + i))) + Vector2.UnitX * x;
            }
            Silk(path, i == 2 ? 12 : 38, i == 2 ? Sun : Fire, power * .71f, phase);
        }
        Flash(foot, new(224, 81), Sun, .82f * (1 - Out(d / 16f)));
        Cinders(foot - Vector2.UnitY * 51, seed, 25, new(96, 61), t, 116);
    }

    internal static void Halo(Vector2 root, Vector2 axis, int age, int seed)
    {
        float grow = Out(age / 19f), kick = 1 - Sat(Math.Abs(age - 22) / 10f);
        float fade = grow * Sat((900 - age) / 24f);
        float lit = fade * (.83f + .17f * kick + .08f * MathF.Sin(age * .126f));
        float radius = grow * (39 + 15 * kick);
        Vector2 c = root + new Vector2(axis.X < 0 ? 11 : -11, -18 + 2 * MathF.Sin(age * .055f));
        Glow(c, new Vector2(136), Coal, lit * .47f);
        Span<Vector2> path = stackalloc Vector2[33];
        for (int i = 0; i < 2; i++)
        {
            float a = age * .021f + i * MathHelper.Pi;
            for (int j = 0; j < path.Length; j++)
            {
                float u = a + j * .103f;
                path[j] = c + Unit(u) * (radius + .65f * MathF.Sin(u * 7 - age * .16f));
            }
            Silk(path, 19, Fire, lit * .83f, a);
            Silk(path, 6, Copper, lit, a);
        }
        for (int i = 0; i < 19; i++)
        {
            float k = Noise(seed + i);
            float t = (age * .041f + i * .413f) % 1;
            Vector2 ray = Unit(i * 2.4f - age * .008f);
            Vector2 p = c + ray * radius;
            Vector2 drift = ray * (5 + k * 9) - Vector2.UnitY * (11 + k * 9);
            Streak(p + drift * t, p + Normal(ray) * 4, Fire, 6 + 8 * k, lit * (1 - t));
        }
        if (age < 22 || age > 57) return;
        float after = (age - 22) / 35f;
        Flash(root, new(511, 161), Sun, .72f * (1 - Out(after * 2.8f)));
        Plasma(root, new(487, 467), after, Fire, .89f * (1 - after));
        Cinders(root, seed, 48, new(213, 179), after, 48);
    }

    internal static float SwordAngle(Vector2 axis, int beat) =>
        Angle(axis) + (axis.X < 0 ? -1 : 1) * (beat switch { 0 => -.69f, 1 => .59f, 2 => 1.15f, _ => -.06f });

    // Travel past the target instead of pivoting at the player's wrist. At frame 8 the blade crosses root.
    internal static void DemonSword(Vector2 root, Vector2 axis, int age, int beat)
    {
        float mirror = axis.X < 0 ? -1 : 1;
        bool end = beat == 3;
        float scale = end ? 1.23f : 1;
        float lit = Out(age / 6f) * Sat((22 - age) / 9f);
        float swing = MathHelper.SmoothStep(-1, 1, Sat((age - 2) / 12f));
        float angle = SwordAngle(axis, beat);
        Vector2 travel = Unit(angle);
        Vector2 blade = Unit(angle + mirror * (beat == 1 ? -.34f : .34f) * swing);
        Vector2 edge = Normal(blade);
        Vector2 center = root + travel * (swing * 76 * scale);
        Vector2 tip = center + blade * (79 * scale), guard = center - blade * (54 * scale);
        Vector2 pommel = guard - blade * (37 * scale);
        if (age > 4)
        {
            float flare = lit * Sat((age - 4) * .25f) * Sat((19 - age) * .14f);
            Vector2 span = travel * (134 * scale);
            Streak(root - span, tip, Fire, 46 * scale, flare * .52f);
            Flash(root, new Vector2(374, 51) * scale, Sun, flare * .58f, angle);
            if (age >= 8) Cinders(root, beat, end ? 22 : 12, new Vector2(139, 98) * scale, (age - 8) / 14f, 19);
        }
        Glow(center, new Vector2(293, 98) * scale, Fire, .42f * lit, Angle(blade));
        // The dark red ridge and swept crossguard stay solid as the fire streams off their edges.
        Ice(guard - blade * 17, tip, 30 * scale, Coal, lit, .51f);
        Ice(guard - blade * 9, tip, 13 * scale, Copper, lit, .31f);
        Beam(pommel, guard, Copper, 10 * scale, lit * .8f);
        Ice(pommel - blade * 9, pommel + blade * 12, 12 * scale, Fire, lit, .72f);
        Span<Vector2> path = stackalloc Vector2[17];
        for (int sign = -1; sign <= 1; sign += 2)
        {
            Vector2 elbow = guard + (edge * (17 * sign) - blade * 7) * scale;
            Vector2 horn = guard + (edge * (32 * sign) + blade * 18) * scale;
            Ice(guard - edge * (4 * sign), elbow, 14 * scale, Copper, lit, .5f);
            Ice(elbow - edge * (4 * sign), horn, 11 * scale, Fire, lit, .4f);
            for (int j = 0; j < path.Length; j++)
            {
                float u = j / 16f;
                float wave = MathF.Sin(u * 11 + age * .45f + sign);
                path[j] = Vector2.Lerp(tip, guard, u) + edge * (sign * u * (23 + 11 * wave) * scale);
            }
            Silk(path, 24 * scale, Fire, lit * .75f, age * .05f);
            Silk(path, 5, Copper, lit * .81f, sign * .4f);
            for (int i = 0; i < 5; i++)
            {
                float t = (age * .09f + i * .323f + (sign + 1) * .21f) % 1;
                Vector2 p = Vector2.Lerp(tip, guard, t);
                Vector2 tail = p - blade * (17 + 26 * t) + edge * (sign * (7 + 23 * t));
                Streak(tail, p, i % 2 == 0 ? Fire : Copper, 19, lit * .68f * (1 - t));
            }
        }
        Flash(guard, new(61, 38), Sun, .6f * lit, Angle(blade));
        Flash(tip, new(59, 23), Ivory, .63f * lit, Angle(blade));
    }
}
