using System;
using ArknightsMod.Common.VisualEffects;
using ArknightsMod.Content.Projectiles.Charged;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using static ArknightsMod.Common.VisualEffects.OperatorReworkVfx;

namespace ArknightsMod.Content.Projectiles.Guard.Reaper;

// Client art only. The two blades share a grip motion, not their sweep, debris, or impact palette.
internal static class ReaperCuts
{
    private static readonly Color Frost = new(192, 216, 255);
    private static readonly Color Ember = new(255, 78, 53);
    private static readonly Color Cinder = new(65, 20, 24);

    internal static void Swing(Player owner, Vector2 aim, float reach, int side, bool humus, ScytheMove move)
    {
        Vector2 at = owner.MountedCenter;
        if (!ChargedOperatorVfx.Visible(at)) return;
        bool strong = move != ScytheMove.Cut;
        Color hue = humus ? Ember : Frost;
        float angle = aim.ToRotation();
        if (humus)
        {
            // A hot, toothed hook followed by a short plume of rust.
            Crescent(at, reach, angle - side * 1.23f, side * 2.55f, strong ? 18 : 13,
                Ember * .78f, new Color(255, 198, 130), 12, owner.whoAmI);
            for (int i = 0; i < 8; i++)
            {
                Vector2 spoke = aim.RotatedBy(side * (i - 3.5f) * .29f);
                Vector2 point = at + spoke * (reach - 4);
                Spawn(RfxKind.Shard, point, -spoke * 1.4f, new Vector2(14, 3), Ember,
                    10, spoke.ToRotation() + side * .56f, grow: .94f, delay: i / 2);
                if ((i & 1) == 0)
                    Dust.NewDustPerfect(point, DustID.Smoke, -spoke * .55f - Vector2.UnitY * .35f,
                        135, Cinder, .92f).noGravity = true;
            }
        }
        else
        {
            // A cold pair of filaments with a bright outer cutting edge.
            Crescent(at, reach, angle - side * 1.46f, side * 2.93f, strong ? 11 : 8,
                new Color(107, 156, 210) * .67f, Color.White, 10, owner.whoAmI);
            Crescent(at, reach * .82f, angle - side * 1.1f, side * 2.82f, 3.5f,
                Frost * .57f, Frost, 13, owner.whoAmI);
            for (int i = 0; i < 5; i++)
            {
                Vector2 spoke = aim.RotatedBy(side * (i - 2f) * .48f);
                Spawn(RfxKind.Star, at + spoke * reach, spoke * .63f, new Vector2(4, i == 2 ? 31 : 17),
                    Frost, 11, angle + i * .23f, spin: .055f, delay: i);
            }
        }
        Lighting.AddLight(at + aim * reach * .7f, hue.ToVector3() * .54f);
    }

    internal static void Impact(Vector2 point, Vector2 aim, bool humus, ScytheMove move, bool reverse)
    {
        if (!ChargedOperatorVfx.Visible(point)) return;
        bool strong = move != ScytheMove.Cut;
        float angle = aim.ToRotation() + (reverse ? .72f : -.72f);
        Color tint = humus ? Ember : Frost;
        float power = strong ? 1.22f : 1;
        Spawn(RfxKind.Bloom, point, Vector2.Zero, new Vector2(55) * power, tint * .55f, 10);
        Spawn(RfxKind.Star, point, Vector2.Zero, new Vector2(10, 54) * power, tint, 10, angle, grow: .97f);
        Spawn(RfxKind.Tear, point, Vector2.Zero, new Vector2(7, 83) * power,
            Color.White, 7, angle, grow: .95f);
        for (int i = 0; i < (strong ? 8 : 5); i++)
        {
            Vector2 v = aim.RotatedByRandom(1.65f) * Main.rand.NextFloat(2f, 6f);
            if (humus)
            {
                v.Y -= 2f;
                Spawn(RfxKind.Shard, point, v, new Vector2(10, 4), i % 2 == 0 ? Ember : new Color(255, 167, 88),
                    16, v.ToRotation(), spin: .19f, gravity: .33f);
            }
            else
            {
                Spawn(RfxKind.Tear, point, v, new Vector2(4, 22), Frost,
                    13, v.ToRotation(), grow: .93f, spin: .04f);
            }
        }
    }

    internal static void Feathers(Vector2 origin, Vector2 aim, int side, int age, bool strong)
    {
        if (age < 0 || age > 14) return;
        float t = age / 15f;
        for (int i = 0; i < (strong ? 7 : 4); i++)
        {
            float angle = side * (i * .87f - 1.15f + t);
            Vector2 radial = aim.RotatedBy(angle);
            Vector2 center = origin + radial * (49f + 61f * t + i % 3 * 8f);
            Vector2 shaft = radial.RotatedBy(side * (1.42f - t * .8f));
            Vector2 normal = new(-shaft.Y, shaft.X);
            Color ink = new Color(18, 24, 45) * (1 - t);
            Vector2 start = center - shaft * 10;
            Vector2 tip = center + shaft * 12 - normal * 4;
            ChargedOperatorVfx.Line(start, center, ink, 4);
            ChargedOperatorVfx.Line(center, tip, ink, 3);
            for (int j = -1; j <= 1; j++)
            {
                Vector2 root = center + shaft * (j * 4f);
                ChargedOperatorVfx.Line(root, root + shaft * 5 + normal * 4, ink, 2.5f);
            }
            ChargedOperatorVfx.Line(start, tip, Frost * (.8f * (1 - t)), 1f);
        }
    }

    // Humus has a shorter industrial cutter. Coordinates are relative to the actual gripping hand.
    internal static void DrawCutter(Vector2 grip, float rotation, int mirror, Color light, ScytheMove move)
    {
        Vector2 along = rotation.ToRotationVector2();
        Vector2 across = new Vector2(-along.Y, along.X) * mirror;
        Vector2 Point(float x, float y) => grip + along * x + across * y;
        Color metal = Color.Lerp(new Color(67, 66, 75), light, .15f);
        Color shell = new Color(29, 24, 35);
        Color hot = move == ScytheMove.Cut ? new Color(179, 51, 38) : Ember;
        void Bar(Vector2 a, Vector2 b, Color color, float width) => ChargedOperatorVfx.Line(a, b, color, width);
        Bar(Point(-6, 6), Point(39, -39), shell, 7);
        Bar(Point(-4, 5), Point(38, -37), metal, 3);
        Bar(Point(7, -7), Point(21, -21), new Color(125, 78, 62), 5);
        Bar(Point(23, -38), Point(43, -30), shell, 16);
        Bar(Point(25, -39), Point(42, -32), metal, 10);
        Bar(Point(32, -39), Point(38, -36), hot, 3);
        Vector2 last = Point(39, -34);
        for (int i = 1; i <= 8; i++)
        {
            float t = i / 8f;
            Vector2 next = Point(39 + 47 * t - 22 * t * t, -34 + 13 * t + 21 * t * t);
            float width = 14 - 12 * t;
            Bar(last, next, shell, width + 3);
            Bar(last, next, metal, width);
            Bar(last + across * (width * .36f), next + across * (width * .31f),
                new Color(198, 166, 145), 1.8f);
            if (i < 7)
                Bar(last - across * 2, next - across * (i % 2 == 0 ? 3 : 1), hot, 2.3f);
            last = next;
        }
    }
}
