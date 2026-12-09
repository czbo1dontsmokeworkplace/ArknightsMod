using System;
using ArknightsMod.Common.Particle;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.Developer;

/// <summary>SHPC AscendantSpirit_PROJ visuals, without the SHPC relay or ranged-stat changes.</summary>
public sealed class SR25AscendantNeedle : ModProjectile
{
    internal const string Art = "ArknightsMod/Content/Textures/SR25Ascendant/";
    private const float DefaultLaunchSpeed = 20.5f;
    private const float ReferenceLaunchSpeed = DefaultLaunchSpeed * .7f;
    private const bool Launched = true;
    private static readonly Color[] ThemePalette =
        [new(255, 176, 68), new(90, 214, 255), new(255, 126, 218)];

    private Vector2 initialDirection;
    private bool initializedVisuals;
    private Color currentColor = ThemePalette[0];
    private float squash = .32f;
    private float timer = 10f;
    private int updates;
    private int frames;
    private float launchTimer;
    private bool launched => Launched;

    private Color VisualColor
    {
        get
        {
            float rate = timer * .025f + Math.Abs(Projectile.identity) * .17f;
            int colorIndex = (int)(rate % ThemePalette.Length);
            return Color.Lerp(currentColor, Color.Lerp(ThemePalette[colorIndex],
                ThemePalette[(colorIndex + 1) % ThemePalette.Length], rate % 1f), .42f);
        }
    }

    public override void SetStaticDefaults()
    {
        ProjectileID.Sets.TrailCacheLength[Type] = 14;
        ProjectileID.Sets.TrailingMode[Type] = 2;
    }

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 4;
        Projectile.friendly = true;
        Projectile.DamageType = DamageClass.Ranged;
        Projectile.penetrate = 1;
        Projectile.extraUpdates = 2;
        Projectile.timeLeft = 540;
        Projectile.ignoreWater = true;
    }

    public override void OnSpawn(IEntitySource source) => EnsureVisuals();

    private void EnsureVisuals()
    {
        if (initializedVisuals) return;
        initializedVisuals = true;
        initialDirection = Projectile.velocity.SafeNormalize(Vector2.UnitY);
        Projectile.rotation = initialDirection.ToRotation() + MathHelper.PiOver2;
        Projectile.scale = 1.05f;
        // A consistent color seed across clients; RR uses one of the same three themes.
        uint seed = unchecked((uint)(Projectile.identity + 1) * 747796405u + (uint)Projectile.owner * 2891336453u);
        currentColor = ThemePalette[(seed ^ (seed >> 16)) % 3u];
        if (Main.dedServ) return;
        SpawnNeedleBirthEffects();
        SpawnLaunchStarburst(initialDirection, VisualColor);
    }

    public override void AI()
    {
        Vector2 direction = Projectile.velocity.SafeNormalize(initialDirection);
        Projectile.rotation = direction.ToRotation() + MathHelper.PiOver2;
        if (Main.dedServ) return;
        // Compare at the RR visual clock (four steps per game tick), without touching SR25 speed.
        timer = 10f + ++updates * (4f / 3f);
        Projectile.scale = MathHelper.Lerp(Projectile.scale, .92f, 1f - MathF.Pow(.96f, 4f / 3f));
        squash = MathHelper.Lerp(squash, .24f, 1f - MathF.Pow(.88f, 4f / 3f));
        Lighting.AddLight(Projectile.Center, VisualColor.ToVector3() * .8f);
        if (Projectile.numUpdates != -1) return;
        launchTimer = ++frames * 4f;
        timer = 10f + launchTimer;
        SpawnFlightParticles(direction, VisualColor);
    }

    private static void Spawn(Particle particle) => particle.Spawn();

    private void SpawnNeedleBirthEffects()
    {
        Vector2 normal = initialDirection.RotatedBy(MathHelper.PiOver2);

        for (int i = 0; i < 4; i++)
        {
            Particle aura = new SR25RrSpark(
                Projectile.Center + normal * Main.rand.NextFloat(-4f, 4f),
                -initialDirection * Main.rand.NextFloat(0.4f, 1.2f),
                Art + "BloomCircle",
                false,
                Main.rand.Next(16, 23),
                Main.rand.NextFloat(0.18f, 0.28f),
                Color.Lerp(currentColor, Color.White, 0.18f),
                new Vector2(0.75f, 1.25f),
                glowCenter: true,
                shrinkSpeed: 0.25f,
                glowOpacity: 0.65f);
            Spawn(aura);
        }

        for (int i = 0; i < 12; i++)
        {
            Dust dust = Dust.NewDustPerfect(Projectile.Center, ModContent.DustType<SR25RrSquashDust>());
            dust.scale = Main.rand.NextFloat(0.8f, 1.3f);
            dust.velocity = -initialDirection.RotatedByRandom(0.48f) * Main.rand.NextFloat(2.2f, 4.5f);
            dust.noGravity = true;
            dust.color = Color.Lerp(currentColor, Color.White, Main.rand.NextFloat(0.08f, 0.28f));
            dust.fadeIn = 1.4f;
        }
    }

    private void SpawnLaunchStarburst(Vector2 direction, Color visualColor)
    {
        Particle core = new SR25RrSpark(
            Projectile.Center,
            Vector2.Zero,
            Art + "BloomCircle",
            false,
            22,
            0.72f,
            visualColor,
            new Vector2(0.8f, 1.25f),
            glowCenter: true,
            shrinkSpeed: 0.12f,
            glowOpacity: 0.85f,
            extraRotation: direction.ToRotation());
        Spawn(core);

        float ringRotation = Main.rand.NextFloat(MathHelper.TwoPi);
        for (int ring = 1; ring <= 2; ring++)
        {
            for (int i = 0; i < 5; i++)
            {
                Dust dust = Dust.NewDustPerfect(Projectile.Center, ModContent.DustType<SR25RrSquashDust>());
                dust.scale = 4.7f - ring * 0.55f;
                dust.velocity = -Vector2.UnitY.RotatedBy(MathHelper.TwoPi / 5f * i + ringRotation) * (ring * 1.2f + 1.4f);
                dust.noGravity = true;
                dust.color = GetRandomThemeColor(visualColor);
                dust.fadeIn = 4.8f - ring * 0.35f;
            }
        }
    }

    private void SpawnFlightParticles(Vector2 direction, Color visualColor)
    {
        Vector2 normal = direction.RotatedBy(MathHelper.PiOver2);
        float speedFactor = Utils.GetLerpValue(10f, DefaultLaunchSpeed, ReferenceLaunchSpeed, true);

        if ((int)timer % 2 == 0)
        {
            Particle trail = new SR25RrSpark(
                Projectile.Center - direction * 20f,
                Projectile.velocity * 0.03f,
                Art + "DualTrail",
                false,
                15,
                0.095f,
                visualColor * 0.8f,
                new Vector2(0.75f, 1.45f + speedFactor * 0.65f),
                glowCenter: true,
                shrinkSpeed: 0.42f,
                glowOpacity: 0.55f);
            Spawn(trail);
        }

        if ((int)timer % 3 == 0)
        {
            Particle bloomTrail = new SR25RrSpark(
                Projectile.Center - direction * 16f + normal * Main.rand.NextFloat(-3f, 3f),
                -direction * Main.rand.NextFloat(0.4f, 1.2f),
                Art + "BloomCircle",
                false,
                12,
                0.13f,
                Color.Lerp(visualColor, Color.White, 0.15f) * 0.55f,
                new Vector2(0.68f, 1.4f),
                glowCenter: true,
                shrinkSpeed: 0.5f,
                glowOpacity: 0.48f);
            Spawn(bloomTrail);
        }

        if (Main.rand.NextBool(2))
        {
            Dust dust = Dust.NewDustPerfect(
                Projectile.Center + Main.rand.NextVector2Circular(4f, 4f),
                ModContent.DustType<SR25RrSquashDust>());

            dust.scale = Main.rand.NextFloat(0.85f, 1.35f);
            dust.velocity = -Projectile.velocity.SafeNormalize(direction) * Main.rand.NextFloat(2.4f, 5.2f) + normal * Main.rand.NextFloat(-1f, 1f);
            dust.noGravity = true;
            dust.color = GetRandomThemeColor(visualColor);
            dust.fadeIn = 3.2f;
        }

        if (Main.rand.NextBool(4))
        {
            Particle star = new SR25RrSpark(
                Projectile.Center + normal * Main.rand.NextFloat(-5f, 5f),
                -direction * Main.rand.NextFloat(0.5f, 1.6f) + normal * Main.rand.NextFloat(-0.8f, 0.8f),
                Art + "PulseStar",
                false,
                Main.rand.Next(12, 19),
                Main.rand.NextFloat(0.07f, 0.13f),
                Color.Lerp(visualColor, Color.White, 0.22f),
                Vector2.One,
                glowCenter: true,
                shrinkSpeed: 0.28f,
                glowOpacity: 0.65f);
            Spawn(star);
        }

        SpawnRhythmicFlightStars(direction, normal, visualColor);
    }

    private void SpawnRhythmicFlightStars(Vector2 direction, Vector2 normal, Color visualColor)
    {
        int flightBeat = (int)(launchTimer / 4f);
        if (flightBeat <= 0)
            return;

        float beatPhase = flightBeat * 0.62f + Projectile.identity * 0.19f;
        int starCount = flightBeat % 2 == 0 ? 2 : 1;
        Vector2 anchor = Projectile.Center - direction * 18f;

        for (int i = 0; i < starCount; i++)
        {
            float spiralPhase = beatPhase + i * MathHelper.Pi;
            float spiralOffset = (float)Math.Sin(spiralPhase) * 6.5f;
            float depthOffset = (float)Math.Cos(spiralPhase) * 3.2f;
            Vector2 starPosition = anchor - direction * (i * 4.2f + depthOffset) + normal * spiralOffset;
            Vector2 starVelocity = -direction * Main.rand.NextFloat(0.45f, 1.15f) + normal * ((float)Math.Cos(spiralPhase) * 0.55f);
            float scale = Main.rand.NextFloat(0.055f, 0.095f);

            Spawn(new SR25RrSpark(
                starPosition,
                starVelocity,
                Art + "PulseStar",
                false,
                Main.rand.Next(11, 17),
                scale,
                Color.Lerp(GetRandomThemeColor(visualColor), Color.White, 0.34f),
                Vector2.One,
                glowCenter: true,
                shrinkSpeed: 0.3f,
                glowOpacity: 0.58f));
        }

        if (flightBeat % 8 == 0)
        {
            Spawn(new SR25RrSpark(
                anchor,
                -direction * 0.7f,
                Art + "BloomCircle",
                false,
                12,
                0.16f,
                Color.Lerp(visualColor, Color.White, 0.18f) * 0.55f,
                new Vector2(0.7f, 1.35f),
                glowCenter: true,
                shrinkSpeed: 0.42f,
                glowOpacity: 0.5f,
                extraRotation: direction.ToRotation()));
        }
    }

    public override void OnKill(int timeLeft)
    {
        Vector2 direction = Projectile.velocity.SafeNormalize(initialDirection);
        Color visualColor = VisualColor;

        if (Main.dedServ) return;
        SoundEngine.PlaySound(SoundID.Item94 with { Volume = launched ? 0.18f : 0.1f, Pitch = launched ? 0.18f : 0.38f, PitchVariance = 0.1f, MaxInstances = 6 }, Projectile.Center);

        for (int i = 0; i < 10; i++)
        {
            Vector2 burstVelocity = Main.rand.NextVector2Circular(2.4f, 2.4f) + direction * Main.rand.NextFloat(0.4f, 1.8f);
            Spawn(new SR25RrOrb(
                Projectile.Center,
                burstVelocity,
                false,
                Main.rand.Next(11, 18),
                Main.rand.NextFloat(0.22f, 0.38f),
                Color.Lerp(visualColor, Color.White, Main.rand.NextFloat(0.12f, 0.32f)),
                true,
                true));
        }

        float rotation = Main.rand.NextFloat(MathHelper.TwoPi);
        int rings = launched ? 5 : 3;
        for (int ring = 1; ring <= rings; ring++)
        {
            for (int i = 0; i < 5; i++)
            {
                Dust dust = Dust.NewDustPerfect(Projectile.Center, ModContent.DustType<SR25RrSquashDust>());
                dust.scale = (launched ? 6.4f : 3.8f) - ring * 0.55f;
                dust.velocity = -Vector2.UnitY.RotatedBy(MathHelper.TwoPi / 5f * i + rotation) * (ring * 1.45f + 1.7f);
                dust.noGravity = true;
                dust.color = GetRandomThemeColor(visualColor);
                dust.fadeIn = 5.8f - ring * 0.42f;
            }
        }

        Particle bloom = new SR25RrSpark(
            Projectile.Center,
            Vector2.Zero,
            Art + "BloomCircle",
            false,
            25,
            launched ? 0.92f : 0.55f,
            visualColor,
            Vector2.One,
            true,
            true,
            0,
            false,
            false,
            glowOpacity: 0.85f);
        Spawn(bloom);

        for (int i = 0; i < 8; i++)
        {
            Dust dust = Dust.NewDustPerfect(
                Projectile.Center + Main.rand.NextVector2Circular(4f, 4f),
                DustID.RainbowTorch,
                Main.rand.NextVector2Circular(2.4f, 2.4f));

            dust.noGravity = true;
            dust.scale = Main.rand.NextFloat(0.65f, 1.05f);
            dust.color = visualColor;
        }
    }

    private static Color GetRandomThemeColor(Color fallback)
    {
        if (Main.rand.NextBool(5))
            return Color.Lerp(fallback, Color.White, Main.rand.NextFloat(0.18f, 0.42f));

        return ThemePalette[Main.rand.Next(ThemePalette.Length)];
    }


    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
    {
        if (Main.dedServ)
            return;

        Color visualColor = VisualColor;
        Vector2 hitPos = Projectile.Center;

        Spawn(new SR25RrSpark(
            hitPos,
            Vector2.Zero,
            Art + "BloomCircle",
            false,
            12,
            Main.rand.NextFloat(0.28f, 0.42f),
            Color.Lerp(visualColor, Color.White, 0.25f),
            new Vector2(0.85f, 1.15f),
            glowCenter: true,
            shrinkSpeed: 0.28f,
            glowOpacity: 0.65f,
            extraRotation: Projectile.velocity.ToRotation()));

        for (int i = 0; i < 3; i++)
        {
            Spawn(new SR25RrSpark(
                hitPos + Main.rand.NextVector2Circular(3f, 3f),
                Main.rand.NextVector2Circular(2.8f, 2.8f),
                Art + "PulseStar",
                false,
                Main.rand.Next(9, 14),
                Main.rand.NextFloat(0.06f, 0.11f),
                Color.Lerp(GetRandomThemeColor(visualColor), Color.White, Main.rand.NextFloat(0.18f, 0.4f)),
                Vector2.One,
                glowCenter: true,
                shrinkSpeed: 0.3f,
                glowOpacity: 0.58f));
        }

        for (int i = 0; i < 4; i++)
        {
            Dust dust = Dust.NewDustPerfect(
                hitPos + Main.rand.NextVector2Circular(3f, 3f),
                ModContent.DustType<SR25RrSquashDust>());
            dust.scale = Main.rand.NextFloat(0.65f, 1.05f);
            dust.velocity = Main.rand.NextVector2Circular(2.2f, 2.2f);
            dust.noGravity = true;
            dust.color = GetRandomThemeColor(visualColor);
            dust.fadeIn = 1.6f;
        }

        SpawnImpactSigil(hitPos, visualColor);
    }

    private void SpawnImpactSigil(Vector2 hitPos, Color visualColor)
    {
        Vector2 direction = Projectile.velocity.SafeNormalize(initialDirection);
        float baseRotation = direction.ToRotation() + MathHelper.PiOver2 + Main.rand.NextFloat(-0.18f, 0.18f);
        float radius = Main.rand.NextFloat(18f, 25f);

        for (int i = 0; i < 5; i++)
        {
            float angle = baseRotation + MathHelper.TwoPi * i / 5f;
            Vector2 point = hitPos + angle.ToRotationVector2() * radius;
            Vector2 nextPoint = hitPos + (angle + MathHelper.TwoPi * 2f / 5f).ToRotationVector2() * radius;
            Vector2 lineVelocity = (nextPoint - point) * 0.16f;

            Spawn(new SR25RrLine(
                point,
                lineVelocity,
                false,
                Main.rand.Next(13, 18),
                Main.rand.NextFloat(0.62f, 0.95f),
                Color.Lerp(GetRandomThemeColor(visualColor), Color.White, 0.38f) * 0.88f));

            Spawn(new SR25RrSpark(
                point,
                (point - hitPos).SafeNormalize(Vector2.UnitY) * Main.rand.NextFloat(0.7f, 1.8f),
                Art + "PulseStar",
                false,
                Main.rand.Next(12, 18),
                Main.rand.NextFloat(0.08f, 0.14f),
                Color.Lerp(visualColor, Color.White, 0.32f),
                Vector2.One,
                glowCenter: true,
                shrinkSpeed: 0.24f,
                glowOpacity: 0.72f));
        }

        for (int i = 0; i < 10; i++)
        {
            float angle = baseRotation + MathHelper.TwoPi * i / 10f;
            Vector2 burstVelocity = angle.ToRotationVector2() * Main.rand.NextFloat(2.1f, 4.8f);
            Dust dust = Dust.NewDustPerfect(hitPos, ModContent.DustType<SR25RrSquashDust>(), burstVelocity);
            dust.scale = Main.rand.NextFloat(0.8f, 1.35f);
            dust.noGravity = true;
            dust.color = GetRandomThemeColor(visualColor);
            dust.fadeIn = Main.rand.NextFloat(1.8f, 2.8f);
        }

        Spawn(new SR25RrSpark(
            hitPos,
            Vector2.Zero,
            Art + "BloomCircle",
            false,
            16,
            0.34f,
            Color.Lerp(visualColor, Color.White, 0.2f),
            Vector2.One,
            true,
            true,
            0,
            false,
            false,
            glowOpacity: 0.78f));
    }

    public override bool PreDraw(ref Color lightColor)
    {
        Texture2D texture = TextureAssets.Projectile[Type].Value;
        Texture2D bloom = ModContent.Request<Texture2D>(Art + "BloomCircle").Value;
        Texture2D star = ModContent.Request<Texture2D>(Art + "SimpleStar").Value;

        Vector2 drawPosition = Projectile.Center - Main.screenPosition;
        Vector2 origin = texture.Size() * 0.5f;
        Vector2 bloomOrigin = bloom.Size() * 0.5f;
        Color visualColor = VisualColor;
        Color outlineColor = Color.Lerp(visualColor, Color.White, 0.2f);
        Color bodyColor = Color.Lerp(visualColor, Color.White, 0.16f);
        float fadeIn = Utils.GetLerpValue(0f, 10f, timer, true);
        float fadeOut = Utils.GetLerpValue(0f, 24f, Projectile.timeLeft, true);
        float opacity = fadeIn * fadeOut;
        float launchedStretch = launched ? 0.65f : 0f;
        Vector2 needleScale = new Vector2(0.86f + squash * 0.16f, 1.12f + (1f - squash) * 1.65f + launchedStretch) * Projectile.scale;

        Main.spriteBatch.End();
        Main.spriteBatch.Begin(
            SpriteSortMode.Deferred,
            BlendState.Additive,
            SamplerState.PointClamp,
            DepthStencilState.None,
            Main.Rasterizer,
            null,
            Main.GameViewMatrix.TransformationMatrix);

        Main.EntitySpriteDraw(
            bloom,
            drawPosition,
            null,
            visualColor with { A = 0 } * 0.24f * opacity,
            Projectile.rotation,
            bloomOrigin,
            new Vector2(0.18f, 0.52f + launchedStretch * 0.25f) * Projectile.scale,
            SpriteEffects.None,
            0f);

        Main.EntitySpriteDraw(
            star,
            drawPosition,
            null,
            Color.White with { A = 0 } * 0.16f * opacity,
            Projectile.rotation,
            star.Size() * 0.5f,
            new Vector2(0.12f * squash, 0.22f + (1f - squash) * 0.22f) * Projectile.scale,
            SpriteEffects.None,
            0f);

        for (int i = 0; i < 10; i++)
        {
            Vector2 drawOffset = (MathHelper.TwoPi * i / 10f).ToRotationVector2() * 2.35f;
            Main.EntitySpriteDraw(
                texture,
                drawPosition + drawOffset,
                null,
                outlineColor with { A = 0 } * 0.5f * opacity,
                Projectile.rotation,
                origin,
                needleScale,
                SpriteEffects.None,
                0f);
        }

        Main.EntitySpriteDraw(
            texture,
            drawPosition,
            null,
            bodyColor * opacity,
            Projectile.rotation,
            origin,
            needleScale,
            SpriteEffects.None,
            0f);

        Main.spriteBatch.End();
        Main.spriteBatch.Begin(
            SpriteSortMode.Deferred,
            BlendState.AlphaBlend,
            SamplerState.PointClamp,
            DepthStencilState.None,
            Main.Rasterizer,
            null,
            Main.GameViewMatrix.TransformationMatrix);

        return false;
    }

    private Vector2 TrailOffsetFunction(float completion, Vector2 _) => Projectile.Size * 0.5f;

    internal float TrailWidthFunction(float completion, Vector2 _)
    {
        float maxWidth = Projectile.scale * (launched ? 32f : 22f);
        float curveRatio = 0.18f;

        if (completion < curveRatio)
            return MathF.Sin(completion / curveRatio * MathHelper.PiOver2) * maxWidth + curveRatio;

        return Utils.Remap(completion, curveRatio, 1f, maxWidth, 0f);
    }

    internal Color TrailColorFunction(float completion, Vector2 _)
    {
        Color trailColor = VisualColor;
        Color tailColor = Color.Lerp(trailColor, Color.Transparent, Utils.GetLerpValue(0.68f, 1f, completion, true));
        tailColor.A = 0;
        Color bodyColor = Color.Lerp(trailColor, Color.White, 0.18f);
        bodyColor.A = 0;
        return Color.Lerp(bodyColor, tailColor, completion);
    }

    internal float TrailCoreWidthFunction(float completion, Vector2 _)
    {
        float maxWidth = Projectile.scale * (launched ? 15f : 10f);
        float curveRatio = 0.18f;

        if (completion < curveRatio)
            return MathF.Sin(completion / curveRatio * MathHelper.PiOver2) * maxWidth + curveRatio;

        return Utils.Remap(completion, curveRatio, 1f, maxWidth, 0f);
    }

    internal Color TrailCoreColorFunction(float completion, Vector2 _)
    {
        Color bodyColor = Color.Lerp(Color.White, VisualColor, 0.25f);
        bodyColor.A = 0;
        Color tailColor = Color.Lerp(bodyColor, Color.Transparent, Utils.GetLerpValue(0.76f, 1f, completion, true));
        tailColor.A = 0;
        return Color.Lerp(bodyColor, tailColor, completion);
    }

}
