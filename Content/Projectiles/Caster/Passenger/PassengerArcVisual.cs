using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.Caster.Passenger;

public sealed class PassengerArcVisual : ModProjectile
{
    public override string Texture => "Terraria/Images/Projectile_" + ProjectileID.None;
    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 2;
        Projectile.friendly = false;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.timeLeft = 24;
        Projectile.penetrate = -1;
    }
    public override bool ShouldUpdatePosition() => false;
    public override bool? CanDamage() => false;
    public override bool PreDraw(ref Color lightColor) => false;
    public override void AI()
    {
        if (Projectile.localAI[0]++ != 0)
            return;
        Vector2 end = Projectile.Center + Projectile.velocity;
        PassengerLightningVisuals.Fracture(Projectile.Center, end, Projectile.ai[0], Projectile.identity * 397, 3f, 22);
        PassengerLightningVisuals.EmitSpan(Projectile.Center, end, Projectile.ai[0], Projectile.identity * 13);
    }
}
