using System;
using ArknightsMod.Common.Particle;
using ArknightsMod.Common.VisualEffects;
using ArknightsMod.Content.Items.Evolution.Arsenal;
using ArknightsMod.Content.NPCs.Enemy.Evolution;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Items.Evolution.BloodstoneLongblade;

internal static class DragonbloodFx
{
    private static readonly Color Blood = new(220, 24, 24), Deep = new(96, 0, 8);
    private const float Golden = 2.3998277f;

    internal static void DrawSpear(Projectile p, Color lighting, bool afterimages, bool applyHeldFlip)
    {
        Texture2D spear = TextureAssets.Projectile[p.type].Value;
        if (afterimages)
            for (int i = p.oldPos.Length - 1; i > 0; i--)
            {
                if (p.oldPos[i] == Vector2.Zero) continue;
                Vector2 at = p.oldPos[i] + p.Size * .5f - Main.screenPosition;
                float opacity = 1f - i / (float)p.oldPos.Length;
                Main.EntitySpriteDraw(spear, at, null, p.GetAlpha(lighting) * opacity, p.oldRot[i], spear.Size() * .5f,
                    p.scale, p.oldSpriteDirection[i] == -1 ? SpriteEffects.FlipHorizontally : SpriteEffects.None, 0);
            }

        bool left = applyHeldFlip && p.velocity.X < 0;
        float rotation = p.rotation + (left ? MathHelper.PiOver2 : 0);
        Main.EntitySpriteDraw(spear, p.Center - Main.screenPosition, null, p.GetAlpha(lighting), rotation,
            spear.Size() * .5f, p.scale, left ? SpriteEffects.FlipHorizontally : SpriteEffects.None, 0);
    }

    private static void DustAt(Vector2 at, Vector2 velocity, Color tint, float size, bool gravity = false)
    {
        Dust dust = Dust.NewDustPerfect(at, DustID.Blood, velocity, 0, tint, size);
        dust.noGravity = !gravity;
    }

    internal static void FlightSpark(Vector2 at, Vector2 velocity, float size) =>
        Add(DragonbloodMote.Kind.Spark, at, velocity, Blood, 7, size, 0f);

    internal static void Charge(Vector2 center, Vector2 forward)
    {
        for (int i = 0; i < 10; i++)
            Add(DragonbloodMote.Kind.Spark, center, forward.RotatedByRandom(MathHelper.ToRadians(15f)) * Main.rand.NextFloat(6f, 12f),
                Color.Lerp(Color.Red, Color.DarkRed, Main.rand.NextFloat(.2f, .6f)) * .85f,
                Main.rand.Next(10, 15), Main.rand.NextFloat(.65f, 1.15f), 0f);
        for (int i = 0; i < 18; i++)
            DustAt(center + Main.rand.NextVector2Circular(32f, 32f), -Vector2.UnitY.RotatedByRandom(MathHelper.ToRadians(12f)) * Main.rand.NextFloat(2f, 4f),
                Color.DarkRed * .9f, Main.rand.NextFloat(1.2f, 1.9f));
        Add(DragonbloodMote.Kind.Ring, center, Vector2.Zero, Color.DarkRed * .8f, 24, .05f, .68f);
        for (int i = 0; i < 7; i++)
            Add(DragonbloodMote.Kind.Smoke, center, Main.rand.NextVector2Circular(2.5f, 2.5f), Color.DarkRed * .60f,
                30, Main.rand.NextFloat(.55f, .95f), 0f, rotation: Main.rand.NextFloat(-.05f, .05f));
        SoundEngine.PlaySound(SoundID.Item30, center);
    }

    internal static void TossFlight(Projectile p, int age)
    {
        FlightSpark(p.Center, p.velocity * .18f, 1.25f);
        if (age % 5 == 0)
        {
            Add(DragonbloodMote.Kind.Ring, p.Center, p.velocity * .22f, Color.Red * .7f, 23, .2f, .03f, 2.5f,
                p.rotation - MathHelper.PiOver4);
            Add(DragonbloodMote.Kind.Line, p.Center + Main.rand.NextVector2Circular(5f, 5f), p.velocity * .27f,
                Color.DarkRed * .8f, 18, 2.4f, 0f);
        }
        if (age % 8 == 0)
            Add(DragonbloodMote.Kind.Line, p.Center + Main.rand.NextVector2Circular(8f, 8f),
                -p.velocity.SafeNormalize(Vector2.UnitY) * Main.rand.NextFloat(1f, 3f),
                Color.Maroon * .7f, 40, .4f, 0f);
        if (Main.rand.NextBool())
            for (int i = 0; i < 6; i++)
            {
                float angle = MathHelper.TwoPi * i / 6 + Main.GameUpdateCount * .15f;
                Vector2 ray = angle.ToRotationVector2();
                DustAt(p.Center + ray * 16f, ray.RotatedBy(MathF.Sin(angle + Main.GameUpdateCount * .1f) * .2f) *
                    Main.rand.NextFloat(2f, 5f), Color.DarkRed * .8f, Main.rand.NextFloat(1f, 1.4f));
            }
    }

    internal static void CoreBurst(Vector2 center)
    {
        // Bloodstone Core's unempowered SHPC bloom, spiral, six-petal ring and spark layers.
        Add(DragonbloodMote.Kind.Orb, center, Vector2.Zero, Blood, 16, .18f, DragonbloodThrust.CoreSize / 200f);
        for (int i = 0; i < 18; i++)
        {
            float t = i * .25f;
            DustAt(center, (t + i * .10f).ToRotationVector2() * ((2.2f + .22f * t) * Main.rand.NextFloat(1f, 2.1f)),
                Color.Lerp(new Color(255, 80, 80), Deep, Main.rand.NextFloat()), Main.rand.NextFloat(1.2f, 2.2f));
        }
        for (int i = 0; i < 24; i++)
        {
            float theta = MathHelper.TwoPi * i / 24;
            DustAt(center, theta.ToRotationVector2() * (4f * (1 + .5f * MathF.Sin(6 * theta)) * Main.rand.NextFloat(1f, 1.6f)),
                Color.Red, Main.rand.NextFloat(1.4f, 2.4f));
        }
        for (int i = 0; i < 14; i++)
            Add(DragonbloodMote.Kind.Spark, center, (i * Golden).ToRotationVector2() * Main.rand.NextFloat(2f, 5f),
                Color.Lerp(Color.Red, Color.DarkRed, Main.rand.NextFloat()), Main.rand.Next(11, 17), Main.rand.NextFloat(.55f, 1f), 0f);
        for (int i = 0; i < 4; i++)
            Add(DragonbloodMote.Kind.Smoke, center, Main.rand.NextVector2Circular(3f, 3f),
                Color.Lerp(Deep, Blood, Main.rand.NextFloat()), Main.rand.Next(21, 30), Main.rand.NextFloat(.55f, .88f), 0f);
        EvolutionWeaponVisuals.Sparks(center, 8, 5f, .72f);
    }

    internal static void TossBurst(Vector2 center)
    {
        for (int i = 0; i < 3; i++)
            Add(DragonbloodMote.Kind.Smoke, center, Main.rand.NextVector2Circular(2f, 2f), Color.Red,
                18, Main.rand.NextFloat(.9f, 1.6f), 0f);
        Add(DragonbloodMote.Kind.Flare, center, Vector2.Zero, Color.DarkRed, 40, .16f, .87f, rotation: Main.rand.NextFloat(-.26f, .26f));
        Add(DragonbloodMote.Kind.Halo, center, Vector2.Zero, new Color(255, 32, 32), 40, .03f, .155f,
            rotation: Main.rand.NextFloat(-.26f, .26f));
        for (int i = 0; i < 30; i++)
        {
            float t = i * (6f * MathHelper.Pi / 30f);
            DustAt(center, t.ToRotationVector2() * ((2f + .24f * t) * Main.rand.NextFloat(1.4f, 2.5f)),
                Color.Lerp(Color.DarkRed, Color.Red, Main.rand.NextFloat(.3f, .7f)), Main.rand.NextFloat(1.2f, 1.8f));
        }
        for (int i = 0; i < 36; i++)
        {
            float theta = MathHelper.TwoPi * i / 36;
            DustAt(center, theta.ToRotationVector2() * (6f * (1 + .4f * MathF.Sin(6 * theta)) * Main.rand.NextFloat(1.4f, 2.3f)),
                Color.Red, Main.rand.NextFloat(1.4f, 2f), true);
        }
        for (int i = 0; i < 16; i++)
            DustAt(center, (i * Golden).ToRotationVector2() * Main.rand.NextFloat(3f, 6f), Deep, 1);
        for (int i = 0; i < 32; i++)
        {
            float theta = MathHelper.TwoPi * i / 32;
            float rose = 6f * (1 + .4f * MathF.Sin(5 * theta));
            float spiral = 2f + .075f * i;
            Vector2 velocity = (i * Golden + Main.GameUpdateCount * .05f).ToRotationVector2() * (rose + spiral) * Main.rand.NextFloat(.75f, 1.15f);
            Add(DragonbloodMote.Kind.Spark, center, velocity, Color.Lerp(Color.Red, Color.DarkRed, Main.rand.NextFloat(.2f, .6f)) * .9f,
                Main.rand.Next(12, 18), Main.rand.NextFloat(.7f, 1.35f), 0);
        }
        for (int i = 0; i < 16; i++)
            Add(DragonbloodMote.Kind.Spark, center,
                (i * Golden * .5f + Main.GameUpdateCount * .1f).ToRotationVector2() * Main.rand.NextFloat(2f, 5f),
                Color.Red * .7f, Main.rand.Next(15, 20), Main.rand.NextFloat(.6f, 1f), 0);
    }

    private static void Add(DragonbloodMote.Kind kind, Vector2 at, Vector2 velocity, Color color, int life, float start, float end,
        float stretch = 1f, float rotation = 0f)
    {
        if (!Main.dedServ && ParticleManager.activeParticles.Count < 1600)
            new DragonbloodMote(kind, at, velocity, color, life, start, end, stretch, rotation).Spawn();
    }
}

// Effect masks default to the existing Evolution art. If Calamity is installed use
// the same source masks as RR; no redistribution or hard dependency on Calamity.
public sealed class DragonbloodMote : Particle
{
    internal enum Kind { Spark, Line, Ring, Smoke, Orb, Flare, Halo }
    private readonly Kind kind;
    private readonly Color tint;
    private readonly float initial, finish, stretch, spin;
    private readonly int smokeVariant;
    private readonly Texture2D art;
    private readonly Vector2 sourceSize;
    private readonly bool alphaBlend;
    public override string TexturePath => "ArknightsMod/Common/Particle/DefaultParticle";
    public override BlendState DrawBlendState => alphaBlend ? BlendState.AlphaBlend : BlendState.Additive;

    internal DragonbloodMote(Kind kind, Vector2 at, Vector2 velocity, Color tint, int life, float start, float finish, float stretch, float rotation)
    {
        this.kind = kind; this.tint = tint; this.initial = Scale = start; this.finish = finish;
        this.stretch = stretch; Rotation = rotation; Position = at; Velocity = velocity; Lifetime = life; Color = tint;
        if (kind == Kind.Smoke)
        {
            art = EffectAlphaMasks.ForAlphaBlend(EvolutionVisuals.Asset("ArsenalSmoke"));
            smokeVariant = Main.rand.Next(7);
            spin = rotation;
            Rotation = Main.rand.NextFloat(MathHelper.TwoPi);
            alphaBlend = true;
            return;
        }

        // The tuning values apply to Calamity's masks at their reference sizes.
        // The local masks have different canvas sizes even when they serve the same role.
        var (path, fallback, size) = kind switch
        {
            Kind.Spark => ("Projectiles/StarProj", "ArsenalSpark", new Vector2(72f)),
            Kind.Line => ("Particles/DrainLineBloom", "ArsenalSpark", new Vector2(10f, 32f)),
            Kind.Ring => ("Particles/HollowCircleHardEdge", "CinematicRing", new Vector2(156f)),
            Kind.Orb => ("Particles/BloomCircle", "Bloom", new Vector2(200f)),
            Kind.Flare => ("Particles/DetailedExplosion", "ArsenalBurst", new Vector2(360f)),
            _ => ("Particles/DustyCircleHardEdge", "CinematicRing", new Vector2(2048f))
        };
        sourceSize = size;
        string optional = "CalamityMod/" + path;
        bool hasSource = ModLoader.HasMod("CalamityMod") && ModContent.HasAsset(optional);
        art = hasSource ? ModContent.Request<Texture2D>(optional, ReLogic.Content.AssetRequestMode.ImmediateLoad).Value : EvolutionVisuals.Asset(fallback);
        // The local burst mask stores its shape in luminance, with opaque padding.
        alphaBlend = kind == Kind.Flare && hasSource;
        if (alphaBlend) art = EffectAlphaMasks.ForAlphaBlend(art);
    }

    public override void Update()
    {
        float t = MathHelper.Clamp(LifetimeRatio, 0f, 1f);
        if (kind is Kind.Spark or Kind.Line)
        {
            Scale *= .95f;
            Color = tint * (1 - t * t * t);
            Rotation = Velocity.ToRotation() + MathHelper.PiOver2;
        }
        else if (kind == Kind.Smoke)
        {
            Color = tint * (Utils.GetLerpValue(1f, .85f, t, true) * MathF.Pow(.98f, Time) * .38f);
            Scale = t < .2f ? Scale + .01f : Scale * .975f;
            Rotation += spin;
            Velocity *= .85f;
            return;
        }
        else
        {
            Scale = MathHelper.Lerp(initial, finish, 1 - MathF.Pow(1 - t, 4));
            Color = tint * MathF.Cos(MathHelper.PiOver2 * t);
        }
        Velocity *= .95f;
    }

    public override void Draw()
    {
        if (kind == Kind.Smoke)
        {
            const int frameSize = 80;
            int x = smokeVariant * frameSize;
            int y = Math.Clamp((int)(LifetimeRatio * 6), 0, 5) * frameSize;
            Rectangle frame = new(x, y, Math.Min(frameSize, art.Width - x), frameSize);
            Main.EntitySpriteDraw(art, Position - Main.screenPosition, frame, Color, Rotation,
                frame.Size() * .5f, Scale, SpriteEffects.None, 0);
        }
        else if (kind is Kind.Spark or Kind.Line)
        {
            DrawMask(Color, new Vector2(.5f, 1.6f) * Scale);
            DrawMask(Color * .7f, new Vector2(.225f, 1.6f) * Scale);
        }
        else if (kind == Kind.Orb)
        {
            float pulse = .85f + MathF.Sin(Time * .22f) * .12f;
            DrawMask(Color * .72f, new Vector2(Scale * pulse));
            DrawMask(new Color(255, 210, 210, 100) * ((1 - LifetimeRatio) * .32f), new Vector2(Scale * pulse * .43f));
        }
        else
            DrawMask(Color, new Vector2(1f, stretch) * Scale);
    }

    private void DrawMask(Color color, Vector2 scale) =>
        Main.EntitySpriteDraw(art, Position - Main.screenPosition, null, color, Rotation,
            art.Size() * .5f, scale * sourceSize / art.Size(), SpriteEffects.None, 0);
}
