using System;
using ArknightsMod.Common.VisualEffects;
using ArknightsMod.Content.Projectiles.Charged;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using static ArknightsMod.Common.VisualEffects.OperatorReworkVfx;

namespace ArknightsMod.Content.Projectiles.Guard;

// Only cosmetic particles. Contact, skill charge, heat and area damage stay with the saw controllers.
internal static class CenturionContact
{
    private static readonly Color Scarlet = new(255, 43, 23);
    private static readonly Color Gold = new(255, 202, 49);
    private static readonly Color Cream = new(255, 246, 202);

    internal static Vector2 Point(NPC target, Vector2 hand, Vector2 tip)
    {
        Vector2 edge = tip - hand;
        float t = Vector2.Dot(target.Center - hand, edge) / Math.Max(1f, edge.LengthSquared());
        return target.Hitbox.ClosestPointInRect(hand + edge * Math.Clamp(t, .21f, 1f));
    }

    private static void Flash(Vector2 at, float angle, Color hue, float scale)
    {
        Spawn(RfxKind.Bloom, at, Vector2.Zero, new Vector2(58) * scale, hue * .86f, 7, grow: .92f);
        Spawn(RfxKind.Star, at, Vector2.Zero, new Vector2(13f, 55f) * scale, Cream, 7, angle, grow: .94f);
        Spawn(RfxKind.Tear, at, Vector2.Zero, new Vector2(10f, 88f) * scale, hue, 8, angle, grow: .92f);
        Lighting.AddLight(at, hue.ToVector3() * (.54f * scale));
    }

    private static void Spark(Vector2 at, Vector2 v, Color color, float length, int life, float gravity, int delay = 0)
    {
        Spawn(RfxKind.Tear, at, v, new Vector2(6f, length), color, life, v.ToRotation(),
            drag: .89f, grow: .955f, gravity: gravity, delay: delay);
    }

    internal static void Blaze(Vector2 at, Vector2 axis, bool power, bool extended, int order)
    {
        if (!ChargedOperatorVfx.Visible(at) || order >= 4) return;
        float scale = power ? 1.45f : extended ? 1.1f : 1f;
        float angle = axis.ToRotation();
        Flash(at, angle - .32f, Scarlet, scale);
        // Two opposing runs of chain. The upper side throws the longer, hotter streaks.
        for (int i = 0; i < (order == 0 ? 9 : 4); i++)
        {
            Vector2 dir = i % 3 == 0 ? axis : -axis;
            Vector2 v = dir.RotatedByRandom(.69f) * Main.rand.NextFloat(4.8f, 10f) * scale;
            v.Y -= 2.4f;
            Spark(at, v, i % 3 == 0 ? Scarlet : new Color(255, 166, 74), Main.rand.NextFloat(15, 35),
                Main.rand.Next(10, 17), .21f, i % 3);
        }
        Spawn(RfxKind.Tear, at, -axis * .85f, new Vector2(8, 74) * scale, Scarlet,
            8, angle, grow: .93f);
        if (power)
            Spawn(RfxKind.Tear, at, Vector2.Zero, new Vector2(11, 98), Cream, 8, angle + 1.22f, grow: .93f);
        if (extended)
            Dust.NewDustPerfect(at, DustID.Smoke, -Vector2.UnitY * 1.2f, 139, new Color(92, 47, 32), .86f).noGravity = true;
    }

    internal static void Specter(Vector2 at, Vector2 axis, int mode, int order)
    {
        if (!ChargedOperatorVfx.Visible(at) || order >= 4) return;
        bool frenzy = mode == 2;
        float rotation = axis.ToRotation();
        int sign = axis.X < 0 ? -1 : 1;
        // Short hooked score around the disc. Sparks leave along its tangent.
        Vector2 tangent = axis.RotatedBy(-sign * 1.13f);
        Vector2 hub = at - axis * 19f;
        Flash(at, rotation + .81f, frenzy ? Scarlet : new Color(255, 144, 60), frenzy ? 1.24f : .82f);
        Crescent(hub, 19, rotation + sign * .83f, -sign * 2.42f, 5f,
            frenzy ? Scarlet : new Color(255, 124, 58), Cream, 8);
        for (int i = 0; i < (order == 0 ? 7 : 3); i++)
        {
            Vector2 v = tangent.RotatedByRandom(.64f) * Main.rand.NextFloat(3f, 8f);
            Spark(at, v, i % 2 == 0 ? Scarlet : new Color(255, 148, 65),
                i == 0 ? 32 : 18, 12, .31f, i % 2);
        }
    }

    internal static void Gavial(Vector2 at, Vector2 axis, int mode, int order)
    {
        if (!ChargedOperatorVfx.Visible(at) || order >= 4) return;
        int sign = axis.X < 0 ? -1 : 1;
        float angle = axis.ToRotation() - sign * .49f;
        Color tint = mode == 3 ? new Color(255, 112, 49) : Gold;
        Flash(at, angle, tint, mode == 0 ? .9f : 1.19f);
        // Gold cutting facets break away in staggered bursts. Assault draws them back towards the wielder.
        for (int i = 0; i < (order == 0 ? 7 : 3); i++)
        {
            Vector2 v = (mode == 2 ? -axis : axis).RotatedByRandom(1.48f) * Main.rand.NextFloat(2.7f, 6f);
            v.Y -= 1.3f;
            if (i % 3 == 0)
                Spawn(RfxKind.Shard, at, v, new Vector2(7, 3.5f), tint, 13, angle, grow: .96f,
                    spin: .22f, gravity: .23f);
            else
                Spark(at, v, i % 2 == 0 ? Cream : tint, 22, 10, .12f, i % 3);
        }
        if (mode is 2 or 3)
        {
            Vector2 next = at;
            for (int i = 0; i < 4; i++)
            {
                float a = angle + (i % 2 == 0 ? .61f : -.41f) * sign;
                Vector2 step = a.ToRotationVector2() * 13f;
                Spawn(RfxKind.Line, next + step * .5f, Vector2.Zero, new Vector2(14, 2), tint, 7, a);
                next += step;
            }
        }
    }

    internal static void GavialBurst(Vector2 center)
    {
        if (!ChargedOperatorVfx.Visible(center)) return;
        Spawn(RfxKind.Bloom, center, Vector2.Zero, new Vector2(67), Gold * .54f, 8, grow: 1.04f);
        for (int i = 0; i < 5; i++)
        {
            Vector2 ray = (i * MathHelper.TwoPi / 5 + Main.rand.NextFloat(-.28f, .28f)).ToRotationVector2();
            Spark(center + ray * 9, ray * 5f, i % 2 == 0 ? Gold : Cream, 26, 9, 0f);
        }
    }
}
