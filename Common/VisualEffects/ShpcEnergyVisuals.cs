using System;
using System.Collections.Generic;
using ArknightsMod.Content.Projectiles.Phalanx;
using ArknightsMod.Content.Projectiles.Scatterguns;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ModLoader;

namespace ArknightsMod.Common.VisualEffects;

// Local SHPC/Calamity material port. Both weapon lines share one render pass;
// no Calamity or Legends assembly is required and no global dye state is changed.
public sealed class ShpcEnergyVisuals : ModSystem
{
    internal const string Assets = "ArknightsMod/Content/Textures/ShpcEnergy/";

    private static VertexPositionColorTexture[] strip = new VertexPositionColorTexture[256];
    internal static void DrawRibbon(GraphicsDevice device, Effect effect, Texture2D texture, Projectile p,
        Color tint, float width, int limit, bool streak)
    {
        // The two sides of every joint must use exactly the same normal. Follow the
        // orbit between samples and narrow the strip before its inside edge can fold.
        const int subdivisions = 3;
        int samples = Math.Min(limit, p.oldPos.Length);
        Span<Vector2> points = stackalloc Vector2[samples + 1];
        points[0] = p.Center;
        int count = 1;
        for (int i = 0; i < samples; i++)
        {
            Vector2 saved = p.oldPos[i];
            if (saved == Vector2.Zero || !OperatorFlightVfx.Finite(saved)) break;
            Vector2 point = saved + p.Size * .5f;
            float step = Vector2.DistanceSquared(points[count - 1], point);
            if (step > 96 * 96) break;
            if (step > .01f) points[count++] = point;
        }
        if (count < 3) return;
        int last = (count - 1) * subdivisions;
        Span<Vector2> curve = stackalloc Vector2[last + 1];
        Span<float> distance = stackalloc float[last + 1];
        curve[0] = points[0];
        distance[0] = 0;
        for (int i = 0; i < count - 1; i++)
        {
            Vector2 a = points[i], b = points[i + 1];
            Vector2 start = i > 0 ? points[i - 1] : 2 * a - b;
            Vector2 end = i + 2 < count ? points[i + 2] : 2 * b - a;
            for (int sub = 1; sub <= subdivisions; sub++)
            {
                int j = i * subdivisions + sub;
                curve[j] = Vector2.CatmullRom(start, a, b, end, sub / (float)subdivisions);
                distance[j] = distance[j - 1] + Vector2.Distance(curve[j - 1], curve[j]);
            }
        }

        float length = distance[last];
        if (length < .5f) return;
        if (strip.Length < 2 * (last + 1)) Array.Resize(ref strip, 2 * (last + 1));
        float opacity = 1f;
        float bendLimit = width;
        for (int i = 0; i <= last; i++)
        {
            Vector2 a = curve[Math.Max(i - 1, 0)], b = curve[i], c = curve[Math.Min(i + 1, last)];
            Vector2 tangent = (c - a).SafeNormalize(Vector2.UnitX);
            Vector2 normal = new(-tangent.Y, tangent.X);
            if (i > 0 && i < last)
            {
                Vector2 turn = (c - b).SafeNormalize(tangent) - (b - a).SafeNormalize(tangent);
                float radius = .5f * Vector2.Distance(a, c) / Math.Max(.001f, turn.Length());
                bendLimit = Math.Min(radius * .78f, bendLimit + Vector2.Distance(a, b));
            }
            float t = distance[i] / length;
            float size = Math.Min(bendLimit, RibbonWidth(t, Math.Min(width, length * .46f), streak));
            Vector2 center = b - Main.screenPosition;
            Color color = tint * ((1 - t) * opacity);
            strip[i * 2] = new(new Vector3(center - normal * size, 0), color, new Vector2(t, 0));
            strip[i * 2 + 1] = new(new Vector3(center + normal * size, 0), color, new Vector2(t, 1));
        }
        effect.Parameters["uStreakOnly"].SetValue(streak ? 1f : 0f);
        effect.Parameters["uStreak"].SetValue(texture);
        foreach (EffectPass pass in effect.CurrentTechnique.Passes)
        {
            pass.Apply(); device.DrawUserPrimitives(PrimitiveType.TriangleStrip, strip, 0, last * 2);
        }
    }
    internal static float RibbonWidth(float t, float width, bool streak) => streak
        ? MathF.Sin((1 - t) * MathHelper.PiOver2) * width
        : width * (1 - t) * (1 - .18f * t);
    internal static void Bloom(Vector2 point, Vector2 size, Color color, float rotation = 0)
    {
        color.A = 0;
        PhalanxVisuals.Sprite(ModContent.Request<Texture2D>(Assets + "BloomCircle").Value,
            point - Main.screenPosition, size, color, rotation);
    }
}
