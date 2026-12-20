using System;
using Terraria;
using Microsoft.Xna.Framework;

namespace ArknightsMod.Content.Items.Weapons.Sniper.Ranged1218;

// Coldshot's stock cast, tracer and impact have separate warm layers. The
// brighter red secondary arc belongs to Night of Revelry, not to its slow debuff.
internal static class ColdshotLight
{
    private static readonly Color Brass = new(231, 142, 93);
    private static readonly Color Hot = new(249, 86, 26);
    private static readonly Color Core = new(255, 222, 178);

    internal static void Trail(Vector2 p, Vector2 axis, int age, int mode)
    {
        float angle = axis.ToRotation();
        Color color = mode == 2 ? Hot : Brass;
        Vector2 normal = new(-axis.Y, axis.X);
        float length = Math.Min(age * 24f, mode == 2 ? 124 : 81);
        Vector2 tail = p - axis * length;
        CombatLight.Spot(p - axis * 6, 33, 10, angle, Core, .96f);
        CombatLight.Beam(tail, p, mode == 2 ? 12 : 8, color, .72f);
        CombatLight.Beam(p - axis * (.79f * length), p, 2.7f, Core, 1);
        for (int side = -1; side <= 1; side += 2)
        {
            Vector2 last = p;
            for (int i = 1; i <= 8; i++)
            {
                float f = i / 8f;
                float ripple = mode == 2 ? MathF.Sin(i * 7.7f + age * .89f + side) * 6f : 0;
                float y = MathF.Sin(f * MathHelper.Pi) * (side * (mode == 2 ? 10 : 3) + ripple);
                Vector2 next = p - axis * (length * f) + normal * y;
                CombatLight.Beam(last, next, mode == 2 ? 2.4f : 1.2f, color, .94f * (1 - .7f * f));
                last = next;
            }
        }
        CombatLight.Glint(p, angle, mode == 2 ? 26 : 17, Core, .83f);
    }

    internal static void Pulse(Vector2 at, float angle, int mode, float t)
    {
        Vector2 dir = angle.ToRotationVector2();
        Vector2 normal = new(-dir.Y, dir.X);
        bool heavy = mode == 5 || mode == 9;
        Color color = heavy ? Hot : Brass;
        float fade = (1 - t) * (1 - t);
        float expand = 1 - fade;
        if (mode is 0 or 9)
        {
            float flash = Math.Max(0, 1 - t * 3.6f);
            float reach = heavy ? 71 : 45;
            Vector2 rim = at + dir * (7 + 20 * expand);
            CombatLight.Spot(at + dir * 5, reach, 32, angle, color, flash);
            CombatLight.Beam(at, at + dir * reach * flash, 8, Core, flash);
            CombatLight.Arc(rim, angle, 4 + 6 * expand, 7 + 18 * expand, -2.5f, 5, 3, color, fade, 15);
            RangedFx1218.Draw(2, 4, at + dir * (8 + 20 * t) - Vector2.UnitY * t * 8,
                new Vector2(41 + 23 * t, 26 + 21 * t), angle, new Color(99, 72, 51) * (.53f * fade), t);
            for (int i = -2; i <= 2; i++)
            {
                Vector2 point = at + dir * ((reach + 5 * i) * expand) + normal * (i * 12 * expand);
                CombatLight.Beam(point - dir * 7, point, 2.3f, color, fade);
            }
            return;
        }
        if (mode == 2)
        {
            CombatLight.Glint(at, angle, 26, color, fade);
            return;
        }
        float size = heavy ? 68 : mode == 4 ? 55 : 41;
        // The circular atlas is a mask. Project a directional flash instead of
        // stamping that opaque disc on top of the target.
        CombatLight.Spot(at, size * 1.6f, size * .56f, angle, color, fade * .8f);
        CombatLight.Spot(at, size * .58f, size * 1.1f, angle + .45f, color, fade * .52f);
        CombatLight.Glint(at, angle + .23f, size * 1.48f, Core, fade);
        for (int j = 0; j < (heavy ? 12 : 8); j++)
        {
            float f = ((j * 37 + 9) % 17) / 17f;
            Vector2 ray = dir.RotatedBy(j * 2.40f + .35f);
            float d = size * (.53f + .76f * f) * expand;
            Vector2 tip = at + ray * d + new Vector2(0, 14 * t * t);
            Vector2 mid = at + ray * (d * .64f) + normal * ((f - .5f) * (heavy ? 15 : 3));
            CombatLight.Beam(at + ray * d * t, mid, 3.4f, color, fade);
            CombatLight.Beam(mid, tip, 1.85f, Core, fade);
            CombatLight.Spot(tip, 9, 3, ray.ToRotation(), color, fade);
        }
    }
}
