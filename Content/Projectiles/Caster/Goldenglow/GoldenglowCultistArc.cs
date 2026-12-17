using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.Caster.Goldenglow;

/// <summary>The Lunatic Cultist arc's native AI and texture, isolated from the hostile original.</summary>
public sealed class GoldenglowCultistArc : ModProjectile
{
    public override string Texture => $"Terraria/Images/Projectile_{ProjectileID.CultistBossLightningOrbArc}";

    internal static bool IsPrimaryStrike(int mode, int damage) => damage > 0 && mode is >= 0 and < 3;

    internal static bool ConsumeArcOnHit(ref bool spent, int mode, int damageDone, bool authority)
    {
        if (!authority || spent || !IsPrimaryStrike(mode, damageDone))
            return false;
        spent = true;
        return true;
    }

    internal static void Spawn(IEntitySource source, Vector2 target, int owner, int damage, float knockback)
    {
        if (owner != Main.myPlayer || !float.IsFinite(target.X) || !float.IsFinite(target.Y))
            return;
        const float fall = 210f;
        Vector2 origin = target - Vector2.UnitY * fall;
        Projectile.NewProjectile(source, origin, Vector2.UnitY * 7f,
            ModContent.ProjectileType<GoldenglowCultistArc>(), Math.Max(1, (int)(damage * .22f)),
            knockback * .2f, owner, MathHelper.PiOver2, Main.rand.Next(100), target.Y + 16f);
    }

    public override void SetStaticDefaults()
    {
        ProjectileID.Sets.TrailCacheLength[Type] = 20;
        ProjectileID.Sets.TrailingMode[Type] = 1;
        ProjectileID.Sets.DrawScreenCheckFluff[Type] = 360;
    }

    public override void SetDefaults()
    {
        Projectile.CloneDefaults(ProjectileID.CultistBossLightningOrbArc);
        AIType = ProjectileID.CultistBossLightningOrbArc;
        Projectile.DamageType = DamageClass.Magic;
        Projectile.friendly = true;
        Projectile.hostile = false;
        Projectile.tileCollide = false;
        Projectile.penetrate = -1;
        Projectile.usesLocalNPCImmunity = true;
        Projectile.localNPCHitCooldown = -1;
        Projectile.timeLeft = 170;
    }

    public override void AI()
    {
        if (Projectile.Center.Y >= Projectile.ai[2] && Projectile.velocity != Vector2.Zero)
        {
            Projectile.velocity = Vector2.Zero;
            Projectile.localAI[1] = 1f;
        }
    }

    public override bool? CanHitNPC(NPC target) => target.CanBeChasedBy() ? null : false;
    public override bool CanHitPvp(Player target) => false;

    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
    {
        for (int i = 0; i < Projectile.oldPos.Length && Projectile.oldPos[i] != Vector2.Zero; i++)
        {
            projHitbox.Location = Projectile.oldPos[i].ToPoint();
            if (projHitbox.Intersects(targetHitbox)) return true;
        }
        return false;
    }

    public override bool PreDraw(ref Color lightColor)
    {
        Texture2D native = TextureAssets.Extra[33].Value;
        Vector2 origin = Projectile.Size * .5f + Vector2.UnitY * Projectile.gfxOffY - Main.screenPosition;
        Vector2 end = Projectile.Center + Vector2.UnitY * Projectile.gfxOffY - Main.screenPosition;
        for (int layer = 0; layer < 3; layer++)
        {
            DelegateMethods.c_1 = (layer switch
            {
                0 => new Color(104, 66, 255, 0),
                1 => new Color(113, 251, 255, 0),
                _ => new Color(255, 255, 255, 0)
            }) * .5f;
            DelegateMethods.f_1 = 1f;
            Vector2 scale = new(Projectile.scale * (.22f - .08f * layer));
            for (int i = Projectile.oldPos.Length - 1; i >= 1; i--)
                if (Projectile.oldPos[i] != Vector2.Zero && Projectile.oldPos[i - 1] != Vector2.Zero)
                    Utils.DrawLaser(Main.spriteBatch, native, Projectile.oldPos[i] + origin,
                        Projectile.oldPos[i - 1] + origin, scale, DelegateMethods.LightningLaserDraw);
            if (Projectile.oldPos[0] != Vector2.Zero)
                Utils.DrawLaser(Main.spriteBatch, native, Projectile.oldPos[0] + origin, end, scale,
                    DelegateMethods.LightningLaserDraw);
        }
        return false;
    }
}
