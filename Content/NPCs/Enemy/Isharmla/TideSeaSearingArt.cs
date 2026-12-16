using System;
using System.Collections.Generic;
using ArknightsMod.Common.VisualEffects;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.NPCs.Enemy.Isharmla;

// Sea's Searing reference: RR's PollutionRound, PollutionJuice, SkyfinTorpedo,
// SkyfinTorpedoExplosion, NukeMarker, ThermonuclearWarhead and NuclearDetonation.
// CustomSpark and WaterFlavoredParticle motion reference: Azafure, LLC / Calamity Mod,
// https://github.com/CalamityTeam/CalamityModPublic. Original textures are optional reads
// from the installed mod. Authored standalone masks ship here. No Calamity API dependency.
internal static class TideSeaSearingArt
{
    internal const string Root = "SeaSearing/";
    internal static readonly Color Abyss = new(31, 72, 184);
    internal static readonly Color Ocean = new(31, 146, 246);
    internal static readonly Color Crest = new(102, 215, 255);
    internal static readonly Color Foam = new(218, 249, 255);
    private static readonly Dictionary<string, Texture2D> Source = new();
    private static readonly List<Texture2D> TintedSource = new();

    internal static Texture2D Spr(string file)
    {
        if (Source.TryGetValue(file, out Texture2D cached)) return cached;
        Texture2D art = null;
        string optional = file switch
        {
            "PressureRound" => "CalamityMod/Projectiles/Ranged/PlagueTaintedProjectile",
            "Skyfin" => "CalamityMod/Items/Weapons/Rogue/SkyfinBombers",
            _ => "CalamityMod/Particles/" + file,
        };
        if (ModLoader.HasMod("CalamityMod") && ModContent.HasAsset(optional))
        {
            art = ModContent.Request<Texture2D>(optional, ReLogic.Content.AssetRequestMode.ImmediateLoad).Value;
            if (file is "PressureRound" or "Skyfin")
                art = RecolorSource(EffectAlphaMasks.ForAlphaBlend(art), file == "Skyfin");
        }
        return Source[file] = EffectAlphaMasks.ForAlphaBlend(art ?? IsharmlaVisuals.Art(Root + file));
    }

    private static Texture2D RecolorSource(Texture2D source, bool fish)
    {
        // Preserve the entire source alpha mask; remap original luma to cold water colors.
        // The original Calamity art is loaded from the installed copy, never packaged here.
        var pixels = new Color[source.Width * source.Height];
        source.GetData(pixels);
        var dark = fish ? new Color(9, 30, 57) : new Color(3, 37, 79);
        var mid = fish ? new Color(57, 125, 168) : new Color(49, 181, 241);
        var pale = fish ? new Color(251, 255, 255) : new Color(242, 252, 255);
        float pivot = fish ? 125f : 161f;
        for (int i = 0; i < pixels.Length; i++)
        {
            Color pixel = pixels[i];
            if (pixel.A == 0) continue;
            float n = (.299f * pixel.R + .587f * pixel.G + .114f * pixel.B) * 255f / pixel.A;
            Color tinted = n < pivot ? Color.Lerp(dark, mid, n / pivot) : Color.Lerp(mid, pale, MathHelper.Clamp((n - pivot) / (255f - pivot), 0f, 1f));
            pixels[i] = tinted * (pixel.A / 255f);
        }
        var shifted = new Texture2D(source.GraphicsDevice, source.Width, source.Height);
        shifted.SetData(pixels);
        TintedSource.Add(shifted);
        return shifted;
    }

    internal static void Release()
    {
        Source.Clear();
        var shifted = TintedSource.ToArray();
        TintedSource.Clear();
        if (!Main.dedServ) Main.QueueMainThreadAction(() => { foreach (var texture in shifted) texture.Dispose(); });
    }
    private static Color Glow(Color tint, float amount = 1f) => (tint with { A = 0 }) * amount;

    internal static void Stamp(Texture2D tex, Vector2 at, Color tint, float angle, Vector2 scale, SpriteEffects flip = SpriteEffects.None) =>
        Main.EntitySpriteDraw(tex, at - Main.screenPosition, null, tint, angle, tex.Size() * .5f, scale, flip, 0f);

    private static void Stamp(string art, Vector2 at, Color tint, float angle, float scale) => Stamp(Spr(art), at, tint, angle, new Vector2(scale));

    internal static void Round(Projectile p)
    {
        Texture2D art = Spr("PressureRound");
        Texture2D bloom = Spr("BloomCircle");
        // Resample by distance, not update rate. The thin core connects adjacent samples.
        Vector2 newer = p.Center;
        float distance = 0f;
        const float spacing = 6f, length = 240f;
        float next = spacing;
        for (int i = 0; i < p.oldPos.Length && distance < length; i++)
        {
            if (p.oldPos[i] == Vector2.Zero) break;
            Vector2 older = p.oldPos[i] + p.Size * .5f;
            Vector2 segment = newer - older;
            float span = segment.Length();
            if (span > 96f) break; // Never draw through a teleport.
            if (span < .01f) continue;
            float rotation = segment.ToRotation() + MathHelper.PiOver2;
            float end = Math.Min(length, distance + span);
            while (next <= end)
            {
                float t = 1f - next / length;
                Vector2 at = newer - segment * ((next - distance) / span);
                Color trail = Glow(Color.Lerp(Ocean, Crest, t), t * (.08f + .21f * t));
                Stamp(bloom, at, trail * .72f, rotation, new Vector2(.055f, .095f) * p.scale);
                Stamp(art, at, trail, rotation, new Vector2(p.scale * (.28f + .58f * t)));
                next += spacing;
            }
            distance += span;
            newer = older;
        }
        float facing = p.rotation + MathHelper.PiOver2;
        Stamp(bloom, p.Center, Glow(Crest, .60f), facing, new Vector2(.15f, .045f));
        for (int i = 0; i < 8; i++)
        {
            // The offsets stamp the original silhouette, as the RR outline does.
            Vector2 at = p.Center + (MathHelper.TwoPi * i / 8f).ToRotationVector2() * 2.8f;
            Stamp(art, at, Glow(Color.Lerp(Crest, Ocean, .35f), .42f), facing, new Vector2(p.scale * 1.08f));
        }
        Stamp(art, p.Center, Color.White, facing, new Vector2(p.scale));
    }

    internal static void Torpedo(Projectile p)
    {
        Texture2D fish = Spr("Skyfin");
        Texture2D bloom = Spr("BloomCircle");
        // RR stamps twelve trail ghosts with the source fish orientation.
        static SpriteEffects Flip(float angle) => MathF.Cos(angle) < 0f ? SpriteEffects.FlipVertically : SpriteEffects.None;
        for (int i = p.oldPos.Length - 1; i >= 1; i--)
        {
            if (p.oldPos[i] == Vector2.Zero) continue;
            float t = 1f - i / (float)p.oldPos.Length;
            Color tint = Glow(Color.Lerp(Ocean, Crest, t), t * t * .55f);
            Vector2 at = p.oldPos[i] + p.Size * .5f;
            float rotation = p.oldRot[i];
            Stamp(bloom, at, tint * .65f, rotation, new Vector2(.055f * t));
            Stamp(fish, at, tint, rotation, new Vector2(p.scale * MathHelper.Lerp(.3f, .85f, t)), Flip(rotation));
        }
        Stamp(bloom, p.Center, Glow(Crest, .58f), p.rotation, new Vector2(.09f));
        Stamp(fish, p.Center, Glow(Foam), p.rotation, new Vector2(p.scale), Flip(p.rotation));
    }

    internal static void Marker(Vector2 at, float completion, float clock)
    {
        float pulse = .82f + .18f * MathF.Sin(clock * 12f);
        Color warning = Glow(Color.Lerp(Ocean, Crest, completion), .65f + completion * .35f);
        Stamp("BloomCircle", at, warning * .38f, 0f, .22f + completion * .38f);
        Stamp("BloomRing", at, warning * .86f, clock * 1.8f, (.20f + completion * 1.15f) * pulse);
        Stamp("BloomRing", at, Glow(Foam, .34f), -clock * 2.4f, .12f + completion * .32f);
    }

    internal static void Warhead(Projectile p, int age, float descent, float height)
    {
        const int history = 20;
        float F(float offset) => 1f - TideNukeWarhead.Descent(age - (int)offset);
        Vector2 center = p.Center - Vector2.UnitY * (height * (1f - descent));
        for (int i = history - 1; i > 0; i--)
        {
            if (age - i < TideNukeWarhead.LeadIn) continue;
            float completion = 1f - i / (float)history;
            Vector2 at = p.Center - Vector2.UnitY * (height * F(i));
            Stamp("BloomCircle", at, Glow(Color.Lerp(Ocean, Crest, completion * .55f), completion * .50f),
                MathHelper.Pi, .18f + completion * .16f);
        }

        // The RR missile borrows vanilla projectile 134; only the steel tint changes.
        if (!Source.TryGetValue("Warhead134", out Texture2D armor))
        {
            Main.instance.LoadProjectile(134);
            Source["Warhead134"] = armor = RecolorSource(EffectAlphaMasks.ForAlphaBlend(TextureAssets.Projectile[134].Value), true);
        }
        Stamp(armor, center, Color.Lerp(new Color(170, 186, 221), Color.White, .50f),
            MathHelper.Pi, new Vector2(1.45f));
        Stamp("BloomCircle", center, Glow(Crest, .45f), MathHelper.Pi, .2f);
    }

    // Shared sampler drives the actual sprites below and the offline visual QA.
    internal static Vector4 BlastLayers(int age, int life)
    {
        float scale = 150f / life;
        float t = age * scale;
        return new Vector4(MathHelper.Clamp(t / 42f, 0f, 1f), MathHelper.Clamp((t - 42f) / 38f, 0f, 1f),
            MathHelper.Clamp((150f - t) / 34f, 0f, 1f), t);
    }

    internal static void Blast(Vector2 at, int age, int life, float radius, float clock)
    {
        var phase = BlastLayers(age, life);
        float shock = phase.X, collapse = phase.Y, fade = phase.Z;
        float span = MathHelper.Lerp(120f, radius * 2f, 1f - (1f - shock) * (1f - shock));
        float baseScale = span / Spr("BloomCircle").Width;
        float ringScale = span / Spr("BloomRing").Width;
        Stamp("BloomCircle", at, Glow(Foam, fade * (1f - shock) * .56f), 0f, baseScale * .75f);
        Stamp("BloomRing", at, Glow(Crest, fade * (.44f + shock * .28f)), clock * 1.2f, ringScale);
        if (collapse > 0f)
        {
            Stamp("BloomCircle", at, Glow(Abyss, fade * collapse * .64f), 0f, baseScale * (.32f + collapse * .28f));
            Stamp("BloomRing", at, Glow(Crest, fade * collapse * .48f), -clock * 3.6f, ringScale * (.25f + collapse * .25f));
        }
    }

    internal static void Splash(Vector2 center, Vector2 impactDirection, bool torpedo = false)
    {
        for (int i = 0; i < (torpedo ? 10 : 5); i++)
        {
            Vector2 aim = -impactDirection.SafeNormalize(-Vector2.UnitY);
            Vector2 velocity = aim.RotatedByRandom(MathHelper.ToRadians(torpedo ? 122f : 68f)) * Main.rand.NextFloat(3.5f, 8.5f);
            float scale = Main.rand.NextFloat(.28f, .58f);
            TideSeaSearingParticles.Water(center, velocity, Main.rand.Next(18, 34), scale * 1.15f, Ocean);
            TideSeaSearingParticles.Water(center, velocity, Main.rand.Next(18, 34), scale * .68f, Foam);
        }
        TideSeaSearingParticles.Wave(center, torpedo ? .15f : .055f, torpedo ? .86f : .23f, torpedo ? 22 : 7, Crest);
        if (torpedo)
            TideSeaSearingParticles.Flash(center, .20f, .75f, 20, Ocean, 12);
        SoundEngine.PlaySound(SoundID.SplashWeak with { Volume = torpedo ? .52f : .25f, Pitch = torpedo ? -.28f : .35f,
            PitchVariance = .16f, MaxInstances = 8 }, center);
    }
}

// The particles reimplement only the original visual motion and texture blend, no Calamity API.
public sealed class TideSeaSearingParticles : ModSystem
{
    private enum Kind { Spark, Water, Ring, Flash }
    private sealed class Mote
    {
        internal Kind Type;
        internal Vector2 Position, Velocity, Stretch;
        internal Color Tint;
        internal int Life, Age;
        internal float Scale, EndScale, Rotation;
    }

    private static readonly List<Mote> Active = new(256);
    private static void Add(Mote mote)
    {
        if (!Main.dedServ && Active.Count < 800) Active.Add(mote);
    }
    internal static void Spark(Vector2 at, Vector2 velocity, float scale, Color color) => Add(new Mote
    {
        Type = Kind.Spark, Position = at, Velocity = velocity, Life = 7, Scale = scale,
        Stretch = new Vector2(.5f, .95f), Tint = color, Rotation = velocity.ToRotation() + MathHelper.PiOver2
    });
    internal static void Water(Vector2 at, Vector2 velocity, int frames, float scale, Color color) => Add(new Mote
    {
        Type = Kind.Water, Position = at, Velocity = velocity, Life = frames, Scale = scale,
        Stretch = new Vector2(.65f, 1f), Tint = color, Rotation = velocity.ToRotation() + MathHelper.PiOver2
    });
    internal static void Wave(Vector2 at, float from, float to, int life, Color color) =>
        Add(new Mote { Type = Kind.Ring, Position = at, Life = life, Scale = from, EndScale = to, Tint = color });
    internal static void Flash(Vector2 at, float from, float to, int life, Color color, float degrees) =>
        Add(new Mote { Type = Kind.Flash, Position = at, Life = life, Scale = from, EndScale = to, Tint = color, Rotation = MathHelper.ToRadians(degrees) });

    public override void PostUpdateEverything()
    {
        for (int i = Active.Count - 1; i >= 0; i--)
        {
            Mote p = Active[i];
            if (++p.Age >= p.Life) { Active.RemoveAt(i); continue; }
            if (p.Type is Kind.Spark or Kind.Water)
            {
                p.Position += p.Velocity;
                p.Velocity *= .95f;
                if (p.Type == Kind.Water)
                {
                    p.Scale *= .93f;
                    if (p.Velocity.LengthSquared() < 144f) { p.Velocity.X *= .94f; p.Velocity.Y += .25f; }
                }
                else
                {
                    p.Scale *= .95f;
                    p.Stretch *= new Vector2(.924f, 1.076f);
                }
                p.Rotation = p.Velocity.ToRotation() + MathHelper.PiOver2;
            }
        }
    }

    public override void PostDrawTiles()
    {
        if (Main.dedServ || Active.Count == 0) return;

        // PostDrawTiles owns its batch. Projectile PreDraw already has one when it calls Stamp.
        Main.spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, Main.DefaultSamplerState,
            DepthStencilState.None, RasterizerState.CullCounterClockwise, null, Main.GameViewMatrix.TransformationMatrix);
        try
        {
            DrawParticles();
        }
        finally
        {
            Main.spriteBatch.End();
        }
    }

    private static void DrawParticles()
    {
        foreach (Mote p in Active)
        {
            float age = p.Age / (float)p.Life;
            float fade = 1f - age * age * age;
            Color color = p.Tint * fade;
            var tex = TideSeaSearingArt.Spr(p.Type switch
            {
                Kind.Spark => "BloomLineFade", Kind.Water => "WaterFlavored",
                Kind.Ring => "BloomRing", _ => "BloomCircle"
            });
            if (p.Type is Kind.Ring or Kind.Flash)
            {
                float scale = MathHelper.SmoothStep(p.Scale, p.EndScale, age);
                TideSeaSearingArt.Stamp(tex, p.Position, (p.Tint with { A = 0 }) * ((1f - age) * .82f), p.Rotation, new Vector2(scale));
                continue;
            }
            Vector2 stretch = p.Stretch * p.Scale;
            if (p.Type == Kind.Spark)
            {
                color.A = 0;
                stretch *= new Vector2(400f, 650f) / tex.Size();
            }
            else stretch *= new Vector2(72f) / tex.Size();
            TideSeaSearingArt.Stamp(tex, p.Position, color, p.Rotation, stretch);
            if (p.Type == Kind.Water)
                TideSeaSearingArt.Stamp(tex, p.Position, color, p.Rotation, stretch * new Vector2(.45f, 1f));
        }
    }

    public override void OnWorldUnload() => Active.Clear();
    public override void Unload() { Active.Clear(); TideSeaSearingArt.Release(); }
}
