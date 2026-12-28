using ArknightsMod.Common.Particle.T;
using System;
using ArknightsMod.Content.Buffs;
using System.Collections.Generic;
using ArknightsMod.Common.Particle;
using ArknightsMod.Common.VisualEffects;
using ArknightsMod.Content.Items.Weapons.Guard.Hellagur;
using ArknightsMod.Content.Projectiles.BasePROJ;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.Guard.Hellagur
{
	/// <summary>赫拉格大太刀的母刀弹幕。ai[0] 是动作，ai[1] 是 0/1/2/3 技能模式，ai[2] 锁存低血攻速。</summary>
	public class HellagurOdachiSwing : BaseSwordHP
	{
		private const int ActionSlash = 0;
		private const int ActionReverse = 1;
		private const int ActionHeavy = 2;
		public const int ActionSkill1 = 3;
		public const int ActionSkill3 = 4;

		private const int EventWindup = 1;
		private const int EventFirstSlash = 2;
		private const int EventSecondSlash = 3;
		private const int EventBloodMoon = 4;

		// 第 3 张单帧 64×64，旋转后的握点 (11,51)、刀尖 (59,3)。
		private static readonly float SpriteGripToTip = new Vector2(48f, -48f).Length();
		private static readonly WeaponSpriteProfile OdachiProfile = new(
			grip: new Vector2(11f / 64f, 51f / 64f),
			tip: new Vector2(59f / 64f, 3f / 64f),
			nativeForwardAngle: -MathHelper.PiOver4,
			combatReach: 92f,
			combatWidth: 29f,
			drawScale: 92f / SpriteGripToTip);

		private static readonly WeaponSpriteProfile FullMoonProfile = new(
			grip: new Vector2(11f / 64f, 51f / 64f),
			tip: new Vector2(59f / 64f, 3f / 64f),
			nativeForwardAngle: -MathHelper.PiOver4,
			combatReach: 124f,
			combatWidth: 35f,
			drawScale: 124f / SpriteGripToTip);

		private readonly HashSet<int> struckTargets = [];
		private const int VisualTrailTicks = 18;
		private const int TrailSamplesPerUpdate = 2;
		private const int MotionUpdatesPerTick = 3;
		private const int VisualTrailSamples = VisualTrailTicks * TrailSamplesPerUpdate * MotionUpdatesPerTick;
		private readonly float[] motionAngleTrail = new float[VisualTrailSamples];
		private readonly Vector2[] motionHandTrail = new Vector2[VisualTrailSamples];
		private int motionTrailCount;
		private float previousVisualAngle;
		private float unwrappedVisualAngle;
		private Vector2 previousVisualHand;
		private int arcSamples;
		private bool tracing;
		private float momentum;
		private bool visualAngleReady;
		private int healedThisSwing;
		private bool creditedAttackRecovery;
		public override void Unload() => OdachiArc.Unload();

		public override string Texture => HellagurOdachi.WeaponTexturePath;

		protected override WeaponSpriteProfile Profile => SkillMode == HellagurSkillBridge.Skill3
			? FullMoonProfile
			: OdachiProfile;

		protected override int BindingItemType() => ModContent.ItemType<HellagurOdachi>();

		protected override Texture2D GetWeaponTexture() =>
			Main.dedServ ? null : TextureAssets.Item[ModContent.ItemType<HellagurOdachi>()].Value;

		public override void SetDefaults() {
			base.SetDefaults();
			// 每帧进行 3 次真实姿态与碰撞更新。BaseSwordHP 用浮点时间保持总时长不变，
			// 低血量高速挥刀不再只靠绘制端插值来伪装平滑。
			Projectile.extraUpdates = MotionUpdatesPerTick - 1;
		}

		// ai[2] 在生成时锁存生命值提供的攻速，避免联机端因生命同步延迟得到不同动作长度。
		protected override float ActionSpeedScale {
			get {
				float lowHealthScale = Projectile.ai[2] > 0f ? Projectile.ai[2] : 1f;
				return lowHealthScale;
			}
		}

		protected static MeleeNode Aim(int duration, float from, float to) => new() {
			Kind = MeleeNodeKind.Aim,
			Duration = duration,
			A0 = from,
			A1 = to,
			Ease = MeleeEase.Smooth,
			LockAim = true,
			Hit = MeleeHitWindow.None
		};

		protected static MeleeNode Arc(int duration, float from, float to, MeleeHitWindow hit,
			int eventId = 0, float eventProgress = 0.5f, float reach = 0f) => new() {
			Kind = MeleeNodeKind.Arc,
			Duration = duration,
			A0 = from,
			A1 = to,
			R0 = reach,
			R1 = reach,
			Ease = MeleeEase.Heavy,
			Hit = hit,
			EventId = eventId,
			EventProgress = eventProgress
		};

		// Pause 也显式保留蓄力角，防止基类按默认 A0/A1=0 把刀瞬间弹回瞄准线。
		protected static MeleeNode Pause(int duration, float holdAngle, int eventId = 0) => new() {
			Kind = MeleeNodeKind.Pause,
			Duration = duration,
			A0 = holdAngle,
			A1 = holdAngle,
			Ease = MeleeEase.Linear,
			Hit = MeleeHitWindow.None,
			EventId = eventId,
			EventProgress = 0f
		};

		protected override MeleeAction ResolveAction(int actionId) {
			if (SkillMode == HellagurSkillBridge.Skill1)
				return ResolveSkill1();
			if (SkillMode == HellagurSkillBridge.Skill2)
				return ResolveSkill2(actionId);
			if (SkillMode == HellagurSkillBridge.Skill3)
				return ResolveSkill3();

			return actionId switch {
				ActionReverse => new MeleeAction {
					Id = ActionReverse,
					NextCombo = ActionHeavy,
					Nodes = [
						Aim(4, 0f, 2.04f),
						Arc(12, 2.04f, -2.22f, MeleeHitWindow.Window(0.1f, 0.84f, 1f, 1.08f), EventFirstSlash, 0.42f, 8f),
						Pause(4, -2.22f)
					]
				},
				ActionHeavy => new MeleeAction {
					Id = ActionHeavy,
					NextCombo = ActionSlash,
					Nodes = [
						Aim(4, 0f, -2.28f),
						Pause(2, -2.28f, EventWindup),
						Arc(14, -2.28f, 2.52f, MeleeHitWindow.Window(0.08f, 0.88f, 1.25f, 1.28f), EventFirstSlash, 0.44f, 14f),
						Pause(6, 2.52f)
					]
				},
				_ => new MeleeAction {
					Id = ActionSlash,
					NextCombo = ActionReverse,
					Nodes = [
						Aim(4, 0f, -2.04f),
						Arc(12, -2.04f, 2.22f, MeleeHitWindow.Window(0.1f, 0.84f, 1f, 1.08f), EventFirstSlash, 0.42f, 8f),
						Pause(4, 2.22f)
					]
				}
			};
		}

		private static MeleeAction ResolveSkill1() => new() {
			Id = ActionSkill1,
			NextCombo = -1,
			Nodes = [
				Aim(2, 0f, -2.08f),
				Arc(6, -2.08f, 2.18f, MeleeHitWindow.Window(0.08f, 0.86f, 1f, 1.16f), EventFirstSlash, 0.4f, 10f),
				Pause(2, 2.18f),
				Arc(6, 2.18f, -2.22f, MeleeHitWindow.Window(0.06f, 0.88f, 1f, 1.12f), EventSecondSlash, 0.38f, 8f),
				Pause(4, -2.22f)
			]
		};

		private static MeleeAction ResolveSkill2(int actionId) {
			bool reverse = (actionId & 1) != 0;
			float start = reverse ? 2.08f : -2.08f;
			float middle = reverse ? -2.16f : 2.16f;
			float finish = reverse ? 2.2f : -2.2f;
			return new MeleeAction {
				Id = actionId,
				NextCombo = reverse ? ActionSlash : ActionReverse,
				Nodes = [
					Aim(2, 0f, start),
					Arc(6, start, middle, MeleeHitWindow.Window(0.06f, 0.88f, 1f, 1.12f), EventFirstSlash, 0.38f, 8f),
					Pause(2, middle),
					Arc(6, middle, finish, MeleeHitWindow.Window(0.05f, 0.9f, 1f, 1.1f), EventSecondSlash, 0.36f, 8f),
					Pause(4, finish)
				]
			};
		}

		private static MeleeAction ResolveSkill3() => new() {
			Id = ActionSkill3,
			NextCombo = -1,
			Nodes = [
				Aim(2, 0f, -2.42f),
				Pause(2, -2.42f, EventWindup),
				Arc(12, -2.42f, 2.68f, MeleeHitWindow.Window(0.06f, 0.92f, 1f, 1.42f), EventBloodMoon, 0.44f, 18f),
				Pause(4, 2.68f)
			]
		};

		public override void AI() {
			base.AI();
			if (!Projectile.active)
				return;

			if (!visualAngleReady) {
				previousVisualAngle = CurrentAngle;
				unwrappedVisualAngle = CurrentAngle;
				previousVisualHand = HandWorld;
				visualAngleReady = true;
			}

			float angleDelta = MathHelper.WrapAngle(CurrentAngle - previousVisualAngle);
			// extraUpdates 将单次角度变化拆小；动量计算换回每游戏帧等效速度，
			// 避免提高采样密度反而把刀光压暗。
			float updateScale = Projectile.extraUpdates + 1f;
			float angularSpeed = MathF.Abs(angleDelta) * updateScale;
			float targetMomentum = MathHelper.Clamp((angularSpeed - 0.025f) / 0.32f, 0f, 1f);
			float riseResponse = 1f - MathF.Pow(1f - 0.72f, 1f / updateScale);
			float fallResponse = 1f - MathF.Pow(1f - 0.2f, 1f / updateScale);
			momentum = targetMomentum > momentum
				? MathHelper.Lerp(momentum, targetMomentum, riseResponse)
				: MathHelper.Lerp(momentum, 0f, fallResponse);
			// Keep a separate visual length. Do not truncate the collision history on a reversal.
			if (Damaging) {
				if (!tracing || arcSamples > 1 && angleDelta * (motionAngleTrail[0] - motionAngleTrail[1]) < 0)
					arcSamples = 0;
				arcSamples = Math.Min(arcSamples + TrailSamplesPerUpdate, 32);
			}
			else arcSamples = Math.Max(0, arcSamples - TrailSamplesPerUpdate * 2);
			tracing = Damaging;
			unwrappedVisualAngle += angleDelta;

			if (Damaging) {
				// 每个真实运动子步再补写两个中间姿态：一个游戏帧共 3 次运动更新、6 个绘制样本。
				// 这同时加密了实际碰撞和可视轨迹，低血提速时也不会出现大块折线或矩形断面。
				float startAngle = unwrappedVisualAngle - angleDelta;
				Vector2 currentHand = HandWorld;
				for (int sample = 1; sample <= TrailSamplesPerUpdate; sample++) {
					for (int i = motionAngleTrail.Length - 1; i > 0; i--) {
						motionAngleTrail[i] = motionAngleTrail[i - 1];
						motionHandTrail[i] = motionHandTrail[i - 1];
					}

					float completion = sample / (float)TrailSamplesPerUpdate;
					motionAngleTrail[0] = MathHelper.Lerp(startAngle, unwrappedVisualAngle, completion);
					motionHandTrail[0] = Vector2.Lerp(previousVisualHand, currentHand, completion);
					motionTrailCount = Math.Min(motionTrailCount + 1, motionAngleTrail.Length);
				}
			}
			else if (motionTrailCount > 0) {
				motionTrailCount = Math.Max(0, motionTrailCount - TrailSamplesPerUpdate);
			}
			previousVisualAngle = CurrentAngle;
			previousVisualHand = HandWorld;
		}

		public override bool? CanHitNPC(NPC target) {
			// 武者普攻/S1/S2均为单目标；S1/S2的第二段仍可再次命中同一目标。
			// 只有「满月」把同时攻击数提升到3。
			int targetCap = SkillMode == HellagurSkillBridge.Skill3 ? 3 : 1;
			if (struckTargets.Count >= targetCap && !struckTargets.Contains(target.whoAmI)) {
				return false;
			}
			return null;
		}

		public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) {
			if (!Damaging)
				return false;

			// 保留基类当前刀身判定；低血高速挥舞时再检查本tick内四个中间姿态，
			// 防止刀从敌人一侧跨到另一侧、两帧端点都没碰到而漏判。
			if (base.Colliding(projHitbox, targetHitbox) == true)
				return true;

			float reach = SkillMode == HellagurSkillBridge.Skill3 ? 142f : 112f;
			float width = SkillMode == HellagurSkillBridge.Skill3 ? 38f : 32f;
			int poseCount = Math.Min(motionTrailCount, TrailSamplesPerUpdate + 1);
			bool hasLineOfSight = Collision.CanHit(Owner.MountedCenter, 1, 1,
				targetHitbox.TopLeft(), targetHitbox.Width, targetHitbox.Height);
			if (!hasLineOfSight)
				return false;

			for (int i = 0; i < poseCount; i++) {
				Vector2 direction = BaseHeldMeleeSupport.Dir(motionAngleTrail[i]);
				Vector2 hand = motionHandTrail[i] - direction * 6f;
				Vector2 tip = motionHandTrail[i] + direction * reach;
				if (BaseHeldMeleeSupport.CapsuleHits(hand, tip, width, targetHitbox))
					return true;
			}

			// 除了离散刀身，再把相邻姿态上四个半径位置连起来，覆盖整片扇形扫掠面。
			// 这样扩大的是刀真实经过的区域，而不是角色周围无差别的大矩形。
			if (poseCount >= 2) {
				Vector2 newestDirection = BaseHeldMeleeSupport.Dir(motionAngleTrail[0]);
				Vector2 oldestDirection = BaseHeldMeleeSupport.Dir(motionAngleTrail[poseCount - 1]);
				for (int radialStep = 1; radialStep <= 4; radialStep++) {
					float radiusFactor = radialStep / 4f;
					Vector2 newest = motionHandTrail[0] + newestDirection * reach * radiusFactor;
					Vector2 oldest = motionHandTrail[poseCount - 1] + oldestDirection * reach * radiusFactor;
					if (BaseHeldMeleeSupport.CapsuleHits(oldest, newest, width * 0.82f, targetHitbox))
						return true;
				}
			}

			return false;
		}

		protected override void OnActionEvent(int eventId, Vector2 tipWorld) {
			if (eventId == EventWindup) {
				SpawnWindupVfx(tipWorld);
				return;
			}

			if (eventId is EventFirstSlash or EventSecondSlash) {
				SpawnSlashVfx(tipWorld, eventId == EventSecondSlash);
				return;
			}

			if (eventId != EventBloodMoon)
				return;

			SpawnBloodMoonVfx();
			if (SkillMode != HellagurSkillBridge.Skill3 || Projectile.owner != Main.myPlayer)
				return;

			Vector2 direction = BaseHeldMeleeSupport.Dir(AimAngle);
			// 刀气始终从瞄准轴线上出发，不再使用弧顶 TipWorld，避免向斜上/斜下偏移。
			Vector2 origin = Owner.MountedCenter + direction * 20f;
			Projectile.NewProjectile(Projectile.GetSource_FromThis(), origin, direction * 21f,
				ModContent.ProjectileType<HellagurBloodSlash>(), Projectile.damage, Projectile.knockBack,
				Projectile.owner, LowHealthIntensity);
		}

		protected override void OnStrike(NPC target, in NPC.HitInfo hit, int damageDone) {
			if (damageDone <= 0 || target.friendly || target.lifeMax <= 5)
				return;
			target.AddBuff(ModContent.BuffType<WeaponBleedingDebuff>(), 180);

			struckTargets.Add(target.whoAmI);

			SpawnHitVfx(target, SkillMode != HellagurSkillBridge.Normal || ActionId == ActionHeavy,
				BaseHeldMeleeSupport.Dir(CurrentAngle));

			if (Projectile.owner != Main.myPlayer)
				return;

			HellagurCombatPlayer combatPlayer = Owner.GetModPlayer<HellagurCombatPlayer>();
			// 自动二连本身不回技力；完成后仍需两次新的母刀有效命中才能再次就绪。
			combatPlayer.RegisterMotherBladeHit(SkillMode != HellagurSkillBridge.Skill1 && !creditedAttackRecovery);
			creditedAttackRecovery = true;
			int healed = combatPlayer.HealFromMotherBlade(ref healedThisSwing);
			if (healed > 0)
				SpawnHealingVfx(target.Center);
		}

		private void SpawnWindupVfx(Vector2 tipWorld) {
			if (Main.dedServ)
				return;

			SoundEngine.PlaySound(SoundID.Item71 with { Volume = 0.28f, Pitch = -0.48f }, HandWorld);
			int count = SkillMode == HellagurSkillBridge.Skill3 ? 18 : 10;
			for (int i = 0; i < count; i++) {
				Vector2 position = Vector2.Lerp(HandWorld, tipWorld, Main.rand.NextFloat());
				Dust dust = Dust.NewDustPerfect(position + Main.rand.NextVector2Circular(8f, 8f),
					i % 4 == 0 ? DustID.GoldFlame : DustID.Blood,
					Main.rand.NextVector2Circular(1.2f, 1.2f), 40, new Color(246, 74, 48), Main.rand.NextFloat(0.75f, 1.2f));
				dust.noGravity = true;
			}
		}

		private void SpawnSlashVfx(Vector2 tipWorld, bool secondSlash) {
			if (Main.dedServ)
				return;

			SoundEngine.PlaySound(SoundID.Item1 with {
				Volume = secondSlash ? 0.48f : 0.38f,
				Pitch = secondSlash ? 0.08f : -0.12f
			}, tipWorld);
			int count = SkillMode == HellagurSkillBridge.Normal ? 7 : 12;
			Vector2 tangent = BaseHeldMeleeSupport.Dir(CurrentAngle + (secondSlash ? -MathHelper.PiOver2 : MathHelper.PiOver2));
			for (int i = 0; i < count; i++) {
				Dust dust = Dust.NewDustPerfect(tipWorld + Main.rand.NextVector2Circular(7f, 7f),
					i % 4 == 0 ? DustID.GoldFlame : DustID.Blood,
					tangent * Main.rand.NextFloat(1.8f, 4.8f) + Main.rand.NextVector2Circular(0.8f, 0.8f),
					35, i % 4 == 0 ? new Color(255, 184, 92) : new Color(222, 34, 58),
					Main.rand.NextFloat(0.8f, 1.3f));
				dust.noGravity = true;
			}

			// 借鉴 Briny 大刀挥过时“主体线条多、亮色点缀少、白芯最稀”的配比，
			// 但使用赫拉格自己的血月色板与本项目粒子，不引入参考武器的贴图或代码依赖。
			int streakCount = SkillMode == HellagurSkillBridge.Normal ? 6 : 9;
			for (int i = 0; i < streakCount; i++) {
				float roll = Main.rand.NextFloat();
				Color color = roll < 0.62f
					? new Color(190, 18, 43)
					: roll < 0.9f ? new Color(255, 157, 72) : new Color(255, 238, 192);
				Vector2 position = Vector2.Lerp(HandWorld, tipWorld, Main.rand.NextFloat(0.38f, 1f))
					+ Main.rand.NextVector2Circular(5f, 5f);
				var streak = new T_Streak_Particle(position,
					tangent * Main.rand.NextFloat(2.8f, 7.2f) + Main.rand.NextVector2Circular(0.45f, 0.45f),
					Main.rand.Next(13, 21), Main.rand.NextFloat(0.35f, 0.72f), color, true) {
					Deformation = new Vector2(0.3f, Main.rand.NextFloat(1.7f, 2.5f))
				};
				streak.Spawn();
			}
		}

		private void SpawnBloodMoonVfx() {
			if (Main.dedServ)
				return;

			SoundEngine.PlaySound(SoundID.Item71 with { Volume = 0.68f, Pitch = -0.42f }, Owner.Center);
			Vector2 direction = BaseHeldMeleeSupport.Dir(AimAngle);
			Vector2 center = Owner.MountedCenter + direction * 20f;
			for (int i = 0; i < 28; i++) {
				float angle = MathHelper.TwoPi * i / 28f;
				Vector2 radial = Vector2.UnitX.RotatedBy(angle);
				Dust dust = Dust.NewDustPerfect(center + radial * Main.rand.NextFloat(24f, 38f),
					i % 5 == 0 ? DustID.GoldFlame : DustID.Blood,
					radial * Main.rand.NextFloat(1.5f, 4.2f), 30,
					new Color(255, 84, 48), Main.rand.NextFloat(0.9f, 1.45f));
				dust.noGravity = true;
			}
		}

		// 红的狼群爆发复用同一批短粒子与 dust；此入口只生成视觉，不施加伤害或控制。
		internal static void SpawnHitParticles(Vector2 center, bool empowered, Vector2 slashDirection) {
			if (Main.dedServ || Main.gameMenu)
				return;

			slashDirection = slashDirection.SafeNormalize(Vector2.UnitX);
			Vector2 slashNormal = slashDirection.RotatedBy(MathHelper.PiOver2);
			int glowCount = empowered ? 14 : 9;
			for (int i = 0; i < glowCount; i++) {
				Color color = i % 4 == 0 ? new Color(255, 205, 96) : new Color(232, 42, 45);
				Vector2 burstVelocity = slashNormal * Main.rand.NextFloat(-6.5f, 6.5f)
					+ slashDirection * Main.rand.NextFloat(1.2f, empowered ? 5.5f : 4.2f);
				var glow = new T_Streak_Particle(center + Main.rand.NextVector2Circular(10f, 10f),
					burstVelocity, empowered ? 28 : 25, Main.rand.NextFloat(0.58f, 1.08f), color, true) {
					Deformation = new Vector2(0.46f, empowered ? 2.05f : 1.82f)
				};
				glow.Spawn();
			}
			for (int i = 0; i < (empowered ? 17 : 11); i++) {
				Dust dust = Dust.NewDustPerfect(center, i % 5 == 0 ? DustID.GoldFlame : DustID.Blood,
					slashNormal * Main.rand.NextFloat(-5.8f, 5.8f)
						+ slashDirection * Main.rand.NextFloat(0.8f, empowered ? 5.2f : 4.1f),
					20, new Color(246, 72, 45), Main.rand.NextFloat(0.98f, 1.58f));
				dust.noGravity = true;
			}

		}

		private static void SpawnHitVfx(NPC target, bool empowered, Vector2 slashDirection) {
			if (Main.dedServ)
				return;

			slashDirection = slashDirection.SafeNormalize(Vector2.UnitX);
            // The contact renderer supplies the gold impact here. Other users of
            // SpawnHitParticles retain their original crimson sparks.

			SoundEngine.PlaySound(SoundID.NPCHit1 with {
				Volume = empowered ? 0.34f : 0.25f,
				Pitch = empowered ? -0.2f : -0.06f,
				MaxInstances = 5
			}, target.Center);
			if (Main.LocalPlayer.active
				&& Vector2.DistanceSquared(Main.LocalPlayer.Center, target.Center) < 900f * 900f) {
				Main.LocalPlayer.GetModPlayer<MushaHitShakePlayer>().Play(slashDirection, empowered);
			}
		}

		private void SpawnHealingVfx(Vector2 hitPosition) {
			if (Main.dedServ)
				return;

			Vector2 towardOwner = (Owner.Center - hitPosition).SafeNormalize(Vector2.UnitY);
			for (int i = 0; i < 6; i++) {
				Dust dust = Dust.NewDustPerfect(hitPosition + Main.rand.NextVector2Circular(8f, 8f),
					i % 3 == 0 ? DustID.GoldFlame : DustID.LifeDrain,
					towardOwner.RotatedByRandom(0.35f) * Main.rand.NextFloat(2.2f, 4.5f),
					45, new Color(255, 184, 100), Main.rand.NextFloat(0.8f, 1.2f));
				dust.noGravity = true;
			}
		}

		protected virtual Color ArcShadow => new Color(103, 47, 12);
		protected virtual Color ArcTint => Color.Lerp(new Color(255, 191, 38), new Color(255, 220, 60), LowHealthIntensity);

		protected override void DrawWeaponVfxBehind(Color lightColor) {
			int count = Math.Min(arcSamples, motionTrailCount);
			if (Main.dedServ || count < 2 || momentum < .025f) return;
			// Resample the actual unwrapped motion, newest first. The tail catches
			// up during recovery, and a returning cut starts a fresh surface.
			Span<float> angles = stackalloc float[OdachiArc.Samples];
			float span = Math.Abs(motionAngleTrail[0] - motionAngleTrail[count - 1]);
			if (span < .025f) return;
			for (int j = 0; j < angles.Length; j++) {
				float u = j * (count - 1f) / (angles.Length - 1);
				int k = Math.Min((int)u, count - 2);
				angles[j] = MathHelper.Lerp(motionAngleTrail[k], motionAngleTrail[k + 1], u - k);
			}
			float strength = MathHelper.Clamp(momentum * 1.38f, 0, 1) * Math.Min(1f, span * 3);
			int style = ActionId is ActionHeavy or ActionSkill3 ? 2 : ActionId == ActionReverse ? 1 : 0;
			OdachiArc.Draw(HandWorld, angles, Vector2.Distance(HandWorld, TipWorld), ArcShadow, ArcTint, strength, style);
		}

		private float LowHealthIntensity {
			get {
				float storedScale = Projectile.ai[2] > 0f ? Projectile.ai[2] : 1f;
				float inferredLifeRatio = 1f - (storedScale - 1f) * 0.7f;
				return MathHelper.Clamp((0.7f - inferredLifeRatio) / 0.4f, 0f, 1f);
			}
		}

		private Player Owner => Main.player[Projectile.owner];
	}
}
