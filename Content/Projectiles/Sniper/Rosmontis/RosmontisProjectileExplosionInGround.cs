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
	private float Radius => Attack == RosmontisAttack.TerminalBlockade ? 240f : 120f;

	public override string Texture => RosmontisProjectileBase.Art + "RosmontisImpactRubble";

	public override void SetDefaults() {
		// The broad phase encloses the largest secondary hit. Colliding clips it to the visible wave.
		Projectile.width = Projectile.height = 480;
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
		float reach = Radius * RosmontisImpactVisuals.WaveReach(Progress);
        Vector2 delta = targetHitbox.ClosestPointInRect(center) - center;
        return System.Math.Abs(delta.X) <= reach && System.Math.Abs(delta.Y) <= reach;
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
        float reach = Radius * RosmontisImpactVisuals.WaveReach(Progress);
        OperatorStroke.Ring(Projectile.Center, reach, Color.White, (1 - Progress) * .8f);
        for (int x = -1; x <= 1; x += 2)
        for (int y = -1; y <= 1; y += 2)
        {
            Vector2 corner = Projectile.Center + new Vector2(x, y) * reach;
            OperatorStroke.Line(corner, corner - Vector2.UnitX * x * reach * .45f, Color.White, 1.5f, (1 - Progress) * .66f);
            OperatorStroke.Line(corner, corner - Vector2.UnitY * y * reach * .45f, Color.White, 1.5f, (1 - Progress) * .66f);
        }
        if (Attack == RosmontisAttack.TerminalBlockade)
            OperatorStroke.Ring(Projectile.Center, reach * .91f, Color.AliceBlue, 1 - Progress);
		return false;
	}
}
