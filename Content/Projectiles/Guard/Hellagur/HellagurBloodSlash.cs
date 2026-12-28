using ArknightsMod.Common.Particle.T;
using System;
using ArknightsMod.Common.Particle;
using ArknightsMod.Content.Projectiles.BasePROJ;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.Guard.Hellagur
{
	/// <summary>S3「满月」专属血月刀气。继承母刀伤害，可贯穿多个敌人，但仍受物块阻挡。</summary>
	public class HellagurBloodSlash : ModProjectile
	{
		private const int Life = 22;
		private const float BackReach = 48f;
		private const float FrontReach = 90f;

		public override string Texture => "Terraria/Images/MagicPixel";

		public override void SetStaticDefaults() {
			ProjectileID.Sets.TrailCacheLength[Type] = 6;
			ProjectileID.Sets.TrailingMode[Type] = 0;
		}

		public override void SetDefaults() {
			Projectile.width = 54;
			Projectile.height = 54;
			Projectile.friendly = true;
			Projectile.penetrate = -1;
			Projectile.usesLocalNPCImmunity = true;
			Projectile.localNPCHitCooldown = -1;
			Projectile.tileCollide = true;
			Projectile.ignoreWater = true;
			Projectile.DamageType = DamageClass.Melee;
			Projectile.aiStyle = -1;
			Projectile.timeLeft = Life;
		}

		public override void AI() {
			if (Projectile.velocity.LengthSquared() < 0.01f) {
				Projectile.Kill();
				return;
			}

			Projectile.rotation = Projectile.velocity.ToRotation();
			Vector2 direction = Projectile.rotation.ToRotationVector2();
			// 用刀光前缘预探测墙体，避免穿墙。
			if (!Collision.CanHitLine(Projectile.Center, 1, 1,
				Projectile.Center + direction * FrontReach, 1, 1)) {
				SpawnWallImpact(Projectile.velocity);
				Projectile.Kill();
				return;
			}
			Projectile.velocity *= 0.98f;
			float intensity = MathHelper.Clamp(Projectile.ai[0], 0f, 1f);
			Lighting.AddLight(Projectile.Center, new Vector3(1f, 0.18f, 0.065f) * (0.85f + intensity * 0.3f));

			if (!Main.dedServ) {
				Vector2 normal = new(-direction.Y, direction.X);
				for (int i = 0; i < 2; i++) {
					float along = Main.rand.NextFloat(-BackReach, FrontReach);
					Vector2 position = Projectile.Center + direction * along + normal * Main.rand.NextFloat(-14f, 14f);
					Dust dust = Dust.NewDustPerfect(position, i == 0 && Main.rand.NextBool(3) ? DustID.GoldFlame : DustID.Blood,
						Projectile.velocity * 0.1f + normal * Main.rand.NextFloat(-1.4f, 1.4f), 25,
						i == 0 ? new Color(255, 186, 82) : new Color(255, 62, 48), Main.rand.NextFloat(0.9f, 1.45f));
					dust.noGravity = true;
				}

				if (Main.rand.NextBool(2)) {
					Color streakColor = Main.rand.NextBool(4)
						? new Color(255, 226, 166)
						: new Color(224, 28, 48);
					var streak = new T_Streak_Particle(
						Projectile.Center + normal * Main.rand.NextFloat(-20f, 20f),
						-Projectile.velocity * Main.rand.NextFloat(0.04f, 0.1f) + Main.rand.NextVector2Circular(0.5f, 0.5f),
						Main.rand.Next(10, 17), Main.rand.NextFloat(0.38f, 0.7f), streakColor, true) {
						Deformation = new Vector2(0.3f, Main.rand.NextFloat(1.8f, 2.8f))
					};
					streak.Spawn();
				}
			}
		}

		public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone) {
			if (Main.dedServ)
				return;

			Vector2 direction = Projectile.velocity.SafeNormalize(Vector2.UnitX);
			HellagurOdachiSwing.SpawnHitParticles(target.Center, true, direction);
			for (int i = 0; i < 10; i++) {
				Dust dust = Dust.NewDustPerfect(target.Center + Main.rand.NextVector2Circular(12f, 12f),
					i % 3 == 0 ? DustID.GoldFlame : DustID.Blood,
					direction.RotatedByRandom(0.85f) * Main.rand.NextFloat(2.2f, 6.4f), 20,
					new Color(255, 104, 58), Main.rand.NextFloat(0.85f, 1.35f));
				dust.noGravity = true;
			}
		}

		public override bool OnTileCollide(Vector2 oldVelocity) {
			SpawnWallImpact(oldVelocity);
			return true;
		}

		private void SpawnWallImpact(Vector2 oldVelocity) {
			if (!Main.dedServ) {
				SoundEngine.PlaySound(SoundID.Item10 with { Volume = 0.3f, Pitch = -0.25f }, Projectile.Center);
				for (int i = 0; i < 12; i++) {
					Dust dust = Dust.NewDustPerfect(Projectile.Center,
						i % 4 == 0 ? DustID.GoldFlame : DustID.Blood,
						-oldVelocity.SafeNormalize(Vector2.UnitX).RotatedByRandom(0.9f) * Main.rand.NextFloat(1.2f, 3.8f),
						35, new Color(255, 108, 55), Main.rand.NextFloat(0.75f, 1.2f));
					dust.noGravity = true;
				}
			}
		}

		public override bool PreDraw(ref Color lightColor) {
			if (Main.dedServ)
				return false;

			float lowHealth = MathHelper.Clamp(Projectile.ai[0], 0f, 1f);
			Color crimson = Color.Lerp(new Color(164, 18, 34), new Color(246, 36, 48), lowHealth);
			Color deepRed = Color.Lerp(new Color(72, 4, 18), new Color(154, 12, 28), lowHealth);
			Vector2 forward = Projectile.velocity.SafeNormalize(Vector2.UnitX);
			float heading = forward.ToRotation();
			const float radius = 104f;
			Span<float> arc = stackalloc float[OdachiArc.Samples];
			for (int j = 0; j < arc.Length; j++)
				arc[j] = heading + MathHelper.Lerp(-1.06f, 1.06f, j / (float)(arc.Length - 1));
			OdachiArc.Draw(Projectile.Center - forward * (radius - FrontReach), arc, radius,
				deepRed, crimson, GetFade(), 1);
			return false;
		}

		private float GetFade() {
			float age = Life - Projectile.timeLeft;
			float fadeIn = MathHelper.Clamp(age / 3f, 0f, 1f);
			float fadeOut = MathHelper.Clamp(Projectile.timeLeft / 7f, 0f, 1f);
			return Math.Min(fadeIn, fadeOut);
		}
	}
}
