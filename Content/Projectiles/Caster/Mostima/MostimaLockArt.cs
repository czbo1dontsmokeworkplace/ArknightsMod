using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;

namespace ArknightsMod.Content.Projectiles.Caster.Mostima;

internal static class MostimaLockArt
{
    internal const int Side = 600;
    private const string Root = "TimeLock/mostma_sk2_";
    private static readonly Color Ice = new(133, 213, 255), Violet = new(145, 130, 252),
        Gold = new(255, 208, 129), White = new(223, 244, 255);

    internal static void Draw(Vector2 center, int age, float visibility)
    {
        const float side = Side;
        const int period = MostimaClockwork.BeatTicks;
        float opening = Ease(age / 16f);
        int elapsed = Math.Max(0, age - MostimaClockwork.MoveTicks);
        float step = elapsed % period / (float)period;
        float flash = age < MostimaClockwork.MoveTicks ? 0 : MathF.Pow(1 - step, 9);
        float time = age / 60f;
        float release = 1 - visibility;
        Vector2 size = new(side);
        Vector2 at = center - Main.screenPosition;

        // The dial follows the paid S1 attacks, including their initial windup.
        using (MostimaVisuals.Begin(BlendState.NonPremultiplied))
        {
            Stamp(Root + "03", at, size, new Color(130, 155, 240), visibility * (.67f + .16f * flash));
            Stamp(Root + "05", at + new Vector2(0, -side * .19f), new Vector2(196, 234),
                Ice, opening * visibility * .51f, source: new Rectangle(0, 0, 260, 310));
            for (int j = 0; j < 4; j++)
            {
                float angle = MathHelper.PiOver2 * j + MathHelper.PiOver4;
                int phase = (j + elapsed / period) & 3;
                Stamp(Root + "13", at + angle.ToRotationVector2() * 347, new Vector2(51),
                    White, visibility * .94f, source: Tile(phase, 128));
            }
        }

        using var glow = MostimaVisuals.Begin();
        Stamp(Root + "15", at, size, Violet, visibility * (.45f + .45f * flash));
        Stamp(Root + "04", at, size, new Color(106, 146, 250), visibility * (.18f + .21f * flash));
        // Four inward-facing curtains and a fine fixed border. All motion stays local.
        for (int j = 0; j < 4; j++)
        {
            float angle = MathHelper.PiOver2 * j;
            Vector2 outward = (-Vector2.UnitY).RotatedBy(angle);
            Vector2 along = angle.ToRotationVector2();
            Vector2 edge = at + outward * (side / 2);
            float swell = .5f + .5f * MathF.Sin(time * 3 + j * 2.1f);
            float depth = 63 + 52 * swell + 75 * flash;
            Stamp(Root + "08", edge - outward * (depth * .5f), new Vector2(side, depth),
                Ice, visibility * (.61f + .25f * flash), angle);
            Stamp(Root + "10", edge - outward * 49, new Vector2(side, 101),
                Violet, visibility * (.43f + .39f * swell), angle + MathHelper.Pi);
            Stamp(Root + "09", edge - outward * 35, new Vector2(side, 90), Ice,
                visibility * (.34f + .23f * flash), angle + MathHelper.Pi);
            Main.spriteBatch.Draw(Terraria.GameContent.TextureAssets.MagicPixel.Value, edge,
                new Rectangle(0, 0, 1, 1), Ice * visibility, angle, new Vector2(.5f),
                new Vector2(side, 2f), SpriteEffects.None, 0);
            for (int k = -5; k <= 5; k++)
            {
                Vector2 mark = center + outward * 294 + along * (k * 50);
                MostimaClockwork.Line(mark, mark - outward * (k % 3 == 0 ? 16 : 7),
                    (k % 3 == 0 ? Gold : White) * visibility, 2);
            }
            Vector2 corner = edge + along * 300;
            Stamp(Root + "04", corner, new Vector2(86 + flash * 31), Ice, visibility, angle);
            Stamp(Root + "04", edge + along * (side * (step - .5f)), new Vector2(55), White, visibility, angle);
        }

        // The two original hands share a pivot. Advance once for each damage pulse.
        float beat = elapsed / period + Ease(step * 4);
        float turn = (1 - opening) * 1.35f + release * .33f;
        float longAngle = beat * MathHelper.Pi / 6f - .52f + turn;
        float shortAngle = .94f + beat * MathHelper.Pi / 72f - turn;
        float zoom = .72f + .28f * opening + .09f * flash;
        Stamp(Root + "11", at, new Vector2(143, 418) * zoom, Ice, visibility * .86f,
            longAngle, new Rectangle(88, 0, 170, 512), new Vector2(82, 175));
        Stamp(Root + "11", at, new Vector2(109, 348) * zoom, Gold, visibility * .92f,
            shortAngle, new Rectangle(267, 0, 148, 512), new Vector2(74, 219));
        Stamp(Root + "04", at, new Vector2(40 + 62 * flash), White, visibility * .78f, longAngle);

        // Four distinct glass fragments drift inside the boundary and scatter at release.
        for (int n = 0; n < 40; n++)
        {
            int j = n & 3;
            float angle = j * MathHelper.PiOver2;
            float u = (n * .618034f + time * .038f) % 1f;
            float life = (n * .371f + time * .31f) % 1f;
            Vector2 local = new((u - .5f) * 553, -286 + life * 108 - release * 109);
            Vector2 pos = at + local.RotatedBy(angle);
            float width = 9 + n % 7 * 3 + flash * 6;
            Stamp(Root + "17", pos, new Vector2(width), n % 5 == 0 ? Gold : Ice,
                visibility * MathF.Sin(MathHelper.Pi * life), angle + n + time * .52f, Tile(n / 4 % 4, 64));
        }
    }

    private static float Ease(float t) => MathHelper.SmoothStep(0, 1, Math.Clamp(t, 0, 1));
    private static Rectangle Tile(int n, int size) => new(n % 2 * size, n / 2 * size, size, size);

    private static void Stamp(string id, Vector2 pos, Vector2 size, Color tint, float opacity,
        float angle = 0f, Rectangle? source = null, Vector2? pivot = null)
    {
        Texture2D texture = MostimaMaterials.Get(id);
        Rectangle region = source ?? texture.Bounds;
        Vector2 bounds = region.Size();
        tint.A = (byte)(255 * Math.Clamp(opacity, 0, 1));
        Main.spriteBatch.Draw(texture, pos, region, tint, angle, pivot ?? bounds * .5f, size / bounds,
            SpriteEffects.None, 0);
    }
}
