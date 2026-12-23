using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;

namespace ArknightsMod.Content.NPCs.Enemy.Isharmla;

public sealed partial class IsharmlaVisuals
{
    private const int ShotRimPadding = 7;
    private static readonly Dictionary<(Texture2D, Rectangle), Texture2D> shotRims = new();
    internal static readonly Color ShotBlue = new(79, 199, 255);
    internal static readonly Color ShotIce = new(228, 249, 255);
    internal static readonly Color ShotInk = new(7, 13, 35);

    internal static void DrawReadableRail(Vector2 start, Vector2 end, Color tint,
        float strength, float width)
    {
        if (strength <= .02f) return;
        Line(start, end, ShotInk * (.93f * strength), width + 4f);
        Line(start, end, WarningColor(Color.Lerp(tint, ShotIce, .76f), .96f * strength), width);
    }

    internal static void DrawShotRim(Texture2D source, Rectangle frame, Vector2 at, Vector2 origin,
        float angle, Vector2 scale, float opacity)
    {
        if (opacity <= .01f) return;
        if (source.Format != SurfaceFormat.Color)
        {
            // Compressed native atlases can't be read back as Color[]. Still show a
            // blue edge on unusual packs without interrupting the projectile draw batch.
            SpriteBatch batch = Main.spriteBatch;
            for (int pass = 0; pass <= 1; pass++)
            for (int i = 0; i < 4; i++)
            {
                Vector2 offset = i < 2 ? Vector2.UnitX : Vector2.UnitY;
                float radius = pass == 0 ? 3.2f : 1.7f;
                Color ink = pass == 0 ? ShotInk * (.83f * opacity)
                    : Color.Lerp(ShotBlue, ShotIce, .36f) * (.91f * opacity);
                batch.Draw(source, at + offset * (i % 2 == 0 ? radius : -radius), frame,
                    ink, angle, origin, scale, SpriteEffects.None, 0);
            }
            return;
        }
        var key = (source, frame);
        if (!shotRims.TryGetValue(key, out var edge))
        {
            // Build from the sprite's real transparency, once per frame, not four offset
            // ghost sprites or a shader batch reset for every projectile in a curtain.
            var input = new Color[frame.Width * frame.Height];
            source.GetData(0, frame, input, 0, input.Length);
            int width = frame.Width + ShotRimPadding * 2, height = frame.Height + ShotRimPadding * 2;
            var edgePixels = new Color[width * height];
            int radius = ShotRimPadding;
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                int srcX = x - radius, srcY = y - radius;
                float center = (uint)srcX < frame.Width && (uint)srcY < frame.Height
                    ? input[srcY * frame.Width + srcX].A / 255f : 0;
                if (center > .97f) continue;
                float rim = 0, crest = 0, underlay = 0;
                for (int dy = Math.Max(-radius, -srcY); dy <= Math.Min(radius, frame.Height - 1 - srcY); dy++)
                for (int dx = Math.Max(-radius, -srcX); dx <= Math.Min(radius, frame.Width - 1 - srcX); dx++)
                {
                    float alpha = input[(srcY + dy) * frame.Width + srcX + dx].A / 255f;
                    if (alpha < .02f) continue;
                    float distance = MathF.Sqrt(dx * dx + dy * dy);
                    rim = Math.Max(rim, alpha * (1 - IsharmlaRules.Smooth((distance - .85f) / 2.8f)));
                    crest = Math.Max(crest, alpha * (1 - IsharmlaRules.Smooth((distance - .76f) / 1.13f)));
                    underlay = Math.Max(underlay, alpha * (1 - IsharmlaRules.Smooth((distance - 3.65f) / 1.95f)));
                }
                // Luminous ice/blue stays legible over the deep sea; a solid ink keyline
                // stays legible where a bright water projectile crosses clouds or surf.
                float lit = Math.Min(1, rim * 1.15f);
                float dark = underlay * .98f * (1 - lit);
                Vector3 rgb = Color.Lerp(ShotBlue, ShotIce, Math.Min(1, crest * 1.15f)).ToVector3() * lit
                    + ShotInk.ToVector3() * dark;
                edgePixels[y * width + x] = new Color(new Vector4(rgb, lit + dark) * (1 - center));
            }
            edge = new Texture2D(source.GraphicsDevice, width, height);
            edge.SetData(edgePixels);
            shotRims.Add(key, edge);
        }
        Main.spriteBatch.Draw(edge, at, null, Color.White * opacity, angle, origin + new Vector2(ShotRimPadding),
            scale, SpriteEffects.None, 0);
    }

    private static void ReleaseShotRims()
    {
        foreach (Texture2D rim in shotRims.Values) rim.Dispose();
        shotRims.Clear();
    }
}
