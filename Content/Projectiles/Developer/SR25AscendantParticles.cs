using System;
using ArknightsMod.Common.Particle;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.Developer;

// Original Calamity spark/orb/line equations used by RR's AscendantSpirit_PROJ.
internal sealed class SR25RrSpark : Particle
{
    private readonly Color initialColor;
    private readonly string art;
    private readonly bool gravity, fadeIn, affectedByLight, additive, glowCenter, flip, noShrink;
    private readonly float originalScale, shrinkSpeed, glowCenterScale, glowOpacity, spin, colorFadeSpeed;
    private Vector2 stretch;
    private float extraRotation;
    public override string TexturePath => SR25AscendantNeedle.Art + "PulseStar";
    public override BlendState DrawBlendState => additive ? BlendState.Additive : BlendState.AlphaBlend;

    internal SR25RrSpark(Vector2 position, Vector2 velocity, string texture, bool affectedByGravity, int lifetime,
        float scale, Color color, Vector2 stretch, bool useAddativeBlend = true, bool glowCenter = false,
        float extraRotation = 0, bool fadeIn = false, bool affectedByLight = false, float shrinkSpeed = 0,
        float glowCenterScale = 1, float glowOpacity = 1, bool flipHorizontal = false, bool noShrink = false,
        float spin = 0, float colorFadeSpeed = 3)
    {
        Position = position; Velocity = velocity; this.stretch = stretch; art = texture;
        initialColor = Color = color; Lifetime = lifetime; originalScale = scale; Scale = fadeIn ? 0 : scale;
        gravity = affectedByGravity; additive = useAddativeBlend; this.glowCenter = glowCenter;
        this.extraRotation = extraRotation; this.fadeIn = fadeIn; this.affectedByLight = affectedByLight;
        this.shrinkSpeed = shrinkSpeed; this.glowCenterScale = glowCenterScale;
        this.glowOpacity = glowOpacity; flip = flipHorizontal; this.noShrink = noShrink;
        this.spin = spin; this.colorFadeSpeed = colorFadeSpeed;
    }

    public override void Update()
    {
        if (!fadeIn)
        {
            if (!noShrink) Scale *= .95f;
            Color = Color.Lerp(initialColor, Color.Transparent, MathF.Pow(LifetimeRatio, colorFadeSpeed));
        }
        else Scale = MathHelper.Lerp(Scale, originalScale, LifetimeRatio < .5f ? .2f : -.21f);
        Velocity *= .95f;
        if (Velocity.Length() < 12f && gravity) { Velocity.X *= .94f; Velocity.Y += .25f; }
        extraRotation += spin;
        Rotation = Velocity.ToRotation() + MathHelper.PiOver2 + extraRotation;
        stretch.X *= 1f - .2f * shrinkSpeed;
        stretch.Y *= 1f + .2f * shrinkSpeed;
    }

    public override void Draw()
    {
        Texture2D texture = ModContent.Request<Texture2D>(art, AssetRequestMode.ImmediateLoad).Value;
        Vector2 scale = stretch * Scale;
        Color col = affectedByLight ? Lighting.GetColor((Position / 16f).ToPoint()).MultiplyRGB(Color) : Color;
        float fade = MathF.Pow(LifetimeRatio, 3f);
        SpriteEffects flipEffect = flip ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
        Main.spriteBatch.Draw(texture, Position - Main.screenPosition, null, Color.Lerp(col, Color.Transparent, fade),
            Rotation, texture.Size() * .5f, scale, flipEffect, 0f);
        if (glowCenter)
            Main.spriteBatch.Draw(texture, Position - Main.screenPosition, null,
                Color.Lerp(Color.Lerp(col, Color.White, .8f), Color.Transparent, fade) * glowOpacity,
                Rotation, texture.Size() * .5f, scale * .8f * glowCenterScale, flipEffect, 0f);
    }
}

internal sealed class SR25RrOrb : Particle
{
    private readonly Color initial;
    private readonly bool gravity, additive, glowCenter;
    private float fadeOut = 1f;
    public override string TexturePath => SR25AscendantNeedle.Art + "GlowOrbParticle";
    public override BlendState DrawBlendState => additive ? BlendState.Additive : BlendState.AlphaBlend;

    internal SR25RrOrb(Vector2 position, Vector2 velocity, bool gravity, int lifetime, float scale,
        Color color, bool additive = true, bool important = false, bool glowCenter = true)
    {
        Position = position; Velocity = velocity; this.gravity = gravity; Lifetime = lifetime; Scale = scale;
        initial = Color = color; this.additive = additive; this.glowCenter = glowCenter;
    }

    public override void Update()
    {
        fadeOut -= .1f;
        Scale *= .93f;
        Color = Color.Lerp(initial, initial * .2f, MathF.Pow(LifetimeRatio, 3f));
        Velocity *= .95f;
        if (Velocity.Length() < 12f && gravity) { Velocity.X *= .94f; Velocity.Y += .25f; }
        Rotation = Velocity.ToRotation() + MathHelper.PiOver2;
    }

    public override void Draw()
    {
        Main.spriteBatch.Draw(Texture, Position - Main.screenPosition, null, Color, Rotation,
            Texture.Size() * .5f, Scale, SpriteEffects.None, 0f);
        if (glowCenter)
            Main.spriteBatch.Draw(Texture, Position - Main.screenPosition, null, Color.White * fadeOut,
                Rotation, Texture.Size() * .5f, Scale * .5f, SpriteEffects.None, 0f);
    }
}

internal sealed class SR25RrLine : Particle
{
    private readonly Color initial;
    private readonly bool gravity;
    public override string TexturePath => SR25AscendantNeedle.Art + "DrainLineBloom";
    public override BlendState DrawBlendState => BlendState.Additive;

    internal SR25RrLine(Vector2 position, Vector2 velocity, bool gravity, int lifetime, float scale, Color color)
    {
        Position = position; Velocity = velocity; this.gravity = gravity; Lifetime = lifetime; Scale = scale;
        initial = Color = color;
    }

    public override void Update()
    {
        Scale *= .95f;
        Color = Color.Lerp(initial, Color.Transparent, MathF.Pow(LifetimeRatio, 3f));
        Velocity *= .95f;
        if (Velocity.Length() < 12f && gravity) { Velocity.X *= .94f; Velocity.Y += .25f; }
        Rotation = Velocity.ToRotation() + MathHelper.PiOver2;
    }

    public override void Draw()
    {
        Vector2 scale = new Vector2(.5f, 1.6f) * Scale;
        Main.spriteBatch.Draw(Texture, Position - Main.screenPosition, null, Color, Rotation,
            Texture.Size() * .5f, scale, SpriteEffects.None, 0f);
        Main.spriteBatch.Draw(Texture, Position - Main.screenPosition, null, Color, Rotation,
            Texture.Size() * .5f, scale * new Vector2(.45f, 1f), SpriteEffects.None, 0f);
    }
}

public sealed class SR25RrSquashDust : ModDust
{
    public override string Texture => SR25AscendantNeedle.Art + "BasicCircle";

    public override void OnSpawn(Dust dust) => dust.scale *= Main.rand.NextFloat(.8f, 1f);

    public override bool Update(Dust dust)
    {
        float fadeSpeed = dust.fadeIn + 1f;
        dust.rotation = dust.velocity.ToRotation() + MathHelper.PiOver2;
        dust.velocity *= .96f;
        if (dust.noGravity) dust.scale -= .045f * fadeSpeed;
        else
        {
            dust.scale -= .03f * fadeSpeed;
            dust.velocity.Y += Main.rand.NextFloat(.1f, .35f) * fadeSpeed;
        }
        if (!dust.noLightEmittence)
            Lighting.AddLight(dust.position, dust.color.ToVector3() * MathHelper.Clamp(dust.scale * .8f, 0f, 1f));
        if (dust.scale <= 0f) dust.active = false;
        dust.position += dust.velocity;
        return false;
    }

    public override bool PreDraw(Dust dust)
    {
        Texture2D bloom = ModContent.Request<Texture2D>(SR25AscendantNeedle.Art + "BloomCircle").Value;
        Texture2D solid = ModContent.Request<Texture2D>(SR25AscendantNeedle.Art + "BasicCircle").Value;
        Vector2 squash = new(Utils.Remap(dust.velocity.Length(), 2f, 7f, 1f, .5f),
            Utils.Remap(dust.velocity.Length(), 2f, 7f, 1f, 2.5f));
        Vector2 center = dust.position - Main.screenPosition;
        float alpha = Utils.GetLerpValue(255, 0, dust.alpha);
        Main.spriteBatch.Draw(bloom, center, null, dust.color with { A = 0 } * alpha, dust.rotation,
            bloom.Size() * .5f, squash * dust.scale * .1f, SpriteEffects.None, 0f);
        if (dust.alpha < 1)
            Main.spriteBatch.Draw(bloom, center, null, dust.color with { A = 0 } * .85f * alpha, dust.rotation,
                bloom.Size() * .5f, squash * dust.scale * .04f, SpriteEffects.None, 0f);
        if (!dust.noLight)
            Main.spriteBatch.Draw(solid, center, null, Color.Lerp(dust.color, Color.White, .3f) with { A = 0 } * alpha,
                dust.rotation, solid.Size() * .5f, squash * dust.scale * .075f, SpriteEffects.None, 0f);
        return false;
    }
}
