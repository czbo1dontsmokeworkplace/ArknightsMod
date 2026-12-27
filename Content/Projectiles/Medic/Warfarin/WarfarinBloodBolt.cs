using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.Medic.Warfarin;

public sealed class WarfarinBloodBolt : ModProjectile
{
    public override string Texture => "Terraria/Images/Extra_98";

    public override void SetStaticDefaults()
    {
        ProjectileID.Sets.TrailCacheLength[Type] = 12;
        ProjectileID.Sets.TrailingMode[Type] = 0;
    }

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 10;
        Projectile.friendly = true;
        Projectile.DamageType = DamageClass.Summon;
        Projectile.penetrate = 2;
        Projectile.timeLeft = 180;
        Projectile.tileCollide = true;
        Projectile.ignoreWater = true;
        Projectile.usesLocalNPCImmunity = true;
        Projectile.localNPCHitCooldown = 12;
    }

    public override void AI()
    {
        Projectile.localAI[0]++;
        // 比煌的锯屑更轻、初速更高，不衰减水平速度，仍保持明显的抛物线。
        Projectile.velocity.Y = Math.Min(Projectile.velocity.Y + .12f, 16f);
        Projectile.rotation = Projectile.velocity.ToRotation();
        Lighting.AddLight(Projectile.Center, .34f, .012f, .045f);
        if (!Main.dedServ && Main.rand.NextBool(3))
        {
            Dust dust = Dust.NewDustPerfect(Projectile.Center, DustID.Blood,
                -Projectile.velocity * .06f, 20, default, .85f);
            dust.noGravity = true;
        }
    }

    public override bool OnTileCollide(Vector2 oldVelocity) => true;

    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone) => Splash(4);
    public override void OnKill(int timeLeft) => Splash(8);

    private void Splash(int count)
    {
        if (Main.dedServ)
            return;
        for (int i = 0; i < count; i++)
            Dust.NewDustPerfect(Projectile.Center, DustID.Blood,
                Main.rand.NextVector2Circular(2.4f, 2.4f) - Projectile.velocity * .08f,
                15, default, Main.rand.NextFloat(.8f, 1.2f));
    }

    public override bool PreDraw(ref Color lightColor)
    {
        var sprite = Terraria.GameContent.TextureAssets.Projectile[Terraria.ID.ProjectileID.Bullet].Value;
        Terraria.Main.EntitySpriteDraw(sprite, Projectile.Center - Terraria.Main.screenPosition, null,
            lightColor, Projectile.velocity.ToRotation() + Microsoft.Xna.Framework.MathHelper.PiOver2,
            sprite.Size() * 0.5f, Projectile.scale, Microsoft.Xna.Framework.Graphics.SpriteEffects.None);
        return false;
    }
}
