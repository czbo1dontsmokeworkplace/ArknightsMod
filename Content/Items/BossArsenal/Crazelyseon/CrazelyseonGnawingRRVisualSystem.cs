using System;
using System.Collections.Generic;
using ArknightsMod.Common.VisualEffects;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.Audio;
using Terraria.Graphics.CameraModifiers;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Items.BossArsenal.Crazelyseon;

// RR's authored assets stay local. No Calamity assemblies, assets or particle implementation are bundled.
// Calamity's matching particle textures can be resolved at runtime when that optional mod is already present.
public sealed class CrazelyseonGnawingRRVisualSystem : ModSystem
{
    private enum Kind { Spark, Smoke, Star, Ring }
    private struct Puff
    {
        public Kind Type;
        public Vector2 P, V, Squish;
        public int Age, Life, Frame;
        public Color Color, Bloom;
        public float Scale, End, Rotation, Spin, Opacity;
    }
    private static readonly List<Puff> active = new(2048);
    private static readonly Dictionary<string, Texture2D> assets = new();
    private static Asset<Effect> distortion;
    private static int Age(Projectile p) => CrazelyseonGnawingTuning.ThrowLife - p.timeLeft;
    private static Vector2 Direction(float theta) => new(MathF.Cos(theta), MathF.Sin(theta));
    private static bool Visible(Vector2 p, float margin = 415f)
        => !Main.dedServ && p.X > Main.screenPosition.X - margin && p.Y > Main.screenPosition.Y - margin
        && p.X < Main.screenPosition.X + Main.screenWidth + margin && p.Y < Main.screenPosition.Y + Main.screenHeight + margin;
    internal static Texture2D Tex(string name, string optional = null) => Artwork("GnawingRR" + name, optional);

    internal static Texture2D Artwork(string name, string optional = null)
    {
        string key = optional == null ? name : name + ":" + optional;
        if (!assets.TryGetValue(key, out var tex))
        {
            if (optional == null || !ModLoader.HasMod("CalamityMod") ||
                !ModContent.RequestIfExists<Texture2D>("CalamityMod/" + optional, out Asset<Texture2D> source, AssetRequestMode.ImmediateLoad))
                source = ModContent.Request<Texture2D>(CrazelyseonLootWeapon.AssetRoot + name, AssetRequestMode.ImmediateLoad);
            assets[key] = tex = EffectAlphaMasks.ForAlphaBlend(source.Value);
        }
        return tex;
    }

    private static void Add(Puff p)
    {
        if (active.Count < 640) active.Add(p);
    }
    private static void Spark(Vector2 p, Vector2 v, int life, float size, Color color)
        => Add(new() { Type = Kind.Spark, P = p, V = v, Life = life, Scale = size, Color = color, Opacity = 1f });
    private static void Smoke(Vector2 p, Vector2 v, int life, float size, float opacity, float spin, Color color)
        => Add(new() { Type = Kind.Smoke, P = p, V = v, Life = life, Scale = size, Color = color, Opacity = opacity,
            Frame = Main.rand.Next(7), Rotation = Main.rand.NextFloat(MathHelper.TwoPi), Spin = spin });
    private static void Star(Vector2 p, Vector2 v, int life, float size, float rotation, Color color, Color bloom)
        => Add(new() { Type = Kind.Star, P = p, V = v, Life = life, Scale = size, Color = color, Bloom = bloom,
            Rotation = Main.rand.NextFloat(MathHelper.TwoPi), Spin = rotation, Opacity = 1f });
    private static void Ring(Vector2 p, Vector2 v, int life, float from, float to, Color color, Vector2 ratio, float rotation)
        => Add(new() { Type = Kind.Ring, P = p, V = v, Life = life, Scale = from, End = to, Color = color,
            Squish = ratio, Rotation = rotation, Opacity = 1f });
    private static void DustAt(Vector2 p, Vector2 v, Color color, float size, int alpha, bool onlyCelestial = false)
    {
        var d = Dust.NewDustPerfect(p, onlyCelestial || Main.rand.NextBool() ? DustID.DarkCelestial : DustID.Shadowflame, v, alpha, color, size);
        d.noGravity = true;
    }

    // Shared local sprites use the mask cache above. All disk frames are in a 4x4
    // atlas. Crop the gutters and rotate around the eye, never around the atlas.
    internal static void Disk(Vector2 at, float width, float angle, int tick, float opacity, bool gold)
    {
        Texture2D art = Artwork(gold ? "GnawingDisk" : "SingularityDisk");
        int w = art.Width / 4, h = art.Height / 4, frame = (tick / 2) & 15;
        Rectangle source = new((frame & 3) * w + 1, (frame >> 2) * h + 1, w - 2, h - 2);
        Main.EntitySpriteDraw(art, at - Main.screenPosition, source, Color.White * opacity, angle,
            source.Size() * .5f, width / w, SpriteEffects.None);
    }
    internal static void Glow(Vector2 at, float angle, float width, float height, Color tint)
    {
        var tex = Tex("NadirBloom");
        Main.EntitySpriteDraw(tex, at - Main.screenPosition, null, tint with { A = 0 }, angle,
            tex.Size() * .5f, new Vector2(width, height) / tex.Size(), SpriteEffects.None);
    }
    internal static void Punch(Vector2 at, Vector2 axis, float strength, int ticks)
    {
        if (!Visible(at)) return;
        Main.instance.CameraModifiers.Add(new PunchCameraModifier(at, axis.SafeNormalize(Vector2.UnitY),
            strength, 8f, ticks, 900f, "Arknights.Crazelyseon.Impact"));
    }
    internal static void Shadow(Vector2 at, Vector2 velocity, bool hit = false)
    {
        if (!Visible(at)) return;
        Smoke(at, velocity, hit ? 21 : 13, hit ? .81f : .47f, .80f, .06f, new Color(14, 2, 32));
        if (!hit) return;
        Star(at, Vector2.Zero, 11, 1.4f, .07f, new Color(243, 201, 255), Color.Purple);
        for (int i = 0; i < 7; i++)
        {
            Vector2 ray = velocity.SafeNormalize(Vector2.UnitX).RotatedBy(Main.rand.NextFloat(-.68f, .68f));
            Spark(at, ray * Main.rand.NextFloat(3f, 10f), 12 + i, .6f, i % 3 == 0 ? Color.Black : Color.MediumPurple);
        }
    }
    internal static void Jet(Vector2 at, Vector2 axis, int count, float speed, float spread, bool violet = false)
    {
        if (!Visible(at)) return;
        Vector2 normal = axis.SafeNormalize(Vector2.UnitX);
        for (int i = 0; i < count; i++)
        {
            Vector2 d = normal.RotatedBy(Main.rand.NextFloat(-spread, spread));
            float energy = Main.rand.NextFloat(.32f, 1f);
            Color c = violet ? Color.Lerp(Color.Indigo, Color.Orchid, energy)
                : Color.Lerp(new Color(255, 122, 14), new Color(255, 246, 146), energy);
            Spark(at + d * Main.rand.NextFloat(3f, 13f), d * (speed * energy), Main.rand.Next(9, 20), .33f + energy * .77f, c);
            if (i % 5 == 0) Star(at, d * (speed * .44f), 16, .91f, -.04f, Color.White, c);
        }
    }

    internal static void Throw(Projectile p)
    {
        if (!Visible(p.Center)) return;
        int age = Age(p);
        Vector2 center = p.Center;
        Vector2 f = p.velocity.SafeNormalize(Vector2.UnitY);
        if (p.localAI[0]++ == 0f)
        {
            Punch(center, -f, 4.9f, 10);
            Jet(center + f * 22f, f, 19, 19f, .29f);
            Ring(center + f * 28f, f * 3f, 15, .20f, 3.6f, Color.Gold, new(.30f, 1f), f.ToRotation());
            for (int arm = 0; arm < 2; arm++)
                for (int i = 0; i < 6; i++)
                {
                    Vector2 spread = f.RotatedBy(MathHelper.ToRadians(Main.rand.NextFloat(-20f, 20f)));
                    Spark(center + spread * 54f + Direction(MathHelper.TwoPi * i / 6f + arm * MathHelper.Pi) * 20f,
                        spread * Main.rand.NextFloat(16f, 26f), Main.rand.Next(28, 38), Main.rand.NextFloat(.5f, .88f),
                        Color.Lerp(Color.DarkViolet, Color.Cyan, Main.rand.NextFloat()) * .90f);
                }
            Ring(center, f, 28, 1.2f, .22f, Color.DarkViolet, new(1.8f, 1.8f), p.rotation);
            SoundEngine.PlaySound(SoundID.Item68 with { Volume = .77f, Pitch = -.25f }, center);
        }
        for (int i = 0; i < 6; i++)
        {
            Vector2 d = Direction(MathHelper.TwoPi * i / 6f + age * .04f);
            DustAt(center + d * 8f, -d * Main.rand.NextFloat(3f, 7f), Color.Black, Main.rand.NextFloat(.5f, .8f), 180);
        }
        Spark(center + Main.rand.NextVector2Circular(4f, 4f), -f * 6f + Main.rand.NextVector2Circular(.5f, .5f), 40, .8f, Color.Black * .8f);
        if (age % 2 == 0)
            for (int i = 0; i < 3; i++)
            {
                Vector2 d = Direction(MathHelper.TwoPi * i / 3f);
                Spark(center + d * 28f, -d * Main.rand.NextFloat(4f, 7f), 18, .45f, Color.Black * .38f);
            }
        if (age % 4 == 0)
            Smoke(center - f * Main.rand.NextFloat(20f, 40f), -f * Main.rand.NextFloat(.8f, 1.8f) + Main.rand.NextVector2Circular(.2f, .2f),
                40, Main.rand.NextFloat(.5f, .9f), .8f, Main.rand.NextFloat(-.01f, .01f), Color.Black);
        if (age % 20 == 0) Ring(center, f, 40, 1.5f, .25f, Color.Black, new(1.8f, 1.8f), p.rotation);
    }

    internal static void SpearHit(Vector2 center)
    {
        if (!Visible(center)) return;
        for (int i = 0; i < 24; i++)
        {
            Vector2 d = Direction(MathHelper.TwoPi * i / 24f + Main.GlobalTimeWrappedHourly * 6f);
            DustAt(center + d * Main.rand.NextFloat(55f, 96f), -d * Main.rand.NextFloat(4f, 9f), Color.Black, Main.rand.NextFloat(.65f, .95f), 75);
        }
        for (int i = 0; i < 14; i++)
            Spark(center, Main.rand.NextVector2Unit() * Main.rand.NextFloat(4f, 8f), Main.rand.Next(17, 26), Main.rand.NextFloat(.42f, .72f), Color.DarkViolet * .65f);
        for (int i = 0; i < 7; i++)
        {
            Vector2 d = Direction(MathHelper.TwoPi * i / 7f + Main.rand.NextFloat(-.2f, .2f));
            Smoke(center + d * Main.rand.NextFloat(29f, 54f), d * Main.rand.NextFloat(1f, 2.2f),
                28, Main.rand.NextFloat(.53f, .82f), .48f, Main.rand.NextFloat(-.02f, .02f), Color.Black);
        }
        for (int i = 0; i < 5; i++)
            Star(center + Main.rand.NextVector2Circular(16f, 16f), Vector2.Zero, Main.rand.Next(8, 14), Main.rand.NextFloat(.65f, 1.15f),
                Main.rand.NextFloat(-.04f, .04f), Color.MediumPurple * .7f, Color.DarkViolet);
        SoundEngine.PlaySound(SoundID.Item74, center);
    }

    internal static void Orbit(Vector2 p, int age, float growth)
    {
        if (!Visible(p, 285f)) return;
        float radius = MathHelper.Lerp(25f, 78f, growth);
        if (age % 3 == 0)
        {
            for (int i = 0; i < 7; i++)
            {
                Vector2 d = Direction(age * .13f + MathHelper.TwoPi * i / 7f);
                Spark(p + d * radius, d.RotatedBy(MathHelper.PiOver2) * 2.8f,
                    Main.rand.Next(12, 19), Main.rand.NextFloat(.32f, .61f), Color.MediumPurple * .68f);
            }
            for (int i = 0; i < 4; i++)
            {
                Vector2 d = Main.rand.NextVector2Unit();
                Vector2 at = p + d * Main.rand.NextFloat(radius + 35f, radius * 1.7f + 70f);
                Vector2 v = -d * Main.rand.NextFloat(5f, 10f);
                Spark(at, v, Main.rand.Next(17, 23), Main.rand.NextFloat(.43f, .70f), Color.MediumPurple * .56f);
                if (i == 0) Smoke(at, v * .65f, 28, .64f, .44f, .014f, new Color(27, 10, 46));
            }
        }
        if (age == 19 || age == 48 || age == 72 || age == 92 || age == 105)
            Ring(p, Vector2.Zero, 20, 3.5f, 2f, Color.Lerp(Color.DarkViolet, Color.Black, .3f), Vector2.One, 0f);
        if (age % 9 == 0 && age < 107)
            SoundEngine.PlaySound(SoundID.Item93 with { Pitch = MathHelper.Lerp(-.5f, .4f, age / 118f), Volume = .24f }, p);
    }

    internal static void ShardFlight(Vector2 center, int age)
    {
        if (!Visible(center) || age % 4 != 0) return;
        Vector2 d = Main.rand.NextVector2CircularEdge(8f, 8f);
        Spark(center + d, d.SafeNormalize(Vector2.Zero) * Main.rand.NextFloat(6f, 12f),
            Main.rand.Next(20, 30), Main.rand.NextFloat(.4f, .7f), new Color(30, 10, 60) * .8f);
        Star(center + Main.rand.NextVector2Circular(12f, 12f), Main.rand.NextVector2Circular(.5f, .5f),
            Main.rand.Next(15, 25), Main.rand.NextFloat(1f, 1.6f), Main.rand.NextFloat(-.05f, .05f), Color.White, new Color(60, 0, 100));
        Smoke(center + Main.rand.NextVector2Circular(6f, 6f), Main.rand.NextVector2Circular(1f, 1f), 25,
            Main.rand.NextFloat(.3f, .5f), .66f, Main.rand.NextFloat(-.1f, .1f), Color.Lerp(Color.DarkViolet, Color.Black, .5f));
    }
    internal static void Collapse(Vector2 center)
    {
        if (!Visible(center)) return;
        Punch(center, Vector2.UnitY, 8.4f, 21);
        Jet(center, Vector2.UnitX, 42, 18f, MathHelper.Pi);
        Ring(center, Vector2.Zero, 22, .36f, 9.8f, Color.Goldenrod, Vector2.One, 0f);
        Ring(center, Vector2.Zero, 26, .12f, 12f, Color.MediumPurple, new Vector2(1f, .43f), -.24f);
        for (int i = 0; i < 12; i++)
        {
            Vector2 ray = Direction(i * 2.39996f);
            Smoke(center + ray * 20f, ray * 10f, 33, 1.08f, .53f, .032f, new Color(33, 12, 47));
        }
        for (int i = 0; i < 27; i++)
        {
            Vector2 v = Main.rand.NextVector2Unit() * Main.rand.NextFloat(6f, 12f);
            Spark(center, v, Main.rand.Next(16, 24), Main.rand.NextFloat(.42f, .82f), Color.DarkViolet * .82f);
        }
    }

    internal static void SpearAfterimage(Projectile p, Color light)
    {
        var tex = Artwork(nameof(CrazelyseonCeaselessGnawing));
        Vector2 dir = p.velocity.SafeNormalize(Vector2.UnitX);
        Glow(p.Center - dir * 43f, p.velocity.ToRotation(), 236f, 28f, new Color(162, 64, 235) * .88f);
        Glow(p.Center + dir * 37f, p.velocity.ToRotation(), 104f, 12f, new Color(255, 196, 91));
        for (int i = p.oldPos.Length - 1; i > 0; i--)
        {
            if (p.oldPos[i] == Vector2.Zero) continue;
            Main.EntitySpriteDraw(tex, p.oldPos[i] + p.Size * .5f - Main.screenPosition, null,
                light * ((1f - i / (float)p.oldPos.Length) * .5f), p.oldRot[i], tex.Size() * .5f, p.scale, SpriteEffects.None);
        }
        Main.EntitySpriteDraw(tex, p.Center - Main.screenPosition, null, light, p.rotation, tex.Size() * .5f, p.scale, SpriteEffects.None);
    }
    internal static void ShardTrail(Projectile p, float fade)
    {
        var tex = Tex("Spark");
        for (int i = p.oldPos.Length - 1; i > 0; i--)
        {
            if (p.oldPos[i] == Vector2.Zero || p.oldPos[i-1] == Vector2.Zero) continue;
            Vector2 d = p.oldPos[i-1] - p.oldPos[i];
            float f = i / (float)p.oldPos.Length;
            Color tone = Color.Lerp(new Color(10, 10, 30), new Color(40, 0, 60), f) * ((1f - f) * fade);
            Main.EntitySpriteDraw(tex, (p.oldPos[i-1] + p.oldPos[i] + p.Size) * .5f - Main.screenPosition, null,
                tone, d.ToRotation() + MathHelper.PiOver2, tex.Size() * .5f,
                new Vector2((12f - 9f * f) / tex.Width, (d.Length() + 9f) / tex.Height), SpriteEffects.None);
        }
    }
    internal static void BlackHole(Vector2 center, int age, float diameter, float opacity)
    {
        float time = Main.GlobalTimeWrappedHourly;
        var ring = Tex("Ring", "Particles/SmallBloomRing");
        Vector2 at = center - Main.screenPosition;
        Main.EntitySpriteDraw(ring, at, null, (Color.MediumPurple * (.50f * opacity)) with { A = 0 },
            -time * 1.2f, ring.Size() * .5f, diameter * 1.26f / ring.Width, SpriteEffects.None);
        for (int i = 0; i < 3; i++)
        {
            var swirl = Tex("Twirl" + (i + 1));
            Main.EntitySpriteDraw(swirl, at, null, (Color.MediumPurple * (.60f * opacity)) with { A = 0 },
                time * (1.2f + i * .3f), swirl.Size() * .5f, diameter * (1.5f - i * .15f) / swirl.Width, SpriteEffects.None);
        }

        var source = Tex("Hole");
        var color = Color.White * (.70f * opacity);
        if (distortion == null)
            ModContent.RequestIfExists<Effect>(CrazelyseonLootWeapon.AssetRoot + "GnawingRRDistortion", out distortion, AssetRequestMode.ImmediateLoad);
        if (distortion == null)
        {
            Main.EntitySpriteDraw(source, at, null, color, time * .5f, source.Size() * .5f, diameter / source.Width, SpriteEffects.None);
            return;
        }
        var effect = distortion.Value;
        effect.Parameters["uCenter"]?.SetValue(new Vector2(.5f, .5f));
        effect.Parameters["uRadius"]?.SetValue(.25f);
        effect.Parameters["uStrength"]?.SetValue(.12f);
        effect.Parameters["uTime"]?.SetValue(Main.GameUpdateCount / 60f);
        var sb = Main.spriteBatch;
        sb.End();
        sb.Begin(SpriteSortMode.Immediate, BlendState.AlphaBlend, SamplerState.LinearClamp,
            DepthStencilState.None, RasterizerState.CullNone, effect, Main.GameViewMatrix.TransformationMatrix);
        try { sb.Draw(source, at, null, color, age * .012f, source.Size() * .5f, diameter / source.Width, SpriteEffects.None, 0f); }
        finally
        {
            sb.End();
            sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, Main.DefaultSamplerState,
                DepthStencilState.None, Main.Rasterizer, null, Main.GameViewMatrix.TransformationMatrix);
        }
    }

    public override void PostUpdateEverything()
    {
        if (Main.dedServ) return;
        for (int i = active.Count - 1; i >= 0; i--)
        {
            var p = active[i];
            if (++p.Age >= p.Life)
            {
                active[i] = active[^1];
                active.RemoveAt(active.Count - 1);
                continue;
            }
            p.P += p.V;
            p.V *= p.Type == Kind.Smoke ? .85f : .95f;
            if (p.Type == Kind.Spark) p.Scale *= .95f;
            if (p.Type == Kind.Smoke)
            {
                p.Scale = p.Age < p.Life * .20f ? p.Scale + .01f : p.Scale * .975f;
                p.Opacity *= .98f;
            }
            p.Rotation += p.Spin * (p.V.X > 0f ? 1 : -1);
            active[i] = p;
        }
    }
    public override void PostDrawTiles()
    {
        if (Main.dedServ || Main.gameMenu || active.Count == 0) return;
        var sb = Main.spriteBatch;
        sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp,
            DepthStencilState.None, Main.Rasterizer, null, Main.GameViewMatrix.TransformationMatrix);
        try { DrawParticles(sb); }
        finally { sb.End(); }
    }
    private static void DrawParticles(SpriteBatch sb)
    {
        foreach (var p in active)
        {
            if (!Visible(p.P, 150f)) continue;
            float t = p.Age / (float)p.Life;
            Texture2D tex;
            Vector2 scale, origin;
            float angle = p.Rotation;
            Color color = p.Color;
            switch (p.Type)
            {
                case Kind.Smoke:
                    tex = Tex("Smoke" + (p.Frame + 1));
                    scale = new Vector2(80f / tex.Width * p.Scale);
                    color *= p.Opacity * MathHelper.Clamp((1f - t) / .15f, 0f, 1f);
                    break;
                case Kind.Star:
                    tex = Tex("Star");
                    scale = new Vector2(32f / tex.Width * p.Scale);
                    var halo = Tex("NadirBloom");
                    sb.Draw(halo, p.P - Main.screenPosition, null, (p.Bloom * (MathF.Sin(t * MathHelper.Pi) * .52f)) with { A = 0 },
                        0f, halo.Size() * .5f, 43f * p.Scale / halo.Width, SpriteEffects.None, 0f);
                    color *= MathF.Sin(t * MathHelper.Pi);
                    break;
                case Kind.Ring:
                    tex = Tex("Ring");
                    scale = p.Squish * (44f / tex.Width) * MathHelper.Lerp(p.Scale, p.End, 1f - MathF.Pow(1f - t, 4));
                    color *= MathF.Pow(MathF.Cos(t * MathHelper.PiOver2), 2);
                    break;
                default:
                    tex = Tex("Spark");
                    scale = new Vector2(9f / tex.Width, 67f / tex.Height) * p.Scale;
                    color *= 1f - t * t * t;
                    angle = p.V.ToRotation() + MathHelper.PiOver2;
                    break;
            }
            origin = tex.Size() * .5f;
            // Premultiplied AlphaBlend: colored energy adds light; true black RR smoke and sparks remain silhouettes.
            if (p.Type != Kind.Smoke && (p.Color.R != 0 || p.Color.G != 0 || p.Color.B != 0)) color.A = 0;
            sb.Draw(tex, p.P - Main.screenPosition, null, color, angle, origin, scale, SpriteEffects.None, 0f);
        }
    }
    public override void OnWorldUnload() => active.Clear();
    public override void Unload()
    {
        active.Clear(); assets.Clear(); distortion = null;
    }
}

