using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.Audio;

namespace ArknightsMod.Content.Projectiles.Specialist.Rope
{
	// 暗索的勾爪：抓钩弹幕。
	// 右键技能发射 → 飞出命中第一个敌人造成伤害 → 把敌人拖拽到玩家面前 → 收回自毁。
	// 双钩的 ai[2] 各自锁定一个目标，出手时 ai[1] 为前手 -1 或后手 -2。
	public class RopeHookProjectile : ModProjectile
	{
		// 复用钩链爪尖贴图作为钩头，外观与鞭子统一
		public override string Texture => "ArknightsMod/Content/Items/Weapons/Specialist/Rope/RopeClaw_Tip";

		// 状态机：0 伸出 / 1 拖拽 / 2 收回
		private ref float State => ref Projectile.ai[0];
		// 被勾住的 NPC（存 whoAmI+1，0 表示无）
		private ref float Hooked => ref Projectile.ai[1];

		private const float MaxReach = 820f;   // 最大伸出距离
		private const int MaxReelTime = 45;    // 拖拽最长帧数（兜底）
		private const float RetractSpeed = 26f; // 收回速度

		private int reelTimer;

		private Player Owner => Main.player[Projectile.owner];

		public override void SetDefaults() {
			Projectile.width = 28;
			Projectile.height = 28;
			Projectile.friendly = true;            // 仅伸出阶段造成接触伤害
			Projectile.hostile = false;
			Projectile.DamageType = DamageClass.Melee;
			Projectile.penetrate = -1;             // 命中后不消失，改为拖拽
			Projectile.usesLocalNPCImmunity = true;
			Projectile.localNPCHitCooldown = -1;   // 每个敌人最多被同一钩命中一次
			Projectile.tileCollide = false;        // 穿过地形，确保能勾到敌人
			Projectile.ignoreWater = true;
			Projectile.timeLeft = 600;
			Projectile.aiStyle = -1;
		}

		public override void AI() {
			Player owner = Owner;
			if (!owner.active || owner.dead) { Projectile.Kill(); return; }

			switch ((int)State) {
				case 0: ExtendPhase(owner); break;
				case 1: ReelPhase(owner); break;
				default: RetractPhase(owner); break;
			}

			// 钩头朝向：伸出/收回时朝速度方向，拖拽时朝玩家
			if (State == 1)
				Projectile.rotation = (owner.Center - Projectile.Center).ToRotation() + MathHelper.PiOver2;
			else
				Projectile.rotation = Projectile.velocity.ToRotation() + MathHelper.PiOver2;

			Lighting.AddLight(Projectile.Center, 0.35f, 0.12f, 0.12f);

			// 在飞出/收回的攻击路径上留下紫色发光粒子，每帧一颗
			if (State != 1) {
				Dust d = Dust.NewDustPerfect(Projectile.Center, DustID.PurpleTorch, Vector2.Zero, 0, default, 1.4f);
				d.noGravity = true;
				d.fadeIn = 0.7f;
			}
		}

		// 伸出：直线飞行，超出射程则收回（命中交给 OnHitNPC 处理）
		private void ExtendPhase(Player owner) {
			if (Projectile.ai[2] > 0) {
				int id = (int)Projectile.ai[2] - 1;
				if (Main.npc.IndexInRange(id) && Main.npc[id].CanBeChasedBy()) {
					Vector2 delta = Main.npc[id].Center - Projectile.Center;
					Projectile.velocity = delta.SafeNormalize(Vector2.UnitX) * System.Math.Min(32f, delta.Length());
				}
				else if (Hooked < 0) {
                    // A lost lock must not let the two hooks hit the same enemy.
                    BeginRetract();
                    return;
                }
                else Projectile.ai[2] = -1;
			}
			if (Hooked < 0 && owner.itemAnimation <= 0 && owner.HeldItem.ModItem is global::ArknightsMod.Content.Items.Weapons.Specialist.Rope.RopeClaw) {
                float angle = Projectile.velocity.ToRotation() * owner.gravDir - MathHelper.PiOver2;
                if (Hooked == -1) owner.SetCompositeArmFront(true, Player.CompositeArmStretchAmount.Full, angle);
                else owner.SetCompositeArmBack(true, Player.CompositeArmStretchAmount.Full, angle);
            }
            if (Vector2.Distance(Projectile.Center, owner.Center) >= (Projectile.ai[2] == 0 ? MaxReach : 1000f)) {
				BeginRetract();
			}
		}

		// 拖拽：钩头贴住敌人，把敌人拽向玩家面前
		private void ReelPhase(Player owner) {
			int idx = (int)Hooked - 1;
			if (idx < 0 || idx >= Main.maxNPCs || !Main.npc[idx].active) {
				BeginRetract();
				return;
			}

			NPC npc = Main.npc[idx];
			Projectile.Center = npc.Center;
			Projectile.velocity = Vector2.Zero;

			Vector2 frontPos = owner.Center + new Vector2(owner.direction * 44f, -10f);

			// Boss 与不可击退单位不被强拽，仅保留伤害
			if (!npc.boss && npc.knockBackResist > 0f) {
				Vector2 step = (frontPos - npc.Center) * .22f;
				if (Projectile.ai[2] != 0)
					step = Collision.TileCollision(npc.position, step, npc.width, npc.height);
				npc.position += step;
				npc.velocity *= 0.6f;
				npc.netUpdate = true;

				// 拖拽尘埃
				if (Main.rand.NextBool(2))
					Dust.NewDustPerfect(npc.Center, DustID.GemRuby, (owner.Center - npc.Center) * 0.05f, 0, default, 1.1f).noGravity = true;
			}

			reelTimer++;
			if (reelTimer >= MaxReelTime || Vector2.Distance(npc.Center, owner.Center) < 64f)
				BeginRetract();
		}

		// 收回：飞回玩家，到达后自毁
		private void RetractPhase(Player owner) {
			Vector2 toOwner = owner.Center - Projectile.Center;
			if (toOwner.Length() < 32f) { Projectile.Kill(); return; }
			Projectile.velocity = toOwner.SafeNormalize(Vector2.Zero) * RetractSpeed;
		}

		private void BeginRetract() {
			State = 2;
			Projectile.netUpdate = true;
			Projectile.friendly = false; // 收回不再误伤其他敌人
		}

		public override bool? CanHitNPC(NPC target) =>
			State != 0 || (Projectile.ai[2] > 0 && target.whoAmI != (int)Projectile.ai[2] - 1) ? false : null;
		public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone) {
			if (State != 0) return;       // 仅伸出阶段抓取
			Projectile.netUpdate = true;
			Hooked = target.whoAmI + 1;
			State = 1;
			reelTimer = 0;
			Projectile.friendly = false;  // 抓住后不再对其他敌人造成接触伤害
			SoundEngine.PlaySound(SoundID.Item7, Projectile.Center);
		}

		public override bool PreDraw(ref Color lightColor) {
			DrawChain();
            Vector2 axis=(Projectile.Center-Owner.MountedCenter).SafeNormalize(Vector2.UnitX*Owner.direction);
            float angle=axis.ToRotation();
            Color edge=new Color(218,145,244);
            CombatLight.Beam(Projectile.Center-axis*19,Projectile.Center,6,edge,.53f);
            if(State==1)
            {
                float t=System.Math.Clamp(reelTimer/15f,0,1);
                CombatLight.Glint(Projectile.Center,angle+.55f,38-19*t,edge,1-t*.6f);
                CombatLight.Arc(Projectile.Center,angle,12+14*t,12,3*t,4.8f,3,edge,.85f*(1-t));
            }
			return true; // 继续绘制默认钩头贴图
		}

		// 绘制玩家到钩头之间的链条
		private void DrawChain()
		{
			Vector2 start = Owner.MountedCenter;
			Vector2 end = Projectile.Center;
			Vector2 axis = (end - start).SafeNormalize(Vector2.UnitX * Owner.direction);
			RopeLinkVisual.DrawSpan(start + axis * 12f, end - axis * 4f, 88);
		}
	}
}
