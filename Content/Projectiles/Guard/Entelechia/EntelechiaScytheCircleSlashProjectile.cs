using ArknightsMod.Content.Items.Weapons.Guard.Entelechia;
using ArknightsMod.Content.NPCs.Enemy.Chapter6.FrostNova;
using ArknightsMod.Players;
using ArknightsMod.Systems;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.Guard.Entelechia
{
	// 隐德来希·二技能「绯红壁合」：迁移自 EntelechiaScytheS2 的循环斩特效。
	// 原模组中这是武器的常驻攻击方式（持续按住左键即可循环挥砍），迁移后改为仅能在二技能
	// 「绯红壁合」激活的 12 秒窗口内按住左键挥出，技能时间到后即使仍按住左键也会自动淡出收尾。
	public class EntelechiaScytheCircleSlashProjectile : ModProjectile
	{
		private const int FadeInTime = 12;
		private const int FadeOutTime = 20;
		private const float Radius = 210f;
		private const float Width = 46f;
		private const float RenderWidthMul = 0.62f;
		private const float OuterRingRadiusOffset = 16f;
		private const float DamageBandThickness = 42f;
		private const float EllipseYScale = 0.92f;
		private const int Segments = 3;
		private const int InnerSegments = 4;
		private const int PointsPerSegment = 22;
		private const float SegmentOverlapAngle = 0.08f;
		private const float RotationSpeed = 0.072f;       // 外圈刀光旋转加快
		private const float InnerRotationSpeed = 0.050f;  // 内圈刀光旋转加快
		private const float InnerRadiusMul = 0.86f;
		private const float InnerWidthMul = 0.82f;
		private const float WarpIntensity = 0.18f;   // 旋转刀光区域扭曲增强
		private const int WarpAnnulusPoints = 96;

		private static string ShapeTexturePath => "ArknightsMod/Content/Projectiles/Guard/Entelechia/EntelechiaScytheSlash";
		private static string InnerShapeTexturePath => "ArknightsMod/Content/Projectiles/Guard/Entelechia/EntelechiaScytheSlash_Extra";
		private static SoundStyle SwingSound => new SoundStyle("ArknightsMod/Sounds/EntelechiaScytheSwing") { Volume = 0.6f, MaxInstances = 2 };

		public override string Texture => ArknightsMod.noTexture;

		private Player Owner => Main.player[Projectile.owner];

		private float RingRotation {
			get => Projectile.ai[1];
			set => Projectile.ai[1] = value;
		}

		private float FadeOutCounter {
			get => Projectile.ai[0];
			set => Projectile.ai[0] = value;
		}

		private float VisualScale {
			get => Projectile.localAI[0];
			set => Projectile.localAI[0] = value;
		}

		private float InnerRingRotation {
			get => Projectile.localAI[1];
			set => Projectile.localAI[1] = value;
		}

		private int Timer;

		/// <inheritdoc />

		public override void SetDefaults() {
			Projectile.width = 64;
			Projectile.height = 64;
			Projectile.aiStyle = -1;
			Projectile.friendly = true;
			Projectile.hostile = false;
			Projectile.tileCollide = false;
			Projectile.ignoreWater = true;
			Projectile.penetrate = -1;
			Projectile.ownerHitCheck = false;
			Projectile.usesLocalNPCImmunity = true;
			Projectile.localNPCHitCooldown = 30;   // 每 0.5 秒造成一次伤害
			Projectile.DamageType = DamageClass.Melee;
			FadeOutCounter = -1f;
			Projectile.Opacity = 0f;
			VisualScale = 0f;
			InnerRingRotation = 0f;
		}

		public override void AI() {
			Player p = Owner;
			if (!p.active || p.dead || p.HeldItem.ModItem is not EntelechiaScythe) {
				Projectile.Kill();
				return;
			}
			Projectile.timeLeft = 2;
			Attack(p);
			Timer++;
		}

		private void Attack(Player p) {
			var mp = p.GetModPlayer<WeaponPlayer>();
			if (Timer == 0 && Projectile.owner == Main.myPlayer)
				SoundEngine.PlaySound(SwingSound, Projectile.Center);
			Projectile.gfxOffY = 0f;

			// 仅在二技能「绯红壁合」激活期间，按住左键才会维持循环斩；技能时限到了则自动收尾
			bool holding = p.controlUseItem && mp.Skill == 1 && mp.SkillActive;
			bool fadingOut = FadeOutCounter >= 0f;
			if (Timer == 0 && holding) {
				Projectile.Opacity = 0f;
				VisualScale = 0f;
			}

			if (!holding) {
				if (!fadingOut)
					FadeOutCounter = 0f;
				else
					FadeOutCounter++;

				float fadeOutT = Utils.GetLerpValue(0f, FadeOutTime, FadeOutCounter, clamped: true);
				Projectile.Opacity = 1f - fadeOutT;
				if (Projectile.Opacity <= 0.001f) {
					Projectile.Kill();
					return;
				}
			}
			else {
				FadeOutCounter = -1f;
			}

			float baseAngle = (Main.MouseWorld - p.MountedCenter).ToRotation();
			int dir = (Main.MouseWorld.X >= p.MountedCenter.X) ? 1 : -1;
			Projectile.spriteDirection = dir;
			p.direction = dir;

			if (holding && Projectile.owner == Main.myPlayer && Main.netMode != NetmodeID.MultiplayerClient)
				MaintainCursorMiniSlash(p);

			RingRotation += RotationSpeed;
			InnerRingRotation += InnerRotationSpeed;
			if (!Main.dedServ && Projectile.Opacity > 0.05f) {
				float ringR = (Radius + OuterRingRadiusOffset) * VisualScale * Projectile.scale;
				TrySpawnStarFX(Projectile.Center, ringR, Projectile.Opacity);
				SpawnSoftGlowDust(Projectile.Center, ringR, Projectile.Opacity);
				SpawnRedSwirlDust(Projectile.Center, ringR, Projectile.Opacity);
			}

			float damageOuterRadius = (Radius + OuterRingRadiusOffset) * VisualScale;
			float damageHalfThickness = DamageBandThickness * 0.5f;
			float r = (damageOuterRadius + damageHalfThickness) * Projectile.scale + 1f;
			int size = Math.Max(64, (int)(r * 2f));
			Projectile.width = size;
			Projectile.height = size;
			Projectile.Center = p.MountedCenter;

			if (holding && !fadingOut) {
				float fadeIn = Utils.GetLerpValue(0f, FadeInTime, Timer, clamped: true);
				Projectile.Opacity = fadeIn;
				VisualScale = 1f - (float)Math.Pow(1f - fadeIn, 3f);
			}
			else {
				VisualScale = 1f;
			}
		}

		// 在光标处维持一个跟随旋转的小刀光，作为大圆环之外的「近身/远端」双重反馈
		private void MaintainCursorMiniSlash(Player p) {
			Vector2 pos = Main.MouseWorld;
			int type = ModContent.ProjectileType<EntelechiaScytheCursorMiniSlashProjectile>();
			int found = -1;
			float best = 999999f;
			for (int i = 0; i < Main.maxProjectiles; i++) {
				Projectile pr = Main.projectile[i];
				if (pr == null || !pr.active || pr.owner != Projectile.owner || pr.type != type)
					continue;
				float d2 = Vector2.DistanceSquared(pr.Center, pos);
				if (d2 < best) {
					best = d2;
					found = i;
				}
			}

			int dmg = (int)(Projectile.damage * 0.65f);
			float kb = Projectile.knockBack * 0.7f;
			if (found == -1) {
				Projectile.NewProjectile(Projectile.GetSource_FromThis(), pos, Vector2.Zero, type, dmg, kb, Projectile.owner);
				return;
			}

			Projectile mini = Main.projectile[found];
			mini.localAI[0] = pos.X;
			mini.localAI[2] = pos.Y;
			mini.damage = dmg;
			mini.knockBack = kb;
			mini.timeLeft = 6;
			mini.localAI[1] = 0f;
		}

		private void TrySpawnStarFX(Vector2 center, float outerRadius, float intensity) { return; }

		public override bool? CanHitNPC(NPC target) => null;

		/// <inheritdoc />

		// 红色粒子：沿旋转方向（切向）略微移动，环绕刀光区域漂移
		private void SpawnRedSwirlDust(Vector2 center, float outerRadius, float intensity) { return; }

		private static void SpawnSoftGlowDust(Vector2 center, float outerRadius, float intensity) { if (Main.GameUpdateCount % 12 == 0) global::ArknightsMod.Content.Projectiles.ClassicWeaponVisuals.DustAt(center + Main.rand.NextVector2Circular(outerRadius, outerRadius), Color.IndianRed, 1); }

		public override void ModifyDamageHitbox(ref Rectangle hitbox) {
			float damageOuterRadius = (Radius + OuterRingRadiusOffset) * VisualScale;
			float damageHalfThickness = DamageBandThickness * 0.5f;
			float r = (damageOuterRadius + damageHalfThickness) * Projectile.scale + 1f;
			Vector2 c = Projectile.Center;
			hitbox = new Rectangle((int)(c.X - r), (int)(c.Y - r), (int)(r * 2f), (int)(r * 2f));
		}

		public override bool PreDraw(ref Color lightColor) { if (Main.dedServ || Projectile.Opacity <= 0) return false; for (int i = 0; i < 4; i++) { var dir = (Projectile.rotation + i * MathHelper.PiOver2).ToRotationVector2(); global::ArknightsMod.Content.Projectiles.ClassicWeaponVisuals.Sprite(Projectile.Center + dir * (Radius + OuterRingRadiusOffset) * VisualScale * Projectile.scale, 30 * Projectile.scale, dir.ToRotation() + MathHelper.PiOver2, Terraria.ID.ProjectileID.TerraBeam, Color.White * Projectile.Opacity); } return false; }

		public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) {
			Player p = Owner;
			if (p == null || !p.active || Projectile.Opacity <= 0.05f)
				return false;

			Vector2 center = Projectile.Center;
			float outerR = (Radius + OuterRingRadiusOffset) * VisualScale * Projectile.scale;

			float closestX = MathHelper.Clamp(center.X, targetHitbox.Left, targetHitbox.Right);
			float closestY = MathHelper.Clamp(center.Y, targetHitbox.Top, targetHitbox.Bottom);
			Vector2 closest = new(closestX, closestY);
			Vector2 local = closest - center;
			local.Y /= EllipseYScale;
			return local.Length() <= outerR;
		}
	}

	/// <summary>循环斩光圈周边的星光粒子，纯视觉效果。</summary>
	public class EntelechiaScytheStarFXProjectile : ModProjectile
	{
		public override string Texture => "ArknightsMod/Content/Projectiles/Guard/Entelechia/EntelechiaScytheStarFX";

		public override void SetDefaults() {
			Projectile.width = 2;
			Projectile.height = 2;
			Projectile.friendly = false;
			Projectile.hostile = false;
			Projectile.tileCollide = false;
			Projectile.ignoreWater = true;
			Projectile.penetrate = -1;
			Projectile.timeLeft = 28;
			Projectile.alpha = 0;
		}

		public override void AI() {
			Projectile.localAI[0] += 1f;
			float age = Projectile.localAI[0];
			float life = Math.Max(1, Projectile.timeLeft + age);
			float t = age / life;
			float baseScale = Projectile.ai[0];
			float rotSpeed = Projectile.ai[1];
			Projectile.rotation += rotSpeed;

			float growT = MathHelper.Clamp(t / 0.25f, 0f, 1f);
			float shrinkT = MathHelper.Clamp((t - 0.25f) / 0.75f, 0f, 1f);
			float grow = 1f - (1f - growT) * (1f - growT);
			float shrink = 1f - shrinkT;
			Projectile.scale = baseScale * MathHelper.Lerp(0.15f, 1f, grow) * shrink;
			Projectile.Opacity = MathHelper.Clamp(shrink * 1.15f, 0f, 1f);

			float light = 0.25f * Projectile.Opacity;
			Lighting.AddLight(Projectile.Center, light, light, light);
		}

		public override bool PreDraw(ref Color lightColor) { return true; }
	}

	/// <summary>跟随光标旋转的小刀光，循环斩激活期间维持在鼠标位置，作为远端命中反馈。</summary>
	public class EntelechiaScytheCursorMiniSlashProjectile : ModProjectile
	{
		private const float MiniRadius = 88f;
		private const float MiniWidth = 18f;
		private const float MiniEllipseYScale = 0.92f;
		private const int MiniSegments = 3;
		private const int MiniPointsPerSegment = 18;
		private const float MiniSegmentOverlapAngle = 0.09f;
		private const float MiniRotationSpeed = 0.09f;

		private float Rot {
			get => Projectile.ai[0];
			set => Projectile.ai[0] = value;
		}

		public override string Texture => "ArknightsMod/Content/Projectiles/Guard/Entelechia/EntelechiaScytheSlash";

		public override void SetDefaults() {
			Projectile.width = 16;
			Projectile.height = 16;
			Projectile.friendly = true;
			Projectile.hostile = false;
			Projectile.tileCollide = false;
			Projectile.ignoreWater = true;
			Projectile.penetrate = -1;
			Projectile.timeLeft = 6;
			Projectile.DamageType = DamageClass.Melee;
			Projectile.usesLocalNPCImmunity = true;
			Projectile.localNPCHitCooldown = 10;
		}

		public override void AI() {
			Rot += MiniRotationSpeed;
			float refreshedFlag = Projectile.localAI[1];
			bool refreshedThisFrame = refreshedFlag == 0f;
			Projectile.localAI[1] = refreshedFlag + 1f;
			Projectile.Opacity = refreshedThisFrame ? 1f : MathHelper.Clamp(Projectile.timeLeft / 6f, 0f, 1f);

			Vector2 target = new(Projectile.localAI[0], Projectile.localAI[2]);
			if (refreshedThisFrame) {
				Vector2 to = target - Projectile.Center;
				float dist = to.Length();
				if (dist <= 1.25f) {
					Projectile.Center = target;
				}
				else {
					float speed = MathHelper.Clamp(dist * 0.42f, 6f, 42f);
					float maxStep = Math.Min(speed, dist);
					Projectile.Center += to * (maxStep / dist);
				}
			}
			Projectile.rotation = Rot;
			Projectile.velocity = Vector2.Zero;
			if (!Main.dedServ && Projectile.Opacity > 0.05f)
				SpawnMiniGlowDust(Projectile.Center, MiniRadius, Projectile.Opacity);

			float light = 0.12f * Projectile.Opacity;
			Lighting.AddLight(Projectile.Center, light, light, light);
		}

		private static void SpawnMiniGlowDust(Vector2 center, float outerRadius, float intensity) {
			if (Main.gamePaused || outerRadius <= 8f || !Main.rand.NextBool(8))
				return;

			int count = Main.rand.NextBool(10) ? 2 : 1;
			for (int i = 0; i < count; i++) {
				float ang = Main.rand.NextFloat(MathHelper.TwoPi);
				float r = outerRadius * (float)Math.Sqrt(Main.rand.NextFloat());
				Vector2 local = ang.ToRotationVector2() * r;
				local.Y *= MiniEllipseYScale;
				Vector2 pos = center + local;

				float wind = Main.windSpeedCurrent;
				float drift = Main.rand.NextFloat(-0.75f, 0.75f);
				float up = Main.rand.NextFloat(-2.8f, -1.0f);
				Vector2 vel = new Vector2(drift + wind * 1.6f, up);
				vel *= Main.rand.NextFloat(0.9f, 1.2f);
				int idx = Dust.NewDust(pos - new Vector2(2f, 2f), 0, 0, DustID.WhiteTorch, vel.X, vel.Y, 110, default, 1f);
				Dust d = Main.dust[idx];
				d.noGravity = true;
				d.noLight = false;
				d.scale = Main.rand.NextFloat(0.35f, 0.70f) * MathHelper.Clamp(intensity, 0.35f, 1f);
				d.fadeIn = Main.rand.NextFloat(0.8f, 1.3f);
				d.alpha = 120;
				d.color = new Color(255, 255, 255, 255);
			}
		}

		public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) {
			if (Projectile.Opacity <= 0.05f)
				return false;
			Vector2 center = Projectile.Center;
			float closestX = MathHelper.Clamp(center.X, targetHitbox.Left, targetHitbox.Right);
			float closestY = MathHelper.Clamp(center.Y, targetHitbox.Top, targetHitbox.Bottom);
			Vector2 closest = new(closestX, closestY);
			Vector2 local = closest - center;
			local.Y /= MiniEllipseYScale;
			return local.Length() <= MiniRadius;
		}

		public override bool PreDraw(ref Color lightColor) { global::ArknightsMod.Content.Projectiles.ClassicWeaponVisuals.Sprite(Projectile.Center, 40 * Projectile.scale, Projectile.rotation, Terraria.ID.ProjectileID.TerraBeam, Color.White); return false; }
	}
}
