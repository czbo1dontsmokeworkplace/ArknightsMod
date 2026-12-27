using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.Caster.Valarqvin
{
    public class ValarqvinHitParticle : ModProjectile
    {
        public override string Texture => ArknightsMod.noTexture;
        public override void SetDefaults()
        {
            Projectile.width = 2;
            Projectile.height = 2;
            Projectile.friendly = false;
            Projectile.hostile = false;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.penetrate = -1;
            Projectile.timeLeft = 12;
        }
        public override bool? CanDamage() => false;
        public override void AI()
        {
            if (!Main.dedServ && Projectile.timeLeft % 3 == 0)
                Dust.NewDust(Projectile.position, 2, 2, DustID.Electric);
        }
    }
}
