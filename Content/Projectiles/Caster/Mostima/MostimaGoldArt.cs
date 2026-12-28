using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;

namespace ArknightsMod.Content.Projectiles.Caster.Mostima;

// skchr_mostma_2: range_02 stays on the ground, range/fangkuia falls on each beat.
// Project the original vertical motion onto screen Y. Never rotate the hit rectangle.
internal static class MostimaGoldArt
{
    private const float Side = MostimaTimeLock.Side;
    private const string Edge = "TimeLock/mask_37_C", Flow = "TimeLock/flow_35_2",
        Flame = "TimeLock/flow_02_ab_02", Floor = "TimeLock/mostma_03", Spark = "TimeLock/star_18";
    private static readonly Color Amber = new(255, 139, 12), Sun = new(255, 208, 35), Hot = new(255, 245, 151);

    private static float Clamp(float t) => Math.Clamp(t, 0f, 1f);

    private static void Stamp(string id, Vector2 at, float w, float h, float angle, Color c, float opacity)
    {
        if (opacity <= .004f) return;
        Texture2D tex = MostimaMaterials.Get(id);
        c.A = (byte)(255 * Clamp(opacity));
        Main.spriteBatch.Draw(tex, at, null, c, angle, tex.Size() * .5f,
            new Vector2(w / tex.Width, h / tex.Height), SpriteEffects.None, 0);
    }

    // A thin core, a soft rim and a wider, warmer penumbra shared by all four edges.
    private static void Frame(Vector2 at, float side, float angle, float strength, float width, float depth = 0)
    {
        for (int i = 0; i < 4; i++)
        {
            float a = angle + i * MathHelper.PiOver2;
            Vector2 axis = a.ToRotationVector2();
            Vector2 normal = new(-axis.Y, axis.X);
            Vector2 edge = at + normal * (side * .5f);
            Stamp(Edge, edge, side + width * 3, width * 26, a, Amber, strength * .38f);
            Stamp(Edge, edge, side + width * 2, width * 8, a, Sun, strength * .72f);
            Stamp(Edge, edge, side + width, width * 3, a, Hot, strength);
            if (depth > 0)
            {
                Stamp(Flow, edge - normal * (depth * .5f), side, depth, a, Amber, strength * .9f);
                Vector2 tip = edge + axis * (side * .5f);
                Stamp("TemporalStar", tip, 82 + width * 8, 102, a + MathHelper.PiOver4, Hot, strength);
            }
        }
    }

    internal static void Draw(Vector2 center, int age, int duration, int Period, Vector2 caster)
    {
        int Drop = Period / 6;
        Vector2 at = center - Main.screenPosition;
        int beat = age % Period;
        float life = Clamp((duration - age) / 10f);
        float impact = beat < Drop ? 0 : MathF.Pow(Clamp(1 - (beat - Drop) / 13f), 2);
        float time = age / (float)Period;
        using (MostimaVisuals.Begin(BlendState.NonPremultiplied))
            Stamp(Floor, at, Side * 1.27f, Side * 1.27f, 0, new Color(49, 24, 13), .28f * life);

        using var glow = MostimaVisuals.Begin();
        if (age < 12)
        {
            Vector2 origin = caster - Main.screenPosition;
            float start = 1 - age / 12f;
            Stamp("TemporalStar", origin, 167, 238, -.13f, Sun, start);
            Stamp("TemporalStar", origin, 99, 155, -.13f, Hot, start);
        }

        // range_02/fangkuai, qiangbi and the smaller rotating fangkuai_02 (33.05 : 49.72).
        Frame(at, Side, 0, (.79f + .21f * impact) * life, 2.3f + impact, 102 + 84 * impact);
        float turn = MathHelper.PiOver4 * (1 - MathF.Cos(time * MathHelper.Pi)) * .5f;
        Frame(at, Side * (33.05f / 49.72f), turn, life * (.23f + .16f * impact), 1.7f);
        for (int i = 0; i < 4; i++)
        {
            float a = MathHelper.PiOver2 * i;
            Vector2 axis = a.ToRotationVector2();
            Vector2 normal = new(-axis.Y, axis.X);
            Vector2 edge = at + normal * (Side * .5f);
            Vector2 corner = edge + axis * (Side * .5f);
            float depth = 43 + 11 * MathF.Sin(6 * time + i) + 58 * impact;
            Stamp(Flame, edge - normal * (depth * .5f), Side, depth, a, Amber, life * (.13f + .23f * impact));
            float diagonal = a + MathHelper.PiOver4;
            Vector2 inward = -diagonal.ToRotationVector2();
            Stamp(Spark, corner + inward * 83, 248, 3, diagonal, Sun, .78f * life);
            Stamp("TemporalStar", corner + inward * 160, 148, 35, diagonal, Sun, life);
            Stamp("TemporalStar", corner, 160, 218, a, Hot, life);
            Stamp(Spark, corner, 6, 114, a, Hot, life);
        }

        // The bright falling square settles flush against the ground. Its smaller
        // afterimages keep turning inward after the primary strike has stopped.
        float fall = Clamp(beat / (float)Drop);
        float lift = 1 - fall * fall;
        if (beat < Drop + 10)
        {
            Vector2 raised = at - Vector2.UnitY * (lift * 216);
            float twist = .26f * (1 - fall) * (age / Period % 2 == 0 ? 1 : -1);
            float fade = life * Clamp(1 - (beat - Drop) / 10f);
            Frame(raised, Side, twist, fade, 3.6f + 1.6f * impact, 78);
            if (beat < Drop)
                Frame(raised - Vector2.UnitY * 32, Side, twist * 1.13f, .33f * fade, 2);
            for (int n = 0; n < 48; n++)
            {
                float a = (n % 4) * MathHelper.PiOver2;
                Vector2 pos = new Vector2(((n * .618034f) % 1 - .5f) * Side, -Side * .5f).RotatedBy(a + twist);
                float len = (40 + n * 47 % 135) * (.5f + .5f * lift);
                Stamp(Spark, raised + pos - Vector2.UnitY * (len * .42f),
                    1 + n % 3, len, 0, n % 4 == 0 ? Hot : Sun, fade * .55f);
            }
        }

        // huixuan emits twice per original second. Keep the centre transparent.
        for (int i = 0; i < 3; i++)
        {
            float p = ((time * 2) % 1 + i) / 3;
            if (p * 1.5f > time) break;
            Frame(at, Side * .625f * (1 - .84f * p), MathHelper.PiOver4 * (1 + p * 1.5f),
                life * MathF.Sin(p * MathHelper.Pi) * .24f, 1.6f);
        }
        for (int i = 0; i < 44; i++)
        {
            float p = (i * .28371f + time * .85f) % 1;
            Vector2 pos = new Vector2(((i * .618034f) % 1 - .5f) * Side, -299 + p * p * 66)
                .RotatedBy((i % 4) * MathHelper.PiOver2);
            Stamp(Spark, at + pos - Vector2.UnitY * (p * 46), 2 + i % 4, 5 + i % 11,
                MathHelper.PiOver4, i % 3 == 0 ? Hot : Sun, life * MathF.Sin(p * MathHelper.Pi));
        }
    }

    internal static void Hit(Vector2 center, int age, float size)
    {
        Vector2 at = center - Main.screenPosition;
        float t = Clamp(age / 24f), flash = MathF.Pow(1 - t, 4);
        float radius = MathHelper.Clamp(size, 16, 64) + 18;
        using var glow = MostimaVisuals.Begin();
        // hit/baoci and buff/huixuan, anchored to the point where this enemy was struck.
        for (int i = 0; i < 3; i++)
        {
            float p = Clamp((t - i * .13f) * 1.35f);
            if (p == 0 && i > 0) continue;
            Frame(at - Vector2.UnitY * (radius * (1 - p) * .55f), radius * (2 - 1.35f * p),
                MathHelper.PiOver4 * (1 + p), (1 - t) * (.78f - .16f * i), 2.4f);
        }
        for (int i = 0; i < 13; i++)
        {
            float a = i * 2.4f;
            float distance = radius * (.45f + .11f * (i % 6)) * (1 - flash);
            Stamp("TemporalStar", at + a.ToRotationVector2() * distance, radius * 1.59f, 19 + i % 9, a, Amber, 1 - t);
        }
        Stamp("TemporalStar", at, radius * 4.2f, radius * 5.3f, -.18f, Hot, flash);
        Stamp("TemporalStar", at, radius * 2.7f, radius * 4.1f, .62f, Sun, flash);
    }
}
