using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ModLoader;
using ReLogic.Content;

namespace ArknightsMod.Content.NPCs.Enemy.Isharmla;

public sealed partial class IsharmlaVisuals : ModSystem
{
    public static readonly Color Cyan = new(0, 158, 255), Gold = new(255, 176, 46);
    public static readonly Color Abyss = new(3, 17, 72), Azure = new(0, 72, 230), Crest = new(35, 240, 255);
    private static Effect material;
    internal const float WarningBrightness = 2.5f;
    private static Texture2D glow, ring, chargeStrip, chargeRim;
    private static Texture2D shaderSurface;
    internal static Texture2D ShaderSurface => shaderSurface ??= ModContent.Request<Texture2D>(
        "ArknightsMod/Assets/null", AssetRequestMode.ImmediateLoad).Value;
    private static bool failed;
    private static readonly Dictionary<string, Texture2D> artCache = new();
    internal static float? ClockOverride;
    public static float Clock => ClockOverride ?? Main.GlobalTimeWrappedHourly;
    public static Texture2D Art(string name)
    {
        if (!artCache.TryGetValue(name, out var texture))
        {
            string path = name.StartsWith("ArknightsMod/", StringComparison.Ordinal) ? name : Isharmla.Root + name;
            artCache[name] = texture = ModContent.Request<Texture2D>(path, AssetRequestMode.ImmediateLoad).Value;
        }
        return texture;
    }
    public static Texture2D Glow
    {
        get
        {
            if (glow != null) return glow;
            glow = new Texture2D(Main.instance.GraphicsDevice, 64, 64);
            Color[] pixels = new Color[4096];
            for (int y = 0; y < 64; y++) for (int x = 0; x < 64; x++)
            {
                float radius = Vector2.Distance(new Vector2(x, y), new Vector2(31.5f)) / 31.5f;
                float alpha = MathF.Pow(Math.Max(0, 1 - radius), 2);
                pixels[y * 64 + x] = Color.White * alpha;
            }
            glow.SetData(pixels); return glow;
        }
    }
    public static Texture2D RingTexture
    {
        get
        {
            if (ring != null) return ring;
            ring = new Texture2D(Main.instance.GraphicsDevice, 160, 160); Color[] pixels = new Color[25600];
            for (int y = 0; y < 160; y++) for (int x = 0; x < 160; x++)
            {
                float r = Vector2.Distance(new Vector2(x, y), new Vector2(79.5f));
                float a = Math.Max(0, 1 - Math.Abs(r - 72) / 5);
                pixels[y * 160 + x] = Color.White * a;
            }
            ring.SetData(pixels); return ring;
        }
    }
    // Solid lines can saturate at the final pixel. Textured warnings need the
    // extra RGB after sampling, so a faint texel can still get the full gain.
    internal static Color WarningColor(Color color, float strength) =>
        new(new Vector4(color.ToVector3() * (strength * WarningBrightness), color.A / 255f * strength));

    internal static void DrawWarningSprite(Texture2D texture, Vector2 position, Rectangle? source,
        Color tint, float opacity, float rotation, Vector2 origin, Vector2 scale)
        => DrawEmissiveSprite(texture, position, source, tint, opacity, rotation, origin, scale, WarningBrightness);

    internal static void DrawEmissiveSprite(Texture2D texture, Vector2 position, Rectangle? source,
        Color tint, float opacity, float rotation, Vector2 origin, Vector2 scale, float gain)
    {
        if (opacity <= 0f) return;
        var batch = Main.spriteBatch;
        batch.Draw(texture, position, source, tint * opacity, rotation, origin, scale, SpriteEffects.None, 0);
        // Under premultiplied AlphaBlend, zero alpha adds light without dimming the background.
        // Only the two rims of a charge strip emit extra light, never its wash or dark casing.
        Texture2D emission = texture == chargeStrip ? chargeRim : texture;
        tint.A = 0;
        for (float extra = opacity * (gain - 1f); extra > 0; extra -= 1f)
            batch.Draw(emission, position, source, tint * Math.Min(extra, 1f), rotation, origin, scale, SpriteEffects.None, 0);
    }

    internal static Texture2D ChargeStrip
    {
        get
        {
            if (chargeStrip != null) return chargeStrip;
            const int width = 192, height = 96;
            Color[] pixels = new Color[width * height], rims = new Color[width * height];
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    float u = x / (width - 1f), v = Math.Abs(y * 2f / (height - 1f) - 1f);
                    float end = IsharmlaRules.Smooth(u * 14) * IsharmlaRules.Smooth((1 - u) * 11);
                    float rim = MathF.Exp(-MathF.Pow((v - .87f) / .025f, 2));
                    float casing = MathF.Exp(-MathF.Pow((v - .87f) / .075f, 2));
                    float inner = MathF.Exp(-MathF.Pow((v - .71f) / .22f, 2));
                    float currents = .76f + .24f * MathF.Sin(u * 22 - v * 7);
                    float wash = (.078f + .30f * inner * currents) * (1 - IsharmlaRules.Smooth((v - .89f) / .11f));
                    float lit = Math.Min(1, wash + .94f * rim);
                    float dark = casing * .96f * (1 - lit);
                    Vector3 light = Color.Lerp(new Color(83, 151, 235), Color.White,
                        MathHelper.Clamp(.35f * inner + rim, 0, 1)).ToVector3() * lit;
                    Vector3 rgb = light + ShotInk.ToVector3() * dark;
                    rims[y * width + x] = new Color(light * (end * IsharmlaRules.Smooth(rim * 1.15f)));
                    pixels[y * width + x] = new Color(new Vector4(rgb, lit + dark) * end);
                }
            chargeStrip = new Texture2D(Main.instance.GraphicsDevice, width, height);
            chargeStrip.SetData(pixels);
            chargeRim = new Texture2D(Main.instance.GraphicsDevice, width, height);
            chargeRim.SetData(rims);
            return chargeStrip;
        }
    }
    public override void Unload()
    {
        var fx = material; var g = glow; var r = ring; var strip = chargeStrip; var rim = chargeRim;
        material = null; glow = ring = chargeStrip = chargeRim = shaderSurface = null; failed = false; artCache.Clear(); ClockOverride = null;
        var beam = beamAdditive; beamAdditive = null;
        TidalParticles.Clear();
        if (!Main.dedServ) Main.QueueMainThreadAction(() => { beam?.Dispose(); fx?.Dispose(); g?.Dispose(); r?.Dispose(); strip?.Dispose(); rim?.Dispose(); IsharmlaDragonRim.Unload(); ReleaseShotRims(); ReleaseVoiceMaterials(); TidalParticles.DisposeTextures(); });
    }
    public override void OnWorldUnload() => TidalParticles.Clear();
    private static void EnsureEffect()
    {
        if (material != null || failed || Main.dedServ) return;
        try { material = new Effect(Main.instance.GraphicsDevice, ModContent.GetInstance<IsharmlaVisuals>().Mod.GetFileBytes("Assets/Effects/IsharmlaTide.fxc")); }
        catch (Exception e) { failed = true; ModContent.GetInstance<IsharmlaVisuals>().Mod.Logger.Warn("Isharmla water material unavailable: " + e.Message); }
    }
    public static void Orb(Vector2 center, Vector2 radius, Color color) => Main.spriteBatch.Draw(Glow, center - Main.screenPosition,
        null, color, 0, new Vector2(32), radius / 25, SpriteEffects.None, 0);
    public static void Line(Vector2 from, Vector2 to, Color color, float width)
    {
        Vector2 delta = to - from;
        Main.spriteBatch.Draw(TextureAssets.MagicPixel.Value, from - Main.screenPosition, new Rectangle(0, 0, 1, 1), color, delta.ToRotation(),
            new Vector2(0, .5f), new Vector2(delta.Length(), width), SpriteEffects.None, 0);
    }
    public static void Ring(Vector2 center, float radius, Color color, float width = 2)
    {
        Vector2 previous = center + new Vector2(radius, 0);
        for (int i = 1; i <= 64; i++)
        {
            Vector2 next = center + (i * MathHelper.TwoPi / 64).ToRotationVector2() * radius;
            Line(previous, next, color, width); previous = next;
        }
    }
    public static void DrawHuman(SpriteBatch batch, Isharmla boss, Vector2 screen)
        => IsharmlaPresentation.DrawHuman(batch, boss, screen);
    public static void DrawDragonPart(SpriteBatch batch, string art, Vector2 center, Vector2 origin, float rotation,
        float scale, TideStage stage, float opacity, Vector2 screen, bool mirrored = false, float whiteGlow = 0f)
    {
        Texture2D texture = Art(art);
        Color tint = stage >= TideStage.Covenant ? Color.Lerp(Color.White, new Color(145, 238, 255), .25f) : Color.White;
        var effects = mirrored ? SpriteEffects.FlipVertically : SpriteEffects.None;
        origin = IsharmlaRules.SpriteOrigin(origin, texture.Height, mirrored);
        batch.Draw(texture, center - screen, null, tint * opacity, rotation, origin, scale, effects, 0);
        IsharmlaDragonRim.DrawWhiteLayer(batch, texture, center - screen, origin, rotation, scale, effects, whiteGlow * opacity);
        if (stage >= TideStage.Covenant)
        {
            EnsureEffect(); if (material == null) return;
            material.Parameters["uTime"].SetValue(Clock);
            material.Parameters["uImage"].SetValue(texture);
            material.Parameters["uStrength"].SetValue(stage == TideStage.LastSong ? 1f : stage == TideStage.LastTide ? .65f : .28f);
            material.CurrentTechnique = material.Techniques["Hull"];
            batch.End();
            batch.Begin(SpriteSortMode.Immediate, BlendState.AlphaBlend, SamplerState.PointClamp, DepthStencilState.None,
                RasterizerState.CullNone, material, Main.GameViewMatrix.TransformationMatrix);
            batch.Draw(texture, center - screen, null, (stage == TideStage.LastSong ? Gold : Cyan) * opacity, rotation, origin, scale, effects, 0);
            SetDragonSampling(batch, SamplerState.PointClamp);
        }
    }
    public static void DrawWaterMaterial(Vector2 from, Vector2 to, float width, Color color, string technique = "Water")
    {
        EnsureEffect(); if (material == null) return;
        material.Parameters["uTime"].SetValue(Clock);
        material.Parameters["uSize"].SetValue(new Vector2(Vector2.Distance(from, to), width));
        material.Parameters["uDetail"].SetValue(Art("ParticleAtlasV2"));
        material.Parameters["uStrength"].SetValue(1f); material.CurrentTechnique = material.Techniques[technique];
        var batch = Main.spriteBatch; Vector2 delta = to - from;
        batch.End();
        batch.Begin(SpriteSortMode.Immediate, BlendState.AlphaBlend, SamplerState.LinearClamp, DepthStencilState.None,
            RasterizerState.CullNone, material, Main.GameViewMatrix.TransformationMatrix);
        Texture2D pixel = TextureAssets.MagicPixel.Value;
        material.Parameters["uImage"].SetValue(pixel);
        batch.Draw(pixel, from - Main.screenPosition, null, color, delta.ToRotation(),
            new Vector2(0, pixel.Height * .5f), new Vector2(delta.Length() / pixel.Width, width / pixel.Height), SpriteEffects.None, 0);
        Restore(batch);
    }
    private static void Restore(SpriteBatch batch) => SetDragonSampling(batch, SamplerState.LinearClamp);

    internal static void SetDragonSampling(SpriteBatch batch, SamplerState sampler)
    {
        batch.End(); batch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, sampler,
            DepthStencilState.None, RasterizerState.CullNone, null, Main.GameViewMatrix.TransformationMatrix);
    }
    public static void Mote(Vector2 center, Vector2 velocity, float size)
        => TidalParticles.Emit(TideParticle.Lumen, center, velocity, new Vector2(size * 7), Cyan, 48);
    public static void Burst(Vector2 center, int count)
    {
        if (Main.dedServ) return;
        TidalParticles.Burst(center, count);
        if (!ClockOverride.HasValue) SoundEngine.PlaySound(new SoundStyle("ArknightsMod/Sounds/Isharmla/Impact") { Volume = .35f, MaxInstances = 2 }, center);
    }
    public static void Ambient(Vector2 center, TideStage stage, int timer)
    {
        if (timer % 4 != 0) return;
        Vector2 edge = Main.rand.NextVector2CircularEdge(72, 72);
        TidalParticles.Emit(timer % 12 == 0 ? TideParticle.Prism : TideParticle.Bubble,
            center + edge, edge.RotatedBy(MathHelper.PiOver2) * .016f - new Vector2(0, .35f), new Vector2(5), Cyan, 75);
        if (timer % 16 == 0) TidalParticles.Emit(TideParticle.Note, center + new Vector2(30, -20), new Vector2(.35f, -1), new Vector2(9), Gold, 85);
    }
    public static void Transition(Vector2 center, int timer)
    {
        if (timer % 3 == 0)
        {
            Vector2 edge = Main.rand.NextVector2CircularEdge(145, 115);
            TidalParticles.Emit(TideParticle.Prism, center + edge, -edge * .025f + edge.RotatedBy(MathHelper.PiOver2) * .014f,
                new Vector2(7), timer % 2 == 0 ? Gold : Cyan, 38);
        }
        if (timer % 22 == 0) IsharmlaWaterDebris.Burst(center, 5);
    }
    public static void Shake(float amount)
    {
        if (!Main.dedServ && Main.LocalPlayer.active)
        {
            var player = Main.LocalPlayer.GetModPlayer<IsharmlaPlayer>();
            player.Shake = Math.Max(player.Shake, Math.Min(9, amount));
        }
    }
    public override void PostUpdateEverything() { if (!Main.dedServ) TidalParticles.Update(); }
    public override void PostDrawTiles() { if (!Main.dedServ) { TidalParticles.Draw(); IsharmlaWaterDebris.Draw(); } }
}
