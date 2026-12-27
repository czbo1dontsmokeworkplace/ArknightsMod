using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.Sniper.Exusiai
{
    public class Exusiai_Gun_Effect : ModProjectile
    {
        public override string Texture => "Terraria/Images/Extra_98";
        public override void SetDefaults()
        {
            Projectile.width = Projectile.height = 8;
            Projectile.penetrate = -1;
            Projectile.timeLeft = 10;
            Projectile.ignoreWater = true;
            Projectile.tileCollide = false;
        }

        public override void AI()
        {
            Projectile.rotation = Projectile.velocity.RotatedBy(MathHelper.PiOver2).ToRotation();

            Projectile.velocity -= Projectile.velocity * 0.1f;
            Projectile.Opacity -= 0.1f;

            Lighting.AddLight(Projectile.Center, 0.48f, 0.33f, 0.11f);

            base.AI();
        }
        public override bool PreDraw(ref Color lightColor)
{ global::ArknightsMod.Content.Projectiles.ClassicWeaponVisuals.Sprite(Projectile.Center, 12 * Projectile.scale, Projectile.rotation, Terraria.ID.ProjectileID.Bullet, Color.Orange * Projectile.Opacity); return false; }
    }
}
