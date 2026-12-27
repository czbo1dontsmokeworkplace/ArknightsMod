using ArknightsMod.Common.Particle.T;
using System;
using ArknightsMod.Content.Buffs;
using ArknightsMod.Common.Particle;
using ArknightsMod.Content.Projectiles.BasePROJ;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.Guard.Blaze
{
	/// <summary>
	/// 链锯离心甩出的炽血锯屑。弹幕本体由独立的液滴轮廓、流体拖尾和热芯绘制塑形，
	/// 周围再叠现有发光粒子及血/火 Dust；两套表现互不替代。
	/// </summary>
	public sealed class BlazeScarletEjecta : ModProjectile
	{
		private const int ArmTicks = 10;
		private const int TileGraceTicks = 12;
		private const int Life = 150;
		// 普通、延长及大招终爆的血液喷射夹角统一扩大 30%，不改变数量或伤害。
		private const float SpraySpreadMultiplier = 1.3f;
		private bool impactPlayed;

		private int Age => (int)Projectile.localAI[0];
		private float Power => MathHelper.Clamp(Projectile.ai[0], 0.5f, 1.5f);

		public override string Texture => "Terraria/Images/Extra_98";

		public override void SetStaticDefaults() {
			ProjectileID.Sets.TrailCacheLength[Type] = 14;
			ProjectileID.Sets.TrailingMode[Type] = 0;
		}

		public override void SetDefaults() {
			Projectile.width = 16;
			Projectile.height = 16;
			Projectile.friendly = true;
			Projectile.hostile = false;
			Projectile.DamageType = DamageClass.Melee;
			Projectile.penetrate = 1;
			Projectile.timeLeft = Life;
			Projectile.tileCollide = false;
			Projectile.ignoreWater = true;
			Projectile.usesIDStaticNPCImmunity = true;
			Projectile.idStaticNPCHitCooldown = 10;
		}

		public override bool? CanDamage() => Age >= ArmTicks ? null : false;

		public override void AI() { Projectile.localAI[0]++; Projectile.tileCollide = Age >= TileGraceTicks; Projectile.rotation = Projectile.velocity.ToRotation();
if (Age >= 7) Projectile.velocity.Y = Math.Min(Projectile.velocity.Y + .18f, 16f);
Projectile.velocity.X *= .996f;
if (!Main.dedServ && Age > 2 && Main.rand.NextBool(3)) global::ArknightsMod.Content.Projectiles.ClassicWeaponVisuals.DustAt(Projectile.Center, Color.Orange, 1); }

		public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone) {
			if (damageDone > 0)
				target.AddBuff(ModContent.BuffType<WeaponBleedingDebuff>(), 180);
			SpawnImpact(Projectile.velocity.SafeNormalize(Vector2.UnitY));
		}

		public override bool OnTileCollide(Vector2 oldVelocity) {
			SpawnImpact(oldVelocity.SafeNormalize(Vector2.UnitY));
			return true;
		}

		public override void OnKill(int timeLeft) {
			if (!impactPlayed)
				SpawnImpact(Projectile.velocity.SafeNormalize(Vector2.UnitY));
		}

		private void SpawnImpact(Vector2 incoming) { if (impactPlayed) return; impactPlayed = true; if (Main.dedServ) return;
global::ArknightsMod.Content.Projectiles.ClassicWeaponVisuals.DustAt(Projectile.Center, Color.Orange, 5); SoundEngine.PlaySound(SoundID.NPCHit18 with { Volume = .24f, Pitch = .24f, MaxInstances = 8 }, Projectile.Center); }

		public override bool PreDraw(ref Color lightColor) { global::ArknightsMod.Content.Projectiles.ClassicWeaponVisuals.Sprite(Projectile.Center, 14 * Power, Projectile.rotation, Terraria.ID.ProjectileID.Bullet, Color.Orange); return false; }

		internal static void SpawnCone(IEntitySource source, Vector2 position, Vector2 direction, int count,
			float spread, float minSpeed, float maxSpeed, int damage, float knockback, int owner, float power = 1f) {
			if (owner != Main.myPlayer)
				return;

			direction = direction.SafeNormalize(Vector2.UnitX);
			for (int i = 0; i < count; i++) {
				Vector2 velocity = direction.RotatedByRandom(spread * SpraySpreadMultiplier)
					* Main.rand.NextFloat(minSpeed, maxSpeed);
				velocity.Y -= Main.rand.NextFloat(0.35f, 1.5f);
				Spawn(source, position + Main.rand.NextVector2Circular(4f, 4f), velocity,
					damage, knockback, owner, power);
			}
		}

		/// <summary>在给定总夹角内均匀铺开弹幕；用于需要清楚读出方向的终爆扇面。</summary>
		internal static void SpawnFan(IEntitySource source, Vector2 position, Vector2 direction, int count,
			float totalSpread, float minSpeed, float maxSpeed, int damage, float knockback,
			int owner, float power = 1f) {
			if (owner != Main.myPlayer || count <= 0)
				return;

			direction = direction.SafeNormalize(Vector2.UnitX);
			float start = -totalSpread * SpraySpreadMultiplier * 0.5f;
			for (int i = 0; i < count; i++) {
				float factor = count == 1 ? 0.5f : i / (float)(count - 1);
				float angle = MathHelper.Lerp(start, -start, factor);
				// 只给极小扰动，保持整束仍能明确读成扇面，而不是退化成随机喷泉。
				angle += Main.rand.NextFloat(-0.012f, 0.012f);
				Vector2 velocity = direction.RotatedBy(angle) * Main.rand.NextFloat(minSpeed, maxSpeed);
				Spawn(source, position + Main.rand.NextVector2Circular(3f, 3f), velocity,
					damage, knockback, owner, power);
			}
		}

		internal static void SpawnRadial(IEntitySource source, Vector2 position, int count,
			float minSpeed, float maxSpeed, int damage, float knockback, int owner, float power = 1f) {
			if (owner != Main.myPlayer)
				return;

			float offset = Main.rand.NextFloat(MathHelper.TwoPi);
			for (int i = 0; i < count; i++) {
				float angle = offset + MathHelper.TwoPi * i / count + Main.rand.NextFloat(-0.13f, 0.13f);
				Vector2 velocity = angle.ToRotationVector2() * Main.rand.NextFloat(minSpeed, maxSpeed);
				velocity.Y -= Main.rand.NextFloat(0.5f, 2.6f);
				Spawn(source, position + Main.rand.NextVector2Circular(7f, 7f), velocity,
					damage, knockback, owner, power);
			}
		}

		private static void Spawn(IEntitySource source, Vector2 position, Vector2 velocity,
			int damage, float knockback, int owner, float power) {
			int index = Projectile.NewProjectile(source, position, velocity,
				ModContent.ProjectileType<BlazeScarletEjecta>(), Math.Max(1, damage), knockback,
				owner, MathHelper.Clamp(power, 0.5f, 1.5f));
			if (Main.projectile.IndexInRange(index)) {
				Main.projectile[index].scale = Main.rand.NextFloat(0.82f, 1.18f);
				Main.projectile[index].netUpdate = true;
			}
		}
	}
}
