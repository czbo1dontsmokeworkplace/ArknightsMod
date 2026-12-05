using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.Sniper.Rosmontis;

public class RosmontisProjectileExplosionInAir : ModProjectile
{
	internal const int Duration = 22;
	internal const float Radius = 76f;
	private float Progress => 1f - Projectile.timeLeft / (float)Duration;

	public override string Texture => RosmontisProjectileBase.Art + "RosmontisStoneFragments";

	public override void SetDefaults() {
		Projectile.width = Projectile.height = (int)(Radius * 2);
		Projectile.DamageType = DamageClass.Ranged;
		Projectile.friendly = true;
		Projectile.ignoreWater = true;
		Projectile.tileCollide = false;
		Projectile.timeLeft = Duration;
		Projectile.penetrate = -1;
		Projectile.usesLocalNPCImmunity = true;
		Projectile.localNPCHitCooldown = -1;
	}

	public override void AI() {
		if (Main.dedServ)
			return;

		if (Projectile.localAI[0] == 0) {
			Projectile.localAI[0] = 1f;
			RosmontisImpactVisuals.PlayImpact(Projectile.Center, RosmontisAttack.MarkSword, true);
		}
	}

	public override bool? CanDamage() => Progress < .63f ? null : false;

	public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) =>
		RosmontisImpactVisuals.IntersectsWave(Projectile.Center, Radius * RosmontisImpactVisuals.WaveReach(Progress), targetHitbox);

	public override bool PreDraw(ref Color lightColor) {
		RosmontisImpactVisuals.DrawAir(Projectile, Progress, Radius);
		return false;
	}
}
