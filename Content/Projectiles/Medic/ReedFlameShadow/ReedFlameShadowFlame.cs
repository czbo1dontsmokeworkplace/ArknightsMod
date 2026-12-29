using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;
using ArknightsMod.Content.Buffs.Medic.ReedFlameShadow;
using ArknightsMod.Content.Items.Weapons.Medic.ReedFlameShadow;

namespace ArknightsMod.Content.Projectiles.Medic.ReedFlameShadow
{
	public class ReedFlameShadowFlame : ModProjectile
	{
		private bool releaseShown;

		public override string Texture => ReedFlameVisuals.Folder + "hit_head";

		public override void SetDefaults() {
			Projectile.width = 16;
			Projectile.height = 16;
			Projectile.aiStyle = -1;
			Projectile.friendly = true;
			Projectile.hostile = false;
			Projectile.DamageType = DamageClass.Magic;
			Projectile.penetrate = 3;
			Projectile.timeLeft = 240;
			Projectile.tileCollide = true;
			Projectile.ignoreWater = true;
			Projectile.usesLocalNPCImmunity = true;
			Projectile.localNPCHitCooldown = 12;
			Projectile.light = 0.7f;
		}

		public override void AI() {
			Projectile.rotation = Projectile.velocity.ToRotation();
			// Deployed shots are repositioned at the rig socket after OnSpawn.
			if (!releaseShown) {
				releaseShown = true;
				ReedFlameFlash.Emit(Projectile, Projectile.Center, release: true);
			}

			if (Projectile.velocity.Length() < 15f)
				Projectile.velocity *= 1.012f;
			Projectile.velocity.Y += 0.035f;

			SpawnEmbers();
			Lighting.AddLight(Projectile.Center, 1.0f, 0.62f, 0.18f);
		}

		private void SpawnEmbers() {
			if (Main.dedServ)
				return;

			if (Main.rand.NextBool(2)) {
				Dust d = Dust.NewDustDirect(
					Projectile.position, Projectile.width, Projectile.height,
					DustID.GoldFlame, 0f, 0f, 100,
					default, Main.rand.NextFloat(0.8f, 1.4f));
				d.noGravity = true;
				d.velocity = -Projectile.velocity * Main.rand.NextFloat(0.02f, 0.08f)
					+ Main.rand.NextVector2Circular(1.0f, 1.0f);
				d.fadeIn = 0.8f;
			}

			if (Main.rand.NextBool(6)) {
				Dust e = Dust.NewDustDirect(
					Projectile.position, Projectile.width, Projectile.height,
					DustID.Torch, 0f, 0f, 160,
					default, Main.rand.NextFloat(0.6f, 1.0f));
				e.noGravity = true;
				e.velocity = -Projectile.velocity * 0.06f + Main.rand.NextVector2Circular(0.7f, 0.7f);
			}
		}

		// 三技能的灼痕必须在"伤害结算之前"挂上，所以放在这里而不是 OnHitNPC：
		// 被同一击直接打死的敌人，OnKill（引爆点）在 OnHitNPC 之前就已经走完了——
		// 挂在 OnHitNPC 里的话，击杀这一下既挂不上灼痕、也不会引爆，整套机制等于失效。
		public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers) {
			if (Projectile.ai[0] != ReedFlameShadowStaff.Skill3ShotFlag)
				return;

			// 弹幕可能比技能活得久（timeLeft = 240），在技能结束后才飞到目标。
			// 那时不能再挂灼痕：否则会留下一个"技能已经没了"的灼痕标记，
			// 该敌人之后死亡还会凭空引爆（实测日志里已出现过 ticks=7 的迟到命中）。
			Player owner = Main.player[Projectile.owner];
			if (owner == null || !owner.active || !owner.GetModPlayer<ReedFlameShadowStaffPlayer>().S3IsActive())
				return;

			// 命中必定施加灼痕（已有灼痕则接管，不叠加成第二份）；
			// 持续帧数与攻击力由发射时写进 ai[1] / ai[2]，各端算出来一致。
			ReedFlameShadowScarGlobalNPC.ApplyFromSkill3(
				owner, target, (int)Projectile.ai[1], (int)Projectile.ai[2]);
		}

		public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone) {
			// 这里刻意不再施加原版灼烧（OnFire）：它与本模组的灼痕（BurnedScar）在敌人身上
			// 表现相似、极易混淆，数值又很小；火焰观感交给弹幕本身与灼痕自带的火星。
			// 普攻的常规规则：只在首次施加时判定；再次命中不会刷新已有灼痕的剩余时间。
			// 三技能那一路的灼痕在 ModifyHitNPC 里已经挂好了，这里不重复处理。
			if (Projectile.ai[0] != ReedFlameShadowStaff.Skill3ShotFlag
				&& !target.friendly
				&& !target.HasBuff(ModContent.BuffType<BurnedScar>())
				&& Main.rand.NextFloat() < 0.30f) {
				target.AddBuff(ModContent.BuffType<BurnedScar>(), 8 * 60);
			}

			ReedFlameFlash.Emit(Projectile, target.Center);
			FlameBurst(14);
		}

		public override void OnKill(int timeLeft) {
			FlameBurst(20);
			SoundEngine.PlaySound(SoundID.Item14 with { Volume = 0.35f, Pitch = 0.45f }, Projectile.Center);
		}

		private void FlameBurst(int count) {
			if (Main.dedServ)
				return;

			for (int i = 0; i < count; i++) {
				Dust d = Dust.NewDustDirect(
					Projectile.position, Projectile.width, Projectile.height,
					Main.rand.NextBool(3) ? DustID.Torch : DustID.GoldFlame,
					0f, 0f, 100, default, Main.rand.NextFloat(1.0f, 1.7f));
				d.noGravity = true;
				d.velocity = Main.rand.NextVector2Circular(4.5f, 4.5f);
			}
		}

		// MedicCombatIdentity.PreDraw renders the original reed2 textures using its own path cache.
		public override bool PreDraw(ref Color lightColor) => false;
	}
}
