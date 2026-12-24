using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ModLoader;
using static ArknightsMod.Content.Items.Weapons.Endfield.EndfieldFx;

namespace ArknightsMod.Content.Items.Weapons.Endfield.Arsenal;

internal static class BladeArt
{
    private static readonly Color Fire = new(249, 48, 11), Sun = new(255, 146, 29), Gold = new(255, 239, 157);
    private static readonly Color Iris = new(79, 64, 183), Blue = new(48, 143, 253), Cyan = new(95, 231, 255), Pearl = new(228, 251, 255);
    private static float Sat(float t) => Math.Clamp(t, 0, 1);
    private static float Rand(int s) => MathF.Abs(MathF.Sin(s * 35.1f + 7.7f) * 756.91f) % 1;
    private static Vector2 Normal(Vector2 v) => new(-v.Y, v.X);

    internal static void DrawBlade(Player owner, Vector2 axis, int move, float t)
    {
        bool ice = move >= 11;
        var sprite = ModContent.Request<Texture2D>(ice ? "ArknightsMod/Content/Items/Weapons/Endfield/Hrafn/Hrafn" :
            "ArknightsMod/Content/Items/Weapons/Endfield/Arsenal/ForgeScathe",
            ReLogic.Content.AssetRequestMode.ImmediateLoad).Value;
        var flip = axis.X < 0 ? SpriteEffects.FlipVertically : SpriteEffects.None;
        Vector2 pivot = new(sprite.Width * .11f, sprite.Height * .5f);
        float fade = Sat((1 - t) * 9);
        BladePose pose = BladeMotion.Pose(axis, move, t);
        for (int i = ice ? 1 : 3; i >= 0; i--)
        {
            var p = i == 0 ? pose : BladeMotion.Pose(axis, move, t - i * (ice ? .064f : .037f));
            Vector2 grip = owner.GetFrontHandPosition(Player.CompositeArmStretchAmount.Full,
                p.Angle * owner.gravDir - MathHelper.PiOver2) - Main.screenPosition;
            Color color = Color.White * fade;
            if (i > 0)
            {
                color = (ice ? Cyan : Sun) * (.27f * Sat((pose.Tip - p.Tip).Length() / 38) * fade / i);
                color.A = 0;
            }
            if (ice)
            {
                DrawHrafn(sprite, grip, p.Angle, p.Length - 14, color, axis.X < 0);
                continue;
            }
            float size = (p.Length - 14) / (sprite.Width - pivot.X);
            Vector2 scale = new(size, MathHelper.Clamp(size, 1.05f, 1.67f));
            Main.EntitySpriteDraw(sprite, grip, null, color, p.Angle, pivot, scale, flip);
        }
    }

    internal static void DrawHrafn(Texture2D sprite, Vector2 grip, float angle, float reach, Color tint, bool flip)
    {
        // The hilt is 12 px in from the lower left of the 78 px diagonal sprite.
        // Mirror the pivot too, keeping the tip on the same ray as the swept hitbox.
        Vector2 pivot = new(12, flip ? 12 : sprite.Height - 12);
        Vector2 blade = new(sprite.Width - 13, (flip ? 1 : -1) * (sprite.Height - 13));
        Main.EntitySpriteDraw(sprite, grip, null, tint, angle - blade.ToRotation(), pivot,
            reach / blade.Length(), flip ? SpriteEffects.FlipVertically : SpriteEffects.None);
    }

    internal static void Sweep(Vector2 root, Vector2 axis, int move, float t, int seed)
    {
        var (start, end) = BladeMotion.Window(move);
        float fade = Sat(1 - (t - end) / (1 - end));
        if (fade <= 0) return;
        var pose = BladeMotion.Pose(axis, move, t);
        Vector2 tip = root + pose.Tip;
        if (t < start)
        {
            float pull = t / start;
            if (move == 14)
            {
                for (int i = 0; i < 6; i++)
                {
                    Vector2 tooth = pose.Angle.ToRotationVector2();
                    float side = (i % 2 == 0 ? -1 : 1) * pull;
                    var p = root + pose.Tip * (.36f + i * .11f);
                    Ice(p, p + tooth * (pull * 33) + Normal(tooth) * (17 * side), 13, Cyan, pull, i * .24f);
                }
                Frost(tip, new(106), pull, Blue, .6f * pull);
            }
            Flash(tip, new(100, 34), move >= 11 ? Cyan : Gold, pull * (move is 14 or 4 ? 1 : .56f), pose.Angle);
            return;
        }
        if (move >= 11) Snow(root, axis, move, t, seed, fade);
        else Flare(root, axis, move, t, seed, fade);
    }

    private static void Flare(Vector2 root, Vector2 axis, int move, float t, int seed, float fade)
    {
        var (start, end) = BladeMotion.Window(move);
        float u = BladeMotion.Cut(move, t);
        Vector2 tip = root + BladeMotion.Pose(axis, move, t).Tip;
        Vector2 normal = Normal(axis);
        bool thrust = move is 2 or 7;
        float strength = move is 4 or 8 ? 1 : .79f;
        float heat = fade * strength;
        if (thrust)
        {
            // The rapier-like stab collapses to a long needle with a split wake.
            Vector2 point = root + axis * (move == 7 ? 204 : 166) * (.4f + .6f * u);
            for (int i = -1; i <= 1; i += 2)
            {
                Vector2 tail = root + axis * 6 + normal * (i * (19 + 23 * (1 - fade)));
                Streak(tail, point, Fire, 35, heat);
                Beam(tail, point - axis * 27, Sun, 4, heat);
            }
            Beam(root, point, Sun, 24, heat);
            Flash(point, new(142, 49), Gold, heat, axis.ToRotation());
            for (int i = 0; i < 13; i++)
            {
                float k = Rand(seed + i);
                Vector2 p = point - axis * (k * 106) + normal * ((i % 2 == 0 ? 1 : -1) * (4 + k * 47) * u);
                Streak(p - axis * (k * 49 + 16), p, i % 4 == 0 ? Sun : Fire, 3 + k * 5, heat);
            }
            return;
        }

        if (move == 3)
        {
            for (int i = -1; i <= 1; i += 2)
            {
                Vector2 from = root + axis * 57 - normal * (i * 77);
                Vector2 to = root + axis * (57 + 92 * u) + normal * (i * 77 * (2 * u - 1));
                Vector2 v = (to - from).SafeNormalize(axis);
                Streak(from - v * 36, to, Fire, 48, heat);
                Beam(from, to, Sun, 12, heat);
                for (int j = 0; j < 7; j++)
                {
                    float k = Rand(seed + j * 9);
                    Vector2 p = Vector2.Lerp(from, to, k) + axis * (k * 45 * (1 - fade) + j * 3);
                    Streak(p - v * (5 + 17 * k), p, Fire, 3 + 5 * k, heat);
                }
            }
            if (u > .47f)
            {
                Flash(root + axis * 103, new(159, 75), Sun, heat);
                Plasma(root + axis * 103, new(108, 96), 1 - fade, Fire, .66f * heat);
            }
            return;
        }
        Span<Vector2> trail = stackalloc Vector2[25];
        Span<Vector2> edge = stackalloc Vector2[25];
        float head = Math.Min(end, t);
        float back = Math.Max(start, head - (end - start) * (.36f + .58f * fade));
        for (int i = 0; i < trail.Length; i++)
        {
            float k = i / 24f;
            Vector2 offset = BladeMotion.Pose(axis, move, MathHelper.Lerp(head, back, k)).Tip;
            // A peeling flame tongue leaves the blade on the tangent.
            trail[i] = root + offset * (1 - .21f * k) + axis * (k * k * 48);
            edge[i] = root + offset * (1 + .05f * k) + axis * (k * k * 65);
            if (i % 2 != 0) continue;
            float spark = Rand(seed + 31 * i);
            Vector2 p = Vector2.Lerp(trail[i], edge[i], spark) + axis * (u * spark * 23);
            Vector2 drag = axis * (14 + 44 * spark) + Vector2.UnitY * (9 + 17 * k);
            Streak(p - drag, p, Fire, 8 + 19 * spark, heat * .63f);
            Streak(p + drag * .12f, p + drag * .54f, Sun, 3, heat * .94f);
        }
        Silk(trail, move == 4 ? 78 : 39, Fire, heat, seed * .13f);
        Silk(edge, 12, Sun, heat, .3f);
        Streak(root, tip, Sun, 10, heat);
        Flash(tip, new(72, 34), Gold, heat);
        if (move == 4 && t >= end)
        {
            Vector2 hit = root + BladeMotion.Pose(axis, move, end).Tip;
            Plasma(hit, new(155, 121), 1 - fade, Fire, heat);
            for (int i = 0; i < 7; i++)
            {
                Vector2 dir = new((i - 3) * .45f, -Rand(seed + i) - .42f);
                Streak(hit, hit + dir * (23 + 77 * (1 - fade)), i % 2 == 0 ? Fire : Sun, 11, heat);
            }
        }
    }

    private static void Snow(Vector2 root, Vector2 axis, int move, float t, int seed, float fade)
    {
        var (start, end) = BladeMotion.Window(move);
        float head = Math.Min(end, t);
        float arc = (end - start) * (move == 12 ? .61f : .96f);
        float back = Math.Max(start, head - arc * (.38f + .62f * fade));
        Span<Vector2> rim = stackalloc Vector2[41];
        Span<Vector2> body = stackalloc Vector2[41];
        Span<Vector2> fold = stackalloc Vector2[41];
        for (int i = 0; i < rim.Length; i++)
        {
            float k = i / 40f;
            Vector2 offset = BladeMotion.Pose(axis, move, MathHelper.Lerp(head, back, k)).Tip;
            float depth = MathF.Sin(MathHelper.Pi * k) * (move == 14 ? .38f : .29f);
            rim[i] = root + offset;
            body[i] = root + offset * (1 - depth * .54f);
            fold[i] = root + offset * (1 - depth);
            if (i % 4 != 0 || i == 0 || i == 40) continue;
            float shard = Rand(seed + i);
            Vector2 ray = offset.SafeNormalize(axis);
            Vector2 p = body[i] + ray * ((1 - fade) * (18 + 43 * shard));
            Ice(p - ray * (depth * 44), p + ray * (6 + 17 * shard), 6 + 11 * shard, Blue, fade * .68f, shard);
        }
        Silk(body, move == 14 ? 84 : 60, Blue, fade * .77f, .21f);
        Silk(fold, 22, Iris, fade * .8f, .43f);
        Silk(rim, 18, Cyan, fade, .53f);
        Silk(rim, 5, Pearl, fade * .75f, .24f);
        Mist(body[17], new(142, 91), 1 - fade, Blue, .43f * fade);
        if (move != 14 || t < end) return;

        Vector2 hit = rim[0];
        float side = axis.X < 0 ? -1 : 1;
        Vector2 up = -Normal(axis) * side;
        float kick = 1 - fade * fade * fade;
        Frost(hit, new(192, 112), kick, Blue, .95f * fade);
        Flash(hit, new(205, 72), Pearl, fade, axis.ToRotation());
        for (int i = -3; i <= 3; i++)
        {
            float size = Rand(seed + i * 11);
            Vector2 foot = hit + axis * (i * 12 * kick);
            Vector2 point = foot + (up * (85 - 11 * Math.Abs(i) + 33 * size) + axis * (i * 15)) * kick;
            Ice(foot, point, 12 + 23 * size, Cyan, fade, size);
        }
    }

    internal static void Infusion(Vector2 root, Vector2 axis, int age)
    {
        float power = Sat((900 - age) / 24f);
        float birth = Sat(age / 16f);
        float side = axis.X < 0 ? -1 : 1;
        if (age < 25) Frost(root, new(146, 125), birth, Cyan, .84f * (1 - age / 25f));
        for (int i = -1; i <= 1; i++)
        {
            float lift = MathF.Sin(age * .067f + i) * 3;
            Vector2 p = root + new Vector2((-23 - 9 * i) * side, -31 + lift + i * 6 - (1 - birth) * 33);
            Vector2 spike = new Vector2(side * 9, -17) * (i == 0 ? 1 : .68f);
            Ice(p - spike * .55f, p + spike, 9, Cyan, power * birth, .54f);
            Glow(p, new(32), Blue, power * .48f);
        }
    }
}
