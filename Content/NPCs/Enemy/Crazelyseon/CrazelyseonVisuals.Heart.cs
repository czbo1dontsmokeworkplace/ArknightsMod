using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.ModLoader;
using Terraria.UI;
using static ArknightsMod.Content.NPCs.Enemy.Crazelyseon.Crazelyseon;

namespace ArknightsMod.Content.NPCs.Enemy.Crazelyseon;

public sealed partial class CrazelyseonVisuals
{
    private const string HeartAudio = "ArknightsMod/Assets/Sounds/Crazelyseon/";
    private static readonly SoundStyle Pull = new(HeartAudio + "HeartPull") { Volume = .69f, MaxInstances = 1 };
    private static readonly SoundStyle Shatter = new(HeartAudio + "HeartShatter") { Volume = .85f, MaxInstances = 1 };
    private const int AshTail = 86;
    private int heartSerial;
    private bool pulled, shattered;

    // Crossings are latched per encounter, independent of draw calls, skips,
    // and corrections to the networked beat. Never replay on a late join.
    private void HeartCues(Crazelyseon boss)
    {
        if (FinaleFor(Main.LocalPlayer) != boss) return;
        if (heartSerial != boss.Serial)
        {
            heartSerial = boss.Serial;
            pulled = shattered = false;
        }
        float t = boss.HeartBeat;
        if (!pulled)
        {
            pulled = true;
            if (t < 7) SoundEngine.PlaySound(Pull);
        }
        if (shattered || t < HeartBreak) return;
        shattered = true;
        if (t >= HeartBreak + 7) return;
        SoundEngine.PlaySound(Shatter);
        Strike(Main.LocalPlayer.Center, new Vector2(.21f, -1), 7.15f, 1.24f);
    }

    public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers)
    {
        if (FinaleFor(Main.LocalPlayer) is not { HeartBeat: < HeartBreak + AshTail }) return;
        int index = layers.FindIndex(l => l.Name == "Vanilla: Resource Bars");
        layers.Insert(index < 0 ? layers.Count : index + 1, new LegacyGameInterfaceLayer(
            "ArknightsMod: Shattered life", DrawHeart, InterfaceScaleType.UI));
    }

    private static float Ease(float age, float start, float end) => Smooth((age - start) / (end - start));

    internal static void DrawArrival(SpriteBatch batch, CrazelyseonHearts hearts,
        Texture2D plate, Vector2 screen, float beat, float scale)
    {
        Vector2 middle = screen * .5f;
        Vector2 corner = new(screen.X - plate.Width, 0);
        if (hearts.HasCaption && beat < 12)
            batch.Draw(plate, corner, CrazelyseonHearts.Caption, Color.White * CrazelyseonHearts.CaptionFade(beat));

        Vector2 source = corner + hearts.Pivot;
        // One monotone curve drives both coordinates. Land level, then
        // hold the captured bar still before either boss destroys it.
        float t = MathHelper.Clamp(beat / 49f, 0, 1);
        float travel = t * t * t * (10 + t * (-15 + 6 * t));
        batch.Draw(plate, Vector2.Lerp(source, middle, travel), hearts.Bar, Color.White,
            0, hearts.Pivot, MathHelper.Lerp(1, scale, travel), SpriteEffects.None, 0);
    }

    private bool DrawHeart()
    {
        if (Main.hideUI || Main.mapFullscreen || FinaleFor(Main.LocalPlayer) is not { } boss) return true;
        float beat = Math.Max(0, boss.HeartBeat);
        float elapsed = beat - HeartBreak;
        if (elapsed >= AshTail) return true;
        var hearts = ModContent.GetInstance<CrazelyseonHearts>();
        var plate = hearts.ImageFor(boss.Serial);
        SpriteBatch batch = Main.spriteBatch;
        GraphicsDevice g = batch.GraphicsDevice;
        Prepare(g);

        Vector2 screen = new(Main.screenWidth, Main.screenHeight);
        Vector2 middle = screen * .5f;
        float unit = Math.Min(screen.Y / 950f, screen.X / 1550f);
        float dim = Ease(beat, 0, 30) * (1 - Ease(elapsed, 9, 57));
        batch.Draw(blank, middle, null, new Color(2, 2, 12) * (.54f * dim),
            0, Vector2.One, screen * .5f, SpriteEffects.None, 0);

        float scale = 1.96f * unit;
        if (elapsed < 0)
        {
            if (plate != null)
            {
                DrawArrival(batch, hearts, plate, screen, beat, scale);
                // Briefly overexpose the still-intact hearts at the point of impact.
                float flare = Ease(elapsed, -4, 0);
                if (flare > 0)
                    batch.Draw(plate, middle, hearts.Bar, new Color(255, 213, 181, 0) * flare,
                        0, hearts.Pivot, scale, SpriteEffects.None, 0);
            }
            return true;
        }
        if (plate != null) hearts.DrawAsh(batch, blank, middle, elapsed, scale);
        if (elapsed >= 23) return true;

        // A short shock front, then the heavier fragments over the ash.
        batch.End();
        var old = g.Textures[1];
        var sample = g.SamplerStates[1];
        batch.Begin(SpriteSortMode.Immediate, BlendState.AlphaBlend, SamplerState.LinearClamp,
            DepthStencilState.None, RasterizerState.CullNone, null, Main.UIScaleMatrix);
        try
        {
            g.Textures[1] = noise;
            g.SamplerStates[1] = SamplerState.LinearWrap;
            Vector2 world = middle + Main.screenPosition;
            Rupture(batch, world, -.07f, 1140 * unit, .54f, elapsed / 15f, Ice, 1.23f, 6, true);
            DrawSplinters(batch, world, 0, elapsed / 24, 58, 540 * unit, 4, true);
        }
        finally
        {
            batch.End();
            g.Textures[1] = old;
            g.SamplerStates[1] = sample;
            batch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, Main.DefaultSamplerState,
                DepthStencilState.None, Main.Rasterizer, null, Main.UIScaleMatrix);
        }
        return true;
    }
}
