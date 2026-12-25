using System;
using Terraria;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ArknightsMod.Content.NPCs.Enemy.Crazelyseon;

public sealed partial class CrazelyseonVisuals
{
    private static void DrawSaw(SpriteBatch batch, Vector2 at, float time, float spin, float opacity, float energy)
    {
        Color tint = Color.Lerp(Lilac, Violet, .52f + energy * .36f);
        Layer(batch, at, new Vector2(177), 0, Material.Knot, time, tint, opacity, live: energy);
        // Mandorla uses uAngle as its phase. Only the six teeth spin, not the eye or the horns.
        Layer(batch, at, new Vector2(173), 0, Material.Mandorla, time, tint,
            opacity, .46f, spin, 6f, .63f + energy * .37f);
        Layer(batch, at, new Vector2(166), 0, Material.Mandorla, time, Lilac,
            opacity * (.25f + energy * .19f), .46f, spin - .19f, 6f, .67f);
    }

    private static void DrawCompanion(SpriteBatch batch, Crazelyseon boss, float time)
    {
        float opacity = boss.ShadeOpacity;
        Vector2 center = VisualCenter(boss, true);
        if (boss.ShadeWarning > 0f)
        {
            Vector2 ray = boss.ShadeTarget - center;
            float reach = ray.Length();
            Layer(batch, center + ray * .5f, new Vector2(reach, 136), ray.ToRotation(),
                Material.Fracture, time, Violet, boss.ShadeWarning * .75f * opacity,
                CrazelyseonHazard.MirrorRadius / 68f, boss.ShadeWarning, live: 0f);
        }
        DrawSaw(batch, center, time, boss.ShadeSpin, opacity, boss.ShadeStrike ? 1f : boss.ShadeWarning);
    }

    private static void DrawShadeWake(SpriteBatch batch, Crazelyseon boss)
    {
        float alpha = boss.ShadeOpacity;
        Vector2 eye = VisualCenter(boss, true);
        Vector2 v = boss.ShadeCenter - boss.ShadeLast;
        float energy = boss.ShadeStrike ? 1f : boss.ShadeWarning;
        Color plasma = Violet with { A = 0 };
        if (v.LengthSquared() is > 2f and < 4096f)
        {
            for (int i = 1; i <= 6; i++)
                DrawBloom(batch, eye - v * i, new Vector2(123, 38), v.ToRotation(),
                    plasma * ((1f - i / 7f) * (.2f + .32f * energy) * alpha));
        }
        for (int i = 0; i < 6; i++)
        {
            float angle = boss.ShadeSpin - .58f + i * (MathHelper.TwoPi / 6f);
            for (int j = 0; j < 4; j++)
            {
                float a = angle - j * .08f;
                Vector2 point = eye + a.ToRotationVector2() * (55 + 6 * energy - j * 2);
                DrawBloom(batch, point, new Vector2(18 - j * 2, 6), a + .99f,
                    plasma * (alpha * (.73f - j * .16f)));
            }
        }
        DrawBloom(batch, eye, new Vector2(86, 12), 0f, plasma * (alpha * (.62f + .24f * energy)));
        DrawBloom(batch, eye, new Vector2(14, 14), 0f, new Color(231, 248, 255, 0) * alpha);
    }
}

