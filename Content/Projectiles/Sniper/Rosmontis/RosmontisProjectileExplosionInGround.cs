using ArknightsMod.Content.Buffs;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;
using Terraria.ID;

namespace ArknightsMod.Content.Projectiles.Sniper.Rosmontis;

public class RosmontisProjectileExplosionInGround : ModProjectile
{
	internal const int Duration = 29;
	private RosmontisAttack Attack => (RosmontisAttack)(int)Projectile.ai[0];
	private float Progress => 1f - Projectile.timeLeft / (float)Duration;
	private float Radius => Attack switch {
		RosmontisAttack.TerminalBlockade => 132f,
		RosmontisAttack.ExpandingMind => 62f,
		_ => 46f
	};

	public override string Texture => RosmontisProjectileBase.Art + "RosmontisImpactRubble";

	public override void SetDefaults() {
		// The broad phase encloses the largest secondary hit. Colliding clips it to the visible wave.
		Projectile.width = Projectile.height = 264;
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
			RosmontisImpactVisuals.PlayImpact(Projectile.Center, Attack, false);
		}
		if (Progress < .35f)
			Lighting.AddLight(Projectile.Center, RosmontisImpactVisuals.EnergyColor(Attack).ToVector3() * (.24f * (1f - Progress * 2f)));
	}

	public override bool? CanDamage() => Progress < .65f ? null : false;

	public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) {
		Vector2 center = Projectile.Center;
		return targetHitbox.Top <= center.Y + 2f
			&& RosmontisImpactVisuals.IntersectsWave(center, Radius * RosmontisImpactVisuals.WaveReach(Progress), targetHitbox);
	}

	public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone) {
		if (Attack == RosmontisAttack.TerminalBlockade && OperatorStunNPC.CanStun(target)) {
			if (Main.netMode == NetmodeID.MultiplayerClient)
				target.AddBuff(ModContent.BuffType<StunDebuff>(), 60);
			else
				OperatorStunNPC.TryApply(target, 60);
		}
		RosmontisModPlayer.TriggerMarkedBurst(Projectile, target, Attack);
	}

	public override bool PreDraw(ref Color lightColor) {
		RosmontisImpactVisuals.DrawGround(Projectile, Attack, Progress, Radius, lightColor);
		return false;
	}
}
