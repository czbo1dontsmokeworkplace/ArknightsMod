using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;

namespace ArknightsMod.Content.Astrology;

internal sealed partial class AstesiaChart
{
    private static void DrawChart(SpriteBatch b, Rectangle panel, Vector2 center, StarProgress progress, int hover)
    {
        b.End();
        b.Begin(SpriteSortMode.Deferred, BlendState.Additive, SamplerState.LinearClamp,
            DepthStencilState.None, RasterizerState.CullNone, null, chartMatrix);
        DrawCelestialBackdrop(b, panel, center);
        float clock = Main.GlobalTimeWrappedHourly;
        for (int i = 0; i < StarProgress.Count; i++)
        {
            int parent = StarProgress.Parent(i);
            Vector2 start = parent < 0 ? center : center + Positions[parent];
            Vector2 end = center + Positions[i];
            Color ink = Hues[i / StarProgress.PathSize];
            bool bright = progress.Has(i);
            bool ready = progress.CanBuy(i);
            bool spine = i % StarProgress.PathSize <= StarProgress.Capstone;
            Vector2 direction = (end - start).SafeNormalize(Vector2.Zero);
            DrawGalaxiaLine(b, start + direction * 8, end - direction * 8, bright ? ink :
                Color.Lerp(Dormant, ink, ready ? .65f : .18f),
                (bright ? .45f : .24f) * (spine ? 1.22f : 1f));
            if (bright)
            {
                float travel = (clock * .32f + i * .173f) % 1f;
                DrawGalaxiaSparkle(b, Vector2.Lerp(start, end, Ease(travel)), Color.White, ink, .11f, 70 + i);
            }
        }
        DrawGalaxiaSparkle(b, center, Color.White, Lit, .86f, 61);
        Texture2D ring = Art("BloomRing");
        for (int i = 0; i < StarProgress.Count; i++)
        {
            Vector2 at = center + Positions[i];
            bool lit = progress.Has(i), ready = progress.CanBuy(i);
            Color hue = Hues[i / StarProgress.PathSize];
            Color ink = lit ? Color.Lerp(hue, Lit, .35f) : ready ? hue : Color.Lerp(Dormant, hue, .32f);
            float scale = lit ? .64f : ready ? .54f : .41f;
            int slot = i % StarProgress.PathSize;
            bool crown = slot == StarProgress.Capstone;
            bool tip = StarProgress.Tip(slot);
            DrawGalaxiaSparkle(b, at, lit ? Color.White : Color.Lerp(ink, Color.White, .38f), ink,
                scale * (crown ? 1.27f : tip ? 1.10f : 1f), i);
            if (tip || crown || hover == i)
            {
                float size = crown ? 49 : 32;
                b.Draw(ring, at, null, ink * (opacity * (lit ? .94f : .63f)), -clock * .45f, ring.Size() * .5f,
                    size / ring.Width, SpriteEffects.None, 0);
                if (crown)
                    b.Draw(ring, at, null, Lit * (.63f * opacity), clock * .38f, ring.Size() * .5f,
                        29f / ring.Width, SpriteEffects.None, 0);
                if (hover == i)
                    b.Draw(ring, at, null, Color.White * (.80f * opacity), clock * .54f, ring.Size() * .5f,
                        (50f + 3f * MathF.Sin(clock * 4f)) / ring.Width, SpriteEffects.None, 0);
            }
        }
        b.End();
        b.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp,
            DepthStencilState.None, RasterizerState.CullNone, null, chartMatrix);
        for (int path = 0; path < StarProgress.Paths; path++)
        {
            string label = Text("Path." + (StarPath)path) + "  " + progress.InPath(path) + "/" + StarProgress.PathSize;
            Color color = progress.InPath(path) == StarProgress.PathSize ? Lit : Hues[path];
            float scale = Math.Min(.78f, 134f / FontAssets.MouseText.Value.MeasureString(label).X);
            DrawCenteredText(b, label, center + Headings[path], color, scale);
        }
    }

    private static void SpawnConstellationFlare() {
        flareStart = Main.GlobalTimeWrappedHourly;
        for (int i = 0; i < flareRotations.Length; i++) flareRotations[i] = Main.rand.NextFloat(MathHelper.TwoPi);
    }

    private static void DrawNightVeil(SpriteBatch batch, Vector2 size) {
        // Fade into the actual world at the lower edge rather than covering it with a panel.
        // A softly feathered sky works even when the player is inside a roofed base.
        var pixel = TextureAssets.MagicPixel.Value;
        int w = (int)size.X + 2, h = (int)(size.Y * .94f);
        for (int band = 0; band < 24; band++) {
            float y = band / 24f;
            float a = 1f - Ease(MathHelper.Clamp((y - .42f) / .58f, 0f, 1f));
            int top = band * h / 24, bottom = (band + 1) * h / 24;
            batch.Draw(pixel, new Rectangle(0, top, w, bottom - top), new Color(9, 12, 37) * (opacity * a * .76f));
        }
    }

    private static void DrawCelestialBackdrop(SpriteBatch spriteBatch, Rectangle panel, Vector2 center)
    {
        Texture2D bloomTexture = Art("BloomCircle");
        Texture2D starTexture = Art("Sparkle");
        float breath = 0.5f + 0.5f * (float)Math.Sin(Main.GlobalTimeWrappedHourly * 0.72f);

        // Three broad, transparent blooms read as a drifting nebula without becoming a new container.
        spriteBatch.Draw(bloomTexture, center + new Vector2(-84f, -18f), null, new Color(48, 66, 180) * (opacity * (0.13f + breath * 0.045f)), 0f, bloomTexture.Size() * 0.5f, new Vector2(2.85f, 2.05f), SpriteEffects.None, 0f);
        spriteBatch.Draw(bloomTexture, center + new Vector2(154f, 52f), null, new Color(142, 81, 210) * (opacity * (0.10f + (1f - breath) * 0.04f)), 0f, bloomTexture.Size() * 0.5f, new Vector2(2.15f, 1.55f), SpriteEffects.None, 0f);
        spriteBatch.Draw(bloomTexture, center + new Vector2(-18f, 112f), null, Lit * (opacity * (0.048f + breath * 0.022f)), 0f, bloomTexture.Size() * 0.5f, new Vector2(1.5f, 0.95f), SpriteEffects.None, 0f);

        // A deterministic field of tiny points gives the constellation depth while staying calm and clean.
        for (int i = 0; i < 24; i++)
        {
            float x = panel.X + 42f + Hash01(i * 37 + 11) * (panel.Width - 84f);
            float y = panel.Y + 82f + Hash01(i * 53 + 29) * (panel.Height - 172f);
            float twinkle = 0.5f + 0.5f * (float)Math.Sin(Main.GlobalTimeWrappedHourly * (0.9f + Hash01(i * 71 + 5) * 1.2f) + i * 1.71f);
            float scale = 0.055f + Hash01(i * 97 + 17) * 0.07f;
            Color color = Color.Lerp(new Color(110, 145, 255), new Color(224, 207, 255), Hash01(i * 43 + 3));
            Vector2 position = new(x, y);

            spriteBatch.Draw(bloomTexture, position, null, color * (opacity * (0.10f + twinkle * 0.08f)), 0f, bloomTexture.Size() * 0.5f, scale * 0.72f, SpriteEffects.None, 0f);
            spriteBatch.Draw(starTexture, position, null, color * (opacity * (0.18f + twinkle * 0.22f)), i * 0.83f, starTexture.Size() * 0.5f, scale, SpriteEffects.None, 0f);
        }
    }

    private static void DrawGalaxiaSparkle(SpriteBatch spriteBatch, Vector2 position, Color color, Color bloom, float scale, int index)
    {
        Texture2D starTexture = Art("Sparkle");
        Texture2D bloomTexture = Art("BloomCircle");
        float properBloomSize = (float)starTexture.Height / bloomTexture.Height;
        float pulse = opacity * (0.78f + 0.22f * (float)Math.Sin(Main.GlobalTimeWrappedHourly * 3.1f + index * 0.83f));
        if (flareStart >= 0f && index < flareRotations.Length) {
            float age = Main.GlobalTimeWrappedHourly - flareStart;
            if (age < 0f) age += 3600f;
            if (age < .48f) {
                float peak = MathF.Sin(MathHelper.Pi * age / .48f);
                pulse = Math.Min(1f, pulse + peak * .35f);
                position += new Vector2(MathF.Cos(flareRotations[index]), MathF.Sin(flareRotations[index])) * (peak * 2f);
                scale *= 1f + peak * .26f;
            }
        }
        float rotation = Main.GlobalTimeWrappedHourly * (0.85f + index * 0.03f) + index * 0.71f;

        // Matches GenericSparkle.CustomDraw: bloom, offset star layer, then its sharp core.
        spriteBatch.Draw(bloomTexture, position, null, bloom * pulse * 0.5f, 0f, bloomTexture.Size() * 0.5f, scale * 3f * properBloomSize, SpriteEffects.None, 0f);
        spriteBatch.Draw(starTexture, position, null, color * pulse * 0.5f, rotation + MathHelper.PiOver4, starTexture.Size() * 0.5f, scale * 0.75f, SpriteEffects.None, 0f);
        spriteBatch.Draw(starTexture, position, null, color * pulse, rotation, starTexture.Size() * 0.5f, scale, SpriteEffects.None, 0f);
    }

    private static void DrawGalaxiaLine(SpriteBatch spriteBatch, Vector2 start, Vector2 end, Color color, float thickness)
    {
        color *= opacity;
        Vector2 lineVector = end - start;
        if (lineVector.LengthSquared() <= 0.01f)
            return;

        Texture2D lineTexture = Art("BloomLine");
        float rotation = lineVector.ToRotation() + MathHelper.PiOver2;
        Vector2 origin = new(lineTexture.Width * 0.5f, lineTexture.Height);
        Vector2 scale = new(thickness, lineVector.Length() / lineTexture.Height);
        spriteBatch.Draw(lineTexture, start, null, color, rotation, origin, scale, SpriteEffects.None, 0f);

        // BloomLineVFX draws this matching cap at both endpoints.
        Texture2D capTexture = Art("BloomLineCap");
        Vector2 capOrigin = new(capTexture.Width * 0.5f, capTexture.Height);
        Vector2 capScale = new(thickness, thickness);
        spriteBatch.Draw(capTexture, start, null, color, rotation + MathHelper.Pi, capOrigin, capScale, SpriteEffects.None, 0f);
        spriteBatch.Draw(capTexture, end, null, color, rotation, capOrigin, capScale, SpriteEffects.None, 0f);
    }

    private static float Hash01(int seed)
    {
        uint value = (uint)seed;
        value ^= value << 13;
        value ^= value >> 17;
        value ^= value << 5;
        return (value & 0x00FFFFFF) / 16777215f;
    }

    private static void DrawCenteredText(SpriteBatch spriteBatch, string text, Vector2 center, Color color, float scale)
    {
        Vector2 size = FontAssets.MouseText.Value.MeasureString(text) * scale;
        Utils.DrawBorderString(spriteBatch, text, center - size * 0.5f, color * opacity, scale);
    }
}
