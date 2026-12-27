using System;
using ArknightsMod.Assets.Effects;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.Guard.Entelechia
{
	// 隐德来希·普通攻击：朝光标方向甩出的月牙形「刀光」。
	// 形状、颜色渐变、边缘锯齿抖动全部由 EntelechiaBladeWave.fx 程序化计算（XNA HiDef 格式，EasyXnb 编译）。
	// C# 端负责飞行轨迹、生命周期淡入淡出、命中判定与命中粒子反馈。
	// 调用方式：SpriteBatch 绑定 Effect，以 MagicPixel（1x1 白色纹理）撑开包围盒执行绘制，
	// 纹理本身内容无关紧要，真正的形状/颜色完全由 shader 程序化计算输出。
	public class EntelechiaScytheBladeWaveProjectile : ModProjectile
	{
		private const int FadeInTicks   = 4;
		private const int FadeOutTicks  = 16;   // 末端更长的淡出消失
		private const int BaseLifeTicks = 100;  // 基础存活（配合初速决定飞行距离）

		// ai[1] = 寿命/距离倍率（0 视作 1）；ai[0] = 扁平度，垂直收缩刀光使其更“扁”（0 视作 1）
		private int LifeMax => System.Math.Max(8, (int)(BaseLifeTicks * (Projectile.ai[1] > 0f ? Projectile.ai[1] : 1f)));
		private float Flatten => Projectile.ai[0] > 0f ? Projectile.ai[0] : 1f;

		// 必须是正方形，shader 中的环形 SDF 才能保持圆形（非正方形 UV 会变椭圆）
		// 包围盒需给发光和拖尾在 UV [-1,1] 边界内完全淡出留够空间
		// 整体放大：刀光在屏幕上更大，命中范围（Colliding）同步按此尺寸计算
		private static readonly Vector2 DrawSize = new(280f, 280f);

		// 命中判定用：月牙外半径、张开角度，与近身核心半径
		private const float HitOuterFrac = 0.82f; // 略大于 shader outerR，覆盖发光边缘
		private const float HitArcAngle  = 1.49f; // = PI - arcOpen(1.65)，月牙单侧张开角
		private const float HitNearFrac  = 0.45f; // 近身核心：此半径内不受弧段角度限制，直接命中（避免近距离打空）

		public override string Texture => ArknightsMod.noTexture;

		public override void Load() { return; }

		public override void Unload() { return; }

		public override void SetDefaults() {
			Projectile.width  = 84;
			Projectile.height = 56;
			Projectile.friendly          = true;
			Projectile.hostile           = false;
			Projectile.tileCollide       = false;  // 穿过方块
			Projectile.ignoreWater       = true;
			Projectile.penetrate         = -1;     // 无限穿透：穿过任何目标，命中后继续飞行
			Projectile.DamageType        = DamageClass.Melee;
			Projectile.timeLeft          = BaseLifeTicks; // OnSpawn 内按 lifeMul 覆盖
			Projectile.usesLocalNPCImmunity = true;
			Projectile.localNPCHitCooldown  = 12;
			Projectile.extraUpdates      = 1;
		}

		// 命中判定与刀光视觉一致：以月牙环形弧段（旋转后的扇环）作为伤害范围，
		// 而非默认的矩形包围盒。穿过任何目标和方块、命中后不消失。
		public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) {
			float half  = DrawSize.X * 0.5f * Projectile.scale;
			float outer = half * HitOuterFrac;
			float near  = half * HitNearFrac;

			Vector2 c = Projectile.Center;
			// 目标矩形上距离刀光中心最近的点
			Vector2 closest = new(
				MathHelper.Clamp(c.X, targetHitbox.Left, targetHitbox.Right),
				MathHelper.Clamp(c.Y, targetHitbox.Top, targetHitbox.Bottom));

			float d = Vector2.Distance(c, closest);
			if (d > outer)
				return false;

			// 近身核心：不留中空死区，近距离目标直接命中
			if (d <= near)
				return true;

			// 其余范围需落在月牙张开的弧段内（相对飞行方向 ±HitArcAngle）
			float ang = MathHelper.WrapAngle((closest - c).ToRotation() - Projectile.rotation);
			if (System.Math.Abs(ang) > HitArcAngle)
				return false;

			return true;
		}

		public override void OnSpawn(Terraria.DataStructures.IEntitySource source) {
			// 按 lifeMul（ai[1]）确定实际存活 → 决定飞行距离
			Projectile.timeLeft = LifeMax;

			// S3 刀光（ai[2]==2）：单次伤害判定 —— 命中冷却拉长到超过存活，每个目标只命中一次
			if (Projectile.ai[2] == 2f)
				Projectile.localNPCHitCooldown = 100000;

			// 发射瞬间：红色粒子爆发 + 一颗较大的白色十字星点缀
			for (int i = 0; i < 10; i++) {
				Dust d = Dust.NewDustPerfect(Projectile.Center + Main.rand.NextVector2Circular(14f, 14f),
					DustID.RedTorch, Main.rand.NextVector2Circular(3f, 3f) - Projectile.velocity * 0.05f,
					0, default, Main.rand.NextFloat(1.0f, 1.6f));
				d.noGravity = true;
			}
			if (Projectile.owner == Main.myPlayer) {
				Projectile.NewProjectile(Projectile.GetSource_FromAI(), Projectile.Center, Vector2.Zero,
					ModContent.ProjectileType<EntelechiaCrossStar>(), 0, 0, Projectile.owner, 1.3f);
			}
		}

		public override void AI() { if (Projectile.localAI[0] <= 0f) Projectile.localAI[0] = Projectile.velocity.Length();
float initSpeed = Projectile.localAI[0];
if (initSpeed > .01f) { float lifeT = 1f - Projectile.timeLeft / (float)LifeMax; float mul = MathHelper.Clamp((float)Math.Pow(1f - lifeT, .7), .06f, 1f); Projectile.velocity = Projectile.velocity.SafeNormalize(Vector2.UnitX) * (initSpeed * mul); }
Projectile.rotation = Projectile.velocity.ToRotation();
if (!Main.dedServ && Projectile.numUpdates == 0 && Main.rand.NextBool(3)) global::ArknightsMod.Content.Projectiles.ClassicWeaponVisuals.DustAt(Projectile.Center, Color.IndianRed, 1); }

		public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone) { global::ArknightsMod.Content.Projectiles.ClassicWeaponVisuals.DustAt(target.Center, Color.IndianRed, 5); if (Projectile.ai[2] == 1f) target.SimpleStrikeNPC(damageDone, hit.HitDirection, false, 0f, Projectile.DamageType); }

		public override bool PreDraw(ref Color lightColor) { global::ArknightsMod.Content.Projectiles.ClassicWeaponVisuals.Sprite(Projectile.Center, 90 * Projectile.scale, Projectile.rotation, Terraria.ID.ProjectileID.TerraBeam, Color.White); return false; }
	}
}
