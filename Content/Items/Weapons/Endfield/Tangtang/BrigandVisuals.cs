using System;
using Microsoft.Xna.Framework;
using static ArknightsMod.Content.Items.Weapons.Endfield.EndfieldFx;

namespace ArknightsMod.Content.Items.Weapons.Endfield.Tangtang;

internal static class BrigandVisuals
{
    internal static readonly Color Jade = new(60, 248, 203);
    private static readonly Color Deep = new(9, 108, 165);
    private static readonly Color Ink = new(5, 31, 53);
    private static readonly Color Foam = new(213, 255, 238);
    private static readonly Color Sun = new(255, 169, 48);
    private static readonly Color Pearl = new(255, 238, 162);
    private static float Sat(float t) => Math.Clamp(t, 0, 1);
    private static float Rise(float t) => 1 - MathF.Pow(1 - Sat(t), 3);
    private static Vector2 Unit(float a) => new(MathF.Cos(a), MathF.Sin(a));

    private static void Curl(Vector2 center, Vector2 radii, float start, float sweep, float width,
        Color color, float opacity, float tilt = 0)
    {
        if (opacity < .01f) return;
        Span<Vector2> points = stackalloc Vector2[27];
        Vector2 axis = Unit(tilt), up = new(-axis.Y, axis.X);
        for (int i = 0; i < points.Length; i++)
        {
            Vector2 p = radii * Unit(start + i * sweep / (points.Length - 1));
            points[i] = center + axis * p.X + up * p.Y;
        }
        Silk(points, width, color, opacity, start);
    }

    internal static void Round(Vector2 center, Vector2 direction, float length, int beat, int age)
    {
        float w = beat switch { 4 => 1.55f, 5 => 1.8f, _ => 1 + beat * .075f };
        float turn = MathF.Atan2(direction.Y, direction.X);
        Vector2 perp = new(-direction.Y, direction.X);
        Vector2 tip = center + direction * (13 * w);
        Streak(center - direction * length, tip, Deep, 32 * w, .92f);
        Streak(center - direction * (.74f * length), tip, Jade, 12 * w, .8f);
        Span<Vector2> path = stackalloc Vector2[19];
        for (int i = 0; i <= (beat >= 2 ? 1 : 0); i++)
        {
            for (int j = 0; j < path.Length; j++)
            {
                float u = j / (float)(path.Length - 1);
                float phase = 11 * u + age * .28f + MathHelper.Pi * i;
                path[j] = center - direction * (length * u) + perp * MathF.Sin(phase) * (2 + 13 * u) * w;
            }
            Silk(path, 6 * w, i == 1 && beat >= 4 ? Sun : Jade, .9f, age * .03f);
        }
        Ice(center - direction * (20 * w), tip, 10 * w, beat == 4 ? Pearl : Foam, .94f, .34f);
        Flash(center, new Vector2(51, 28) * w, Foam, .9f, turn);
        if (beat >= 4) Curl(center - direction * 16, new Vector2(5, 16), age * .22f, 5, 6, Sun, .93f, turn);
        if (age < 10)
        {
            Vector2 at = center - direction * length;
            float fade = 1 - age * .1f;
            Flash(at, new Vector2(80, 46) * w, Pearl, fade, turn);
            Curl(at, new Vector2(4 + age * .6f, 10 + age), age, 5, 8, Jade, fade, turn);
        }
    }

    internal static void Vortex(Vector2 center, int age, int left, int seed)
    {
        float fade = Rise(age / 18f) * Sat(left / 30f);
        float spin = age * .061f + seed;
        Mist(center, new Vector2(160, 53), .3f, Deep, .75f * fade);
        Glow(center, new Vector2(194, 62), Jade, .63f * fade);
        for (int i = 0; i < 5; i++)
        {
            float a = spin * (1 + .14f * i) + i * 2.4f;
            Vector2 r = new(58 - i * 9, 16 - i * 2);
            Curl(center, r, a, 4.4f, 9 - i, i == 3 ? Pearl : Jade, .9f * fade);
            Flash(center + r * Unit(a), new(17, 10), Foam, fade);
        }
    }

    internal static void Spout(Vector2 center, int age, int seed)
    {
        float open = Rise(age / 17f);
        float fade = open * Sat((74 - age) / 20f);
        float spin = age * .29f + seed;
        float height = 148 * open + 20 * (1 - fade);
        Vector2 top = center + new Vector2(MathF.Sin(spin * .5f) * 8, -height);
        Mist(center, new(181, 61), age / 74f, Deep, fade);
        Mist(top, new(190, 70), age / 74f, Jade, .44f * fade);
        Glow((center + top) * .5f, new(139, 276), Jade, .52f * fade);
        Beam(center, top, Deep, 49, .56f * fade);
        Span<Vector2> path = stackalloc Vector2[48];
        for (int i = 0; i < 5; i++)
        {
            float phase = spin + i * 1.2566f;
            for (int j = 0; j < path.Length; j++)
            {
                float t = j / (float)(path.Length - 1);
                float radius = 16 + 44 * t * t;
                Vector2 offset = Unit(phase - t * 11.7f) * new Vector2(radius, .31f * radius);
                path[j] = Vector2.Lerp(center, top, t) + offset;
            }
            Silk(path, i % 2 == 0 ? 30 : 11, i % 2 == 0 ? Deep : Jade, fade * .82f, phase);
            Silk(path, i == 2 ? 5 : 2.5f, i == 2 ? Pearl : Foam, fade * .71f, phase);
            Curl(center, new Vector2(47 + 5 * i, 14 + i * 2), phase, 3.1f, 11, Jade, fade * .67f);
            Curl(top, new Vector2(60 + 4 * i, 18 + i), phase, 3.5f, 14, i == 3 ? Pearl : Jade, fade * .74f);
        }
        for (int i = 0; i < 19; i++)
        {
            float t = (age * .025f + i * .37f) % 1;
            float angle = spin * .66f + i * 2.39f;
            Vector2 drop = Vector2.Lerp(center, top, t) + Unit(angle) * new Vector2(35 + 45 * t, 14);
            Streak(drop + new Vector2(MathF.Sin(angle) * 12, 13), drop, i % 5 == 0 ? Sun : Foam, 4, fade);
        }
        Flash(center, new(155, 77), Foam, fade * (.36f + .23f * MathF.Cos((age - 8) * .45f)));
    }

    private static void Eye(Vector2 center, int age, float lit)
    {
        float open = Rise((age - 5) / 26f) * (1 - Sat((age - 73) / 14f));
        float spin = age * .033f;
        float size = 103 * Rise(age / 16f);
        Vector2 eye = center - Vector2.UnitY * (91 + MathF.Sin(spin * 2) * 4);
        Mist(eye, new(306, 155 * open), .2f, Ink, .91f * lit);
        Glow(eye, new(325, 230), Deep, .49f * lit);
        Span<Vector2> arc = stackalloc Vector2[31];
        for (int sign = -1; sign <= 1; sign += 2)
        {
            for (int j = 0; j < arc.Length; j++)
            {
                float t = j / (float)(arc.Length - 1);
                float h = MathF.Sin(t * MathHelper.Pi);
                arc[j] = eye + new Vector2((2 * t - 1) * size, sign * 42 * open * h);
            }
            Silk(arc, 19, Deep, lit, spin);
            Silk(arc, 7, Jade, lit, spin);
            Silk(arc, 3, Foam, lit, spin);
            Vector2 corner = eye + Vector2.UnitX * (sign * size);
            Streak(corner + new Vector2(43 * sign, -26), corner, Sun, 9, lit);
            Flash(corner, new(43, 22), Pearl, lit);
            Curl(eye, new(127, 68), sign > 0 ? .41f : 3.55f, 2.31f, 5, Jade, .85f * lit);
            Curl(eye, new(134, 74), sign > 0 ? .71f : 3.85f, 1.7f, 2.8f, Sun, lit);
        }
        if (open <= .02f) return;
        for (int i = 0; i < 3; i++)
        {
            float a = spin + i * 2.0944f;
            Curl(eye, new(34, 34 * open), a, 2.9f, 10, Sun, lit);
            Curl(eye, new(25, 28 * open), -a, -2.9f, 4, Pearl, lit);
            Curl(eye, new(8, 20 * open), a, 2.9f, 4, Jade, lit);
        }
        for (int i = 0; i < 32; i++)
        {
            Vector2 d = Unit(i * MathHelper.TwoPi / 32 - spin) * new Vector2(1, open);
            Streak(eye + d * 24, eye + d * 31, i % 4 == 0 ? Pearl : Sun, 3, .84f * lit);
        }
        Flash(eye + new Vector2(10, -12 * open), new(28, 34), Pearl, lit);
        Flash(eye + new Vector2(-16, 13 * open), new(10, 12), Jade, lit);
    }

    private static void Crest(Vector2 center, int side, int age, float lit)
    {
        // Lift a concave water sheet, then fold its lip over the eye and strike the target.
        float lift = Rise((age - 51) / 31f);
        float fall = MathF.Pow(Sat((age - 78) / 18f), 2);
        float head = lift * (1 - fall);
        Span<Vector2> path = stackalloc Vector2[32];
        for (int k = 0; k < 5; k++)
        {
            float lane = k * .25f;
            for (int j = 0; j < path.Length; j++)
            {
                float u = j / (float)(path.Length - 1);
                float turn = u * 4.65f;
                float x = 150 + 60 * MathF.Sin(turn) - 45 * u + lane * (12 + 19 * u);
                float y = (1 - MathF.Cos(turn)) * (108 - 19 * lane) + u * 28;
                path[path.Length - 1 - j] = center + new Vector2(side * x * (1 - fall * u), -head * y);
            }
            Silk(path, k == 0 ? 69 : 30, k == 0 ? Deep : Jade, lit * .57f, lane + .01f * age);
            Silk(path, 5, k == 2 ? Pearl : Foam, lit * .9f, lane);
            Flash(path[0], new(31, 26), Foam, lit);
        }
    }

    internal static void Flood(Vector2 center, int age, int seed)
    {
        float spin = age * .024f;
        float reveal = Rise(age / 23f);
        float lit = reveal * (1 - Sat((age - 81) / 15f));
        float radius = BrigandFlood.Radius * reveal;
        if (lit > 0)
        {
            Mist(center, new(600, 178), .18f, Ink, .75f * lit);
            Glow(center, new(568, 142), Deep, lit);
            for (int i = 0; i < 4; i++)
            {
                float start = spin + i * MathHelper.PiOver2;
                Curl(center, new(radius, radius * .34f), start, 2.12f, 13, Jade, lit);
                Curl(center, new(.90f * radius, radius * .29f), -start, -2.5f, 4, Sun, lit);
                Curl(center, new(.68f * radius, radius * .22f), start * 2, 3f, 8, Deep, lit);
            }
            for (int i = 0; i < 24; i++)
            {
                Vector2 d = Unit(i * MathHelper.TwoPi / 24 - MathHelper.PiOver2) * new Vector2(1, .34f);
                Vector2 at = center + d * radius;
                bool pending = age < (i + 1) * 4;
                Streak(at - 6 * d, at + d * (i % 3 == 0 ? 22 : 13), pending ? Pearl : Deep, 5, lit);
                if (pending && i % 3 == 0) Flash(at, new(22, 27), Pearl, lit);
                float u = (age * .011f + i * .374f) % 1;
                Vector2 droplet = at - Vector2.UnitY * (172 * u);
                Streak(droplet + Vector2.UnitY * 27, droplet, Jade, 4, .83f * lit * MathF.Sin(MathHelper.Pi * u));
            }
            Eye(center, age, lit);
            if (age > 51)
            {
                float wave = Sat((age - 51) / 21f);
                Crest(center, -1, age, wave);
                Crest(center, 1, age, wave);
            }
        }
        if (age < 79) return;
        int after = age - BrigandFlood.Impact;
        float descent = MathF.Pow(Sat((age - 79) / 17f), 2.6f);
        float tail = 1 - Sat(after / 43f);
        Vector2 tip = center - Vector2.UnitY * (252 * (1 - descent));
        for (int i = -3; i <= 3; i++)
        {
            Vector2 a = center + new Vector2(i * 43, -305);
            Vector2 b = tip + Vector2.UnitX * (i * 24);
            Streak(a, b, i % 2 == 0 ? Jade : Deep, 64, .72f * descent * tail);
        }
        if (after < 0) return;
        float t = Sat(after / 44f);
        float blast = 1 - Sat(after / 17f);
        Flash(center, new(689, 252), Foam, blast);
        Plasma(center, new(591, 391), t, Jade, .69f * tail);
        Mist(center, new(635, 147), t, Deep, .86f * tail);
        for (int i = 0; i < 4; i++)
        {
            float size = (290 - 28 * i) * Rise((after + 3) / 24f);
            Curl(center, new(size, size * .26f), spin + i * 2, 5.44f, 18 - 3 * i, i == 2 ? Pearl : Jade, tail);
        }
        for (int i = 0; i < 36; i++)
        {
            float r = .5f + .5f * MathF.Sin(i * 73.4f + seed);
            float x = (i % 2 == 0 ? 1 : -1) * (54 + 221 * r);
            Vector2 delta = new(x * Rise(t), -4 * t * (1 - t) * (53 + 23 * (i % 7)));
            Vector2 at = center + delta;
            Streak(at - delta * (.12f + .31f * r), at, i % 5 == 0 ? Sun : Jade, 7 + 13 * r, tail);
            Flash(at, new(14, 19), Foam, tail);
        }
    }
}
