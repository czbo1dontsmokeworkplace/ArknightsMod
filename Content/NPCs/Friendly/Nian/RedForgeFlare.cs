using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.NPCs.Friendly;

public sealed class RedForgeFlare : ModProjectile
{
    public override string Texture => "Terraria/Images/MagicPixel";
    private const int Life = 26;
    private bool burstPlayed;

    internal static void Spawn(Terraria.DataStructures.IEntitySource source, Vector2 center, Vector2 axis, int owner,
        int kind, int weak = 0, bool smith = false) =>
        Projectile.NewProjectile(source, center, axis, ModContent.ProjectileType<RedForgeFlare>(), 0, 0f, owner, kind, weak, smith ? 1f : 0f);

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 2;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.timeLeft = Life;
    }
    public override bool? CanDamage() => false;
    public override bool ShouldUpdatePosition() => false;
    public override void AI()
    {
        if (burstPlayed || Main.dedServ) return;
        burstPlayed = true;
        bool hot = Projectile.ai[0] < 0 || Projectile.ai[1] != 0;
        bool smith = Projectile.ai[2] != 0f;
        Vector2 axis = Projectile.velocity.SafeNormalize(Vector2.UnitX);
        SoundEngine.PlaySound((hot ? SoundID.Item34 : SoundID.Item37) with { Volume = .62f, Pitch = hot ? -.25f : -.45f },
            Projectile.Center);
        int style = (int)Projectile.ai[0];
        int element = style == 3 ? DustID.IceTorch : style == 4 ? DustID.GreenTorch : style == 5 ? DustID.PurpleTorch : DustID.Torch;
        int particles = hot ? 18 : 36;
        for (int i = 0; i < particles; i++)
        {
            float angle = (smith ? MathHelper.TwoPi : 1.7f) * (i / (float)particles - .5f);
            Vector2 movement = axis.RotatedBy(angle) * Main.rand.NextFloat(1.1f, hot ? 5f : 11f);
            var dust = Dust.NewDustPerfect(Projectile.Center, i % 4 == 0 ? DustID.Smoke :
                style <= 2 && i % 3 == 0 ? DustID.InfernoFork : element, movement, 80, default, Main.rand.NextFloat(.95f, 2.1f));
            dust.noGravity = i % 4 != 0;
        }
    }
    public override bool PreDraw(ref Color lightColor)
    {
        float age = 1f - Projectile.timeLeft / (float)Life;
        float fade = (1 - age) * (1 - age);
        Vector2 pos = Projectile.Center - Main.screenPosition;
        float r = Projectile.velocity.ToRotation();
        bool hot = Projectile.ai[0] < 0 || Projectile.ai[1] != 0;
        Texture2D ring = ModContent.Request<Texture2D>("ArknightsMod/Assets/GrayScaleTexture/WhiteRing").Value;
        Texture2D flash = ModContent.Request<Texture2D>("ArknightsMod/Content/Textures/PassengerImpactFlash").Value;
        ForgeKind kind = (ForgeKind)Math.Clamp((int)Projectile.ai[0] - 1, 1, (int)ForgeKind.SmallWonders);
        Color red = NianKiln.Tint(kind);
        red.A = 0;
        red *= fade;
        bool smith = Projectile.ai[2] != 0f;
        float expansion = 1f - fade;
        float diameter = (hot ? 59f : smith ? 136f : 99f) * (.36f + expansion);
        NianKiln.Fire(pos, new Vector2(diameter, diameter * (smith ? .68f : .92f)), kind,
            (1f - age) * (hot ? .39f : .89f), true, smith ? 0f : r).Draw(Main.spriteBatch);
        if (smith)
        {
            NianKiln.Hearth(Main.spriteBatch, pos, kind, 94f, 1f - age, (int)kind * .13f);
            NianKiln.Seal(pos, kind, 3, Color.Wheat * (1f - age));
        }
        Color gold = new Color(255, 216, 129, 0) * (fade * .88f);
        float size = (hot ? 45 : 110) * (.28f + age);
        Main.EntitySpriteDraw(ring, pos, null, red, r, ring.Size() / 2,
            new Vector2(size / ring.Width, size * .62f / ring.Height), SpriteEffects.None);
        if (!hot)
        {
            Main.EntitySpriteDraw(ring, pos + Projectile.velocity * 15 * age, null, gold, r, ring.Size() / 2,
                new Vector2(size * .72f / ring.Width, size / ring.Height), SpriteEffects.None);
            Main.EntitySpriteDraw(flash, pos, null, red, r, flash.Size() / 2,
                new Vector2(160f / flash.Width, 48f / flash.Height) * (.65f + age), SpriteEffects.None);
            Main.EntitySpriteDraw(flash, pos, null, gold, r, flash.Size() / 2,
                new Vector2(90f / flash.Width, 29f / flash.Height) * (.72f + age), SpriteEffects.None);
        }
        return false;
    }
}
