using System;
using ArknightsMod.Common.VisualEffects;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Items.BossArsenal.MaterialistBoomerang;

internal static class MaterialistFluxVisuals
{
    private static readonly Color Cyan = new(66, 215, 234);
    private static readonly Color Amber = new(255, 155, 45);
    private static readonly Color WhiteGold = new(255, 234, 183);
    private static readonly Color Violet = new(150, 102, 241);

    private static Color Add(Color c, float opacity) => (c with { A = 0 }) * opacity;

    internal static void SpiralDust(Projectile p, int age, float spread, bool compact)
    {
        Vector2 forward = p.velocity.SafeNormalize(Vector2.UnitX);
        Vector2 sideways = new(-forward.Y, forward.X);
        int strands = compact ? 2 : 4;
        for (int i = 0; i < strands; i++)
        {
            float t = age * .27f + MathHelper.TwoPi * i / strands;
            float amplitude = MathF.Sin(t) * spread;
            float wake = (i + 1f) * (compact ? 2f : 5f);
            Vector2 where = p.Center + sideways * amplitude - forward * wake;
            Vector2 drift = sideways * MathF.Cos(t) * .46f - forward * (compact ? .75f : 2.1f);
            bool gold = i % 2 == 0;
            Dust d = Dust.NewDustPerfect(where, gold ? DustID.GoldCoin : DustID.Electric, drift, 115,
                gold ? Amber : Cyan, compact ? .69f : .95f);
            d.noGravity = true;
        }
    }

    internal static void Impact(Vector2 point, bool returningBlade)
    {
        SoundStyle cue = (returningBlade ? SoundID.Item93 : SoundID.Item94) with
            { Volume = returningBlade ? .46f : .22f, Pitch = returningBlade ? .12f : .35f, MaxInstances = 4 };
        SoundEngine.PlaySound(cue, point);
        int count = returningBlade ? 28 : 10;
        float phase = Main.rand.NextFloat(MathHelper.TwoPi);
        for (int i = 0; i < count; i++)
        {
            float angle = phase + MathHelper.TwoPi * i / count;
            Vector2 dir = angle.ToRotationVector2();
            bool gold = i % 3 == 0;
            Vector2 origin = point + dir * Main.rand.NextFloat(3f, returningBlade ? 17f : 9f);
            Color tone = gold ? Amber : Color.Lerp(Cyan, WhiteGold, Main.rand.NextFloat(.12f, .46f));
            Dust d = Dust.NewDustPerfect(origin, gold ? DustID.GoldCoin : DustID.Electric,
                dir * Main.rand.NextFloat(1.5f, returningBlade ? 7.8f : 3.9f), 95, tone,
                Main.rand.NextFloat(.72f, returningBlade ? 1.55f : 1.1f));
            d.noGravity = true;
        }
    }

    private static void Stamp(Texture2D art, Vector2 location, float rotation, float scale, Color color)
        => Main.EntitySpriteDraw(art, location - Main.screenPosition, null, color, rotation,
            art.Size() * .5f, scale, SpriteEffects.None, 0f);

    internal static void BladeTrail(Projectile p, Texture2D art, Color worldLight)
    {
        art = EffectAlphaMasks.ForAlphaBlend(art);
        float charge = MathHelper.Clamp(p.ai[2], 0f, 1f);
        Color tint = Color.Lerp(Cyan, Amber, charge * .78f);
        const float size = 58f;
        float s = size / Math.Max(art.Width, art.Height);
        for (int i = p.oldPos.Length - 1; i >= 1; i--)
        {
            if (p.oldPos[i] == Vector2.Zero) continue;
            float fade = 1f - (float)i / p.oldPos.Length;
            Stamp(art, p.oldPos[i] + p.Size * .5f, p.oldRot[i], s * (0.94f + fade * .08f),
                Add(tint, fade * fade * .23f));
        }
        Stamp(art, p.Center, p.rotation, s * 1.07f, Add(tint, .36f + .13f * charge));
        Stamp(art, p.Center, p.rotation, s, Color.Lerp(worldLight, Color.White, .48f));
    }

    internal static void Battery(Projectile p, Texture2D sprite)
    {
        bool hot = (int)p.ai[0] % 2 == 0;
        Color tint = hot ? WhiteGold : Cyan;
        float s = 29f / Math.Max(sprite.Width, sprite.Height);
        float fade = Utils.GetLerpValue(0f, 12f, p.timeLeft, true);
        for (int i = p.oldPos.Length - 1; i >= 2; i -= 2)
            if (p.oldPos[i] != Vector2.Zero)
                Stamp(sprite, p.oldPos[i] + p.Size * .5f, p.oldRot[i], s,
                    Add(hot ? Amber : Cyan, fade * (1f - (float)i / p.oldPos.Length) * .31f));
        Stamp(sprite, p.Center, p.rotation, s * 1.21f, Add(hot ? Amber : Cyan, .66f * fade));
        Stamp(sprite, p.Center, p.rotation, s, Color.Lerp(tint, Color.White, .43f) * fade);
    }

    internal static void LightningBall(Projectile p, int age, int life, Texture2D core)
    {
        core = EffectAlphaMasks.ForAlphaBlend(core);
        Texture2D swirl = EffectAlphaMasks.ForAlphaBlend(ModContent.Request<Texture2D>(MaterialistFluxBoomerang.ArtRoot + "FluxTwirl",
            AssetRequestMode.ImmediateLoad).Value);
        float fade = Utils.GetLerpValue(0f, 16f, p.timeLeft, true);
        float heat = MathHelper.Clamp(p.ai[2], 0f, 1f);
        float pulse = 1f + .08f * MathF.Sin(age * .27f);
        float size = (78f + 14f * heat) * pulse;
        float s = size / Math.Max(swirl.Width, swirl.Height);
        for (int i = p.oldPos.Length - 1; i >= 2; i -= 2)
            if (p.oldPos[i] != Vector2.Zero)
                Stamp(swirl, p.oldPos[i] + p.Size * .5f, p.oldRot[i], s * (.68f + .32f * (1f - i / (float)p.oldPos.Length)),
                    Add(Color.Lerp(Cyan, Violet, .32f), fade * (1f - i / (float)p.oldPos.Length) * .28f));

        for (int i = 0; i < 4; i++)
        {
            float rotate = MathHelper.TwoPi * i / 3f - p.rotation * 1.8f;
            float gleam = .46f + .23f * MathF.Sin(age * .2f + i);
            Color color = Color.Lerp(i == 3 ? Amber : Cyan, Color.White, gleam);
            Stamp(swirl, p.Center, rotate, s * (1f - i * .075f), Add(color, fade * .64f));
        }
        float coreSize = 37f / Math.Max(core.Width, core.Height) * pulse;
        Stamp(core, p.Center, -.4f * p.rotation, coreSize * 1.3f, Add(Cyan, .71f * fade));
        Stamp(core, p.Center, p.rotation * .55f, coreSize * .66f, Add(WhiteGold, .90f * fade));
    }
}
