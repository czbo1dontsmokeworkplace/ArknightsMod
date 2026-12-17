using System;
using Microsoft.Xna.Framework;
using Terraria;
using ArknightsMod.Common.VisualEffects;
using static ArknightsMod.Common.VisualEffects.OperatorReworkVfx;
using static ArknightsMod.Common.VisualEffects.StrikeLight;

namespace ArknightsMod.Content.Projectiles.Caster.CoreCasters;

// Distinct spell silhouettes at Terraria scale. All local geometry uses the projectile's actual direction.
internal static class CoreCastArt
{
    internal static Color Hue(CoreCasterKind? kind, int mode = 0) => kind switch
    {
        CoreCasterKind.Durin => new(116, 255, 207),
        CoreCasterKind.Steward => new(64, 162, 255),
        CoreCasterKind.Haze => mode == 2 ? new(227, 30, 50) : new(125, 90, 255),
        CoreCasterKind.Nightmare => mode == 1 ? new(152, 255, 178) : new(255, 185, 82),
        CoreCasterKind.Absinthe => new(255, 215, 80),
        CoreCasterKind.Eyjafjalla => new(255, 105, 43),
        CoreCasterKind.Hoolheyak => new(112, 247, 229),
        _ => new(140, 104, 240)
    };

    internal static void Focus(Vector2 p, Vector2 axis, CoreCasterKind? kind, float t)
    {
        if (t < .03f) return;
        float angle = axis.ToRotation(), phase = Main.GlobalTimeWrappedHourly * 5;
        Color color = Hue(kind);
        Halo(p, 18 + t * 18, color, .8f * t);
        if (kind == CoreCasterKind.Haze)
        {
            Triangle(p, 7 + 7 * t, phase, color, t);
            Triangle(p, 4 + 3 * t, -phase, Color.White, .7f * t);
        }
        else if (kind == CoreCasterKind.Absinthe)
            Ray(p, angle, 25 * t, 4, color, t);
        else if (kind == CoreCasterKind.Hoolheyak || kind == CoreCasterKind.Nightmare)
            Slash(p, 12, phase, color * .45f, color, t, .65f);
        else if (kind == CoreCasterKind.Eyjafjalla)
            Fleck(p - Vector2.UnitY * 4, new(9, 16 + 4 * MathF.Sin(phase * 4)), .08f, new(255, 116, 44), t);
        else if (kind == null)
        {
            for (int i = 0; i < 3; i++)
            {
                float a = phase + i * MathHelper.TwoPi / 3;
                Vector2 at = p + a.ToRotationVector2() * (24 - 20 * t);
                Fleck(at, new(12, 5), a, new(53, 25, 94), t);
                Ray(at, a, 12, 2, color, t);
            }
        }
        Ray(p, phase * .35f, 6 + 10 * t, 2, Color.White, t);
        Ray(p, phase * .35f + MathHelper.PiOver2, 5 + 11 * t, 2, Color.White, t);
    }

    private static void Triangle(Vector2 p, float radius, float angle, Color color, float power)
    {
        for (int j = 0; j < 3; ++j)
        {
            float a = angle + MathHelper.TwoPi * j / 3;
            Ray(p + a.ToRotationVector2() * (radius * .5f), a + MathHelper.PiOver2, radius * 2.5f, 2.4f, color, power);
        }
    }

    internal static void Bolt(Projectile shot, CoreCasterKind kind, int mode)
    {
        if (Main.dedServ) return;
        Color hue = Hue(kind, mode);
        Vector2 p = shot.Center, dir = shot.velocity.SafeNormalize(Vector2.UnitX), side = new(-dir.Y, dir.X);
        float a = dir.ToRotation(), phase = Main.GlobalTimeWrappedHourly * 8 + shot.identity;
        float power = mode == 0 ? .87f : 1;
        switch (kind)
        {
            case CoreCasterKind.Durin:
                Lens(p, 7, hue, .72f, phase);
                Star(p, 12, phase * .28f, hue, .94f);
                Ring(p - dir * 14 + side * MathF.Sin(phase) * 4, 3, a, 1, hue, .7f);
                break;
            case CoreCasterKind.Steward:
                float size = mode == 0 ? 1 : 1.45f;
                Fleck(p, new Vector2(28, 11) * size, a, new(20, 65, 197), 1);
                Ray(p - dir * 11, a, 56 * size, 9, hue, 1);
                Ray(p, a, 23 * size, 5, Color.White, .9f);
                for (int i = -1; i <= 1; i += 2)
                    Ray(p - dir * 9 + side * (i * 5 * size), a - i * .32f, 19 * size, 4, hue, 1);
                if (mode > 0) Star(p + dir * 6, 22, a + .4f, hue, 1);
                break;
            case CoreCasterKind.Haze:
                Fleck(p, new(20, 18), phase, mode == 2 ? new(105, 0, 4) : new(32, 9, 96), 1);
                Triangle(p, 12, phase, hue, 1);
                Triangle(p, 9, -phase, mode == 2 ? new(255, 128, 57) : new(131, 205, 255), 1);
                Ray(p - dir * 10, a, 36, 5, hue, 1);
                Halo(p, 36, hue, .81f);
                break;
            case CoreCasterKind.Nightmare:
                Slash(p, 14, phase * .64f, new(118, 52, 72), hue, 1, .78f);
                Slash(p, 10, phase * .64f + MathHelper.Pi, hue * .6f, Color.White, .93f);
                Star(p, 14, phase * .28f, hue, 1);
                for (int i = 1; i <= 3; ++i)
                    Halo(p - dir * (i * 10) + side * (MathF.Sin(phase - i) * 6), 19 - i * 3, hue, .88f - i * .12f);
                break;
            case CoreCasterKind.Absinthe:
                Ray(p - dir * 24, a, 85, 8, new(255, 108, 35), .86f);
                Ray(p - dir * 11, a, 48, 4, Color.White, 1);
                for (int i = -1; i <= 1; i += 2)
                    Ray(p - dir * 34 + side * i * 4, a, 39, 1.9f, hue, .88f);
                Halo(p, 22, hue, .91f);
                break;
            case CoreCasterKind.Eyjafjalla:
                float width = mode == 2 ? 1.5f : 1;
                for (int i = 3; i >= 0; --i)
                {
                    Vector2 ember = p - dir * (i * 8) + side * (i * MathF.Sin(phase * 2 + i)) - Vector2.UnitY * (i * i * .5f);
                    Fleck(ember, new Vector2(23 - i * 2, 17 - i * 3) * width, a + .14f * i, i == 0 ? new(255, 198, 93) : new(197, 53, 22), power);
                }
                Halo(p, 48 * width, hue, 1);
                Ray(p, a, 18 * width, 10, Color.White, .96f);
                break;
            case CoreCasterKind.Hoolheyak:
                for (int i = -1; i <= 1; i += 2)
                {
                    float wave = MathF.Sin(phase * 1.7f) * i;
                    Slash(p - dir * 14 + side * wave * 5, 21, a + i * .34f, new(17, 62, 74), hue, .9f, .36f);
                    for (int j = 1; j <= 3; j++)
                        Ray(p - dir * (j * 8) + side * (wave * j * 3), a - wave * .39f, 16, 3, hue, .9f);
                }
                Ray(p - dir * 14, a, 60, 5, Color.White, .95f);
                Halo(p, 32, hue, .85f);
                break;
        }
    }

    internal static void Trail(Projectile shot, CoreCasterKind kind, int mode)
    {
        Color hue = Hue(kind, mode);
        Vector2 dir = shot.velocity.SafeNormalize(Vector2.UnitX), side = new(-dir.Y, dir.X);
        Vector2 p = shot.Center;
        float a = dir.ToRotation();
        switch (kind)
        {
            case CoreCasterKind.Durin:
                Spawn(RfxKind.Ring, p, new(0, -.45f), new(Main.rand.NextFloat(3, 9)), hue, 14, grow: 1.03f);
                break;
            case CoreCasterKind.Steward:
                Spawn(RfxKind.Flake, p + side * Main.rand.NextFloat(-6, 6), -dir * .3f, new(4, 2), hue, 13, a, spin: .14f);
                break;
            case CoreCasterKind.Haze:
                Spawn(RfxKind.Shard, p, side * Main.rand.NextFloat(-1.7f, 1.7f), new(9, 3), hue, 15, a, spin: .24f);
                break;
            case CoreCasterKind.Nightmare:
                Spawn(RfxKind.Star, p, Main.rand.NextVector2Circular(1, 1), new(3, 11), hue, 18, a, spin: -.09f);
                break;
            case CoreCasterKind.Absinthe:
                Spawn(RfxKind.Tear, p, -dir, new(3, 52), hue, 6, a);
                break;
            case CoreCasterKind.Eyjafjalla:
                Spawn(RfxKind.Bloom, p, new(0, -1.3f), new(mode == 2 ? 29 : 19), hue, 13, grow: .95f);
                Spawn(RfxKind.Shard, p, Main.rand.NextVector2Circular(1, 1) - Vector2.UnitY, new(4, 2), new(255, 204, 112), 19, a, spin: .16f);
                break;
        }
    }

    internal static void Flash(Vector2 p, Vector2 velocity, CoreCasterKind kind, int mode, bool empowered, bool hit)
    {
        Vector2 dir = velocity.SafeNormalize(Vector2.UnitX);
        float a = dir.ToRotation(), size = empowered ? 1.22f : 1;
        Color hue = Hue(kind, mode);
        if (kind == CoreCasterKind.Eyjafjalla && mode == 3) size *= .73f;
        int life = hit ? 14 : 9;
        Spawn(RfxKind.Star, p, Vector2.Zero, new Vector2(8, hit ? 45 : 30) * size, hue, life, a);
        switch (kind)
        {
            case CoreCasterKind.Durin:
                Spawn(RfxKind.Ring, p, Vector2.Zero, new(13), hue, 16, grow: 1.08f);
                break;
            case CoreCasterKind.Steward:
                for (int i = 0; i < (hit ? 6 : 3); ++i)
                {
                    float angle = a + i * (hit ? MathHelper.Pi / 3 : MathHelper.TwoPi / 3);
                    Spawn(RfxKind.Tear, p, angle.ToRotationVector2() * 3, new Vector2(6, 26) * size, hue, life, angle);
                }
                break;
            case CoreCasterKind.Haze:
                for (int i = 0; i < 3; ++i)
                {
                    float angle = a + i * MathHelper.TwoPi / 3;
                    Spawn(RfxKind.Line, p, angle.ToRotationVector2() * 1.8f, new Vector2(21, 2) * size,
                        mode == 2 ? new(255, 106, 45) : hue, life, angle + MathHelper.PiOver2, grow: 1.038f);
                }
                break;
            case CoreCasterKind.Nightmare:
                Crescent(p, (hit ? 23 : 13) * size, a, 4.7f, 5, hue, Color.White, life);
                if (mode == 1 && hit)
                {
                    Spawn(RfxKind.Line, p, new(0, -1), new(14, 3), hue, 20);
                    Spawn(RfxKind.Line, p, new(0, -1), new(3, 14), hue, 20);
                }
                break;
            case CoreCasterKind.Absinthe:
                Spawn(RfxKind.Tear, p, dir * 2, new(7, 62), hue, 7, a);
                if (hit) Spawn(RfxKind.Star, p, Vector2.Zero, new(6, 38), new(255, 75, 35), 10, a + .58f);
                break;
            case CoreCasterKind.Eyjafjalla:
                Spawn(RfxKind.Bloom, p, new(0, -1), new Vector2(42) * size, hue, 12, grow: 1.025f);
                break;
            case CoreCasterKind.Hoolheyak:
                for (int i = 0; i < 2; ++i) Crescent(p, (hit ? 26 : 17) * size, a + i * MathHelper.Pi, 2.45f, 4, hue, Color.White, 13);
                break;
        }
        int count = hit ? empowered ? 8 : 5 : 3;
        for (int i = 0; i < count; ++i)
        {
            Vector2 drift = dir.RotatedByRandom(hit ? 2.2f : .5f) * Main.rand.NextFloat(1.7f, 5.8f);
            if (kind == CoreCasterKind.Eyjafjalla) drift.Y -= 2;
            Spawn(kind is CoreCasterKind.Durin or CoreCasterKind.Nightmare ? RfxKind.Star : RfxKind.Tear,
                p, drift, new(3, Main.rand.NextFloat(7, 17)), i % 3 == 0 ? Color.White : hue, life + i, drift.ToRotation());
        }
    }
}
