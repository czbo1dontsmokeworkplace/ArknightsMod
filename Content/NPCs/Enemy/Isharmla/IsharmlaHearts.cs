using System;
using System.Collections.Generic;
using ArknightsMod.Content.NPCs.Enemy.Crazelyseon;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ModLoader;
using Terraria.UI;
using EchoBoss = ArknightsMod.Content.NPCs.Enemy.Crazelyseon.Crazelyseon;

namespace ArknightsMod.Content.NPCs.Enemy.Isharmla;

[Autoload(Side = ModSide.Client)]
public sealed class IsharmlaHearts : ModSystem
{
    private const int PullTicks = IsharmlaFinale.PullTicks;
    private const int SweepTicks = IsharmlaFinale.SweepTicks;
    private const int DrainTicks = IsharmlaFinale.DrainTicks;
    internal static float PullBeat(int elapsed) =>
        elapsed * (float)EchoBoss.HeartBreak / PullTicks;

    public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers)
    {
        if (IsharmlaFinale.For(Main.LocalPlayer) is not { } boss ||
            IsharmlaFinale.Elapsed(boss) >= IsharmlaFinale.DissolveTicks) return;
        int index = layers.FindIndex(l => l.Name == "Vanilla: Resource Bars");
        layers.Insert(index < 0 ? layers.Count : index + 1, new LegacyGameInterfaceLayer(
            "ArknightsMod: Ebbing life", DrawLife, InterfaceScaleType.UI));
    }

    private static bool DrawLife()
    {
        if (Main.hideUI || Main.mapFullscreen || IsharmlaFinale.For(Main.LocalPlayer) is not { } boss) return true;
        var hearts = ModContent.GetInstance<CrazelyseonHearts>();
        var plate = hearts.ImageFor(boss.Encounter, water: true);
        if (plate == null) return true;
        int elapsed = Math.Max(0, IsharmlaFinale.Elapsed(boss));
        Vector2 screen = new(Main.screenWidth, Main.screenHeight);
        float scale = 1.96f * Math.Min(screen.Y / 950f, screen.X / 1550f);
        if (elapsed < PullTicks)
            CrazelyseonVisuals.DrawArrival(Main.spriteBatch, hearts, plate, screen, PullBeat(elapsed), scale);
        else if (elapsed < IsharmlaFinale.DissolveTicks)
            Melt(hearts, plate, screen * .5f, scale, elapsed - PullTicks);
        return true;
    }

    private static float Ease(float t, float from, float to) => IsharmlaRules.Smooth((t - from) / (to - from));

    private static void Melt(CrazelyseonHearts hearts, Texture2D plate, Vector2 center, float scale, float t)
    {
        var batch = Main.spriteBatch;
        ReadOnlySpan<Color> texels = hearts.ReadLifePixels();
        int left = hearts.FirstColumn, right = hearts.EndColumn;
        if (left >= right) return;

        int width = hearts.Bar.Width;
        Vector2 pivot = hearts.Pivot;
        float step = (right - left) / (float)SweepTicks;
        int cut = Math.Min(right, left + (int)MathF.Ceiling(t * step));
        // One draw keeps the intact side pixel-identical to the captured HUD.
        if (cut < right)
        {
            Rectangle intact = new(cut, 0, right - cut, hearts.Bar.Height);
            batch.Draw(plate, center, intact, Color.White, 0, pivot - new Vector2(cut, 0),
                scale, SpriteEffects.None, 0);
        }

        Texture2D glow = IsharmlaVisuals.Glow;
        Texture2D pixel = TextureAssets.MagicPixel.Value;
        Vector2 origin = pixel.Size() * .5f;
        Vector2 unit = new Vector2(scale) / pixel.Size();
        Color foam = new(193, 248, 255), deep = new(9, 92, 172);

        // Only the narrow moving edge needs individual heart pixels. Each
        // column turns to water in place and drains into the nearest rivulet.
        int first = Math.Max(left, left + (int)MathF.Floor((t - 20) * step));
        for (int x = first; x < cut; x++)
        {
            float age = t - (x - left) / step;
            float gather = Ease(age, 2, 16);
            float opacity = 1 - Ease(age, 12, 20);
            float dx = x + .5f - pivot.X;
            float crest = 19 + 3 * MathF.Sin(dx * .19f + age * .17f) + age * .46f;
            float wash = Ease(age, 0, 5);
            for (int i = x; i < texels.Length; i += width)
            {
                Color original = texels[i];
                if (original.A < 12) continue;
                float dy = i / width + .5f - pivot.Y;
                float y = MathHelper.Lerp(dy, crest, gather);
                Color tint = Color.Lerp(deep, foam, original.R / 255f) * (original.A / 255f);
                batch.Draw(pixel, center + new Vector2(dx, y) * scale, null,
                    Color.Lerp(original, tint, wash) * opacity, 0, origin, unit * 1.08f, SpriteEffects.None, 0);
            }
        }

        // The head and tail leave the bar at different times. Sample a
        // continuous stream between them, thinning it as gravity stretches it.
        int lanes = Math.Max(1, (right - left + 11) / 12);
        for (int i = 0; i < lanes; i++)
        {
            float u = (i + .5f) / lanes;
            float age = t - u * SweepTicks;
            if (age <= 0 || age >= DrainTicks) continue;
            float phase = i * 2.4f;
            float x = MathHelper.Lerp(left, right, u) - pivot.X;
            float fade = Ease(age, 6, 15) * (1 - Ease(age, 63, DrainTicks));
            float acceleration = .035f + .009f * MathF.Sin(phase);
            float span = 14 + 5 * MathF.Cos(phase);
            if (fade > 0)
            {
                for (int j = 0; j <= 22; j++)
                {
                    float f = j / 22f;
                    float fall = MathF.Max(0, age - 11 - span * f);
                    float y = 24 + fall * (.45f + fall * acceleration);
                    float drift = 3.5f * MathF.Sin(phase + fall * .077f) + fall * .052f * MathF.Cos(phase);
                    Vector2 p = center + new Vector2(x + drift, y) * scale;
                    float radius = (8 + 3 * MathF.Cos(phase + f * 5)) * (1 - .52f * Ease(fall, 0, 46));
                    float alpha = fade * (1 - Ease(f, .64f, 1)) * (.7f + .3f * MathF.Cos(phase + f * 8));
                    Vector2 size = new Vector2(radius * 2.2f, 19 + fall * .16f) * scale / glow.Size();
                    batch.Draw(glow, p, null, new Color(16, 140, 226, 138) * alpha,
                        0, glow.Size() * .5f, size, SpriteEffects.None, 0);
                    batch.Draw(glow, p - Vector2.UnitX * scale, null, new Color(158, 246, 255, 65) * alpha,
                        0, glow.Size() * .5f, size * new Vector2(.32f, .77f), SpriteEffects.None, 0);
                }
            }

            // Bubbles detach where each section liquefies and rise against the flow.
            for (int b = 0; b < 2; b++)
            {
                float lift = age - 4 - b * 13;
                if (lift <= 0 || lift >= 69) continue;
                int gore = 412 + (i + b) % 3;
                if (TextureAssets.Gore[gore]?.IsLoaded != true) Main.instance.LoadGore(gore);
                Texture2D bubble = TextureAssets.Gore[gore].Value;
                float a = phase + b * 1.85f;
                float lateral = x + 6 * MathF.Sin(a + lift * .12f) + .12f * lift * MathF.Cos(a);
                float rise = lift * (1.05f + .35f * MathF.Cos(a) + lift * .009f);
                float opacity = Ease(lift, 0, 6) * (1 - Ease(lift, 44, 69));
                batch.Draw(bubble, center + new Vector2(lateral, 13 - rise) * scale, null,
                    new Color(179, 238, 255) * opacity, 0, bubble.Size() * .5f,
                    scale * (.35f + .15f * MathF.Sin(a)), SpriteEffects.None, 0);
            }
        }
    }
}
