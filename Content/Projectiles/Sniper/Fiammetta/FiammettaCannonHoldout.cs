using ArknightsMod.Common.Particle.T;
using System;
using ArknightsMod.Common.Particle;
using ArknightsMod.Content.Items.Weapons.Sniper.Fiammetta;
using ArknightsMod.Content.Projectiles.Sniper.Artillery;
using ArknightsMod.Players;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.Sniper.Fiammetta
{
	/// <summary>
	/// 手炮举枪、后坐和开火动作。S1/S3 把炮口抬向天空；S2 按原作改为正面直射。
	/// 物品只负责输入，真正的炮弹必须从这个炮口位置生成，避免玩家手上不动、炮弹凭空出现。
	/// </summary>
	public sealed class FiammettaCannonHoldout : ModProjectile
	{
		// 54 / 1.2 = 45，必须早于下一次 50 帧炮击结束，否则 S3 会隔次漏发。
		private const int OneShotLifetime = 45;
		private const int FireInterval = FiammettaHandCannon.AttackIntervalTicks;
		private const int RecoilLifetime = 18;
		private static readonly FirearmMount Mount = new(16, 19, 72, 10);
		private const int RaiseTicks = 12;
		private bool fired;

		private Player Owner => Main.player[Projectile.owner];
		private Vector2 Target => new(Projectile.ai[0], Projectile.ai[1]);
		private int Mode => Math.Clamp((int)Projectile.ai[2], 0, 3);
		private int CycleAge => (int)Projectile.localAI[0];
		private int RecoilAge => (int)Projectile.localAI[1];
		private bool IsContinuousFire => Mode is 0 or 1;

		public override string Texture =>
			"ArknightsMod/Content/Items/Weapons/Sniper/Fiammetta/FiammettaHandCannon";

		public override void SetDefaults()
		{
			Projectile.width = 54;
			Projectile.height = 28;
			Projectile.friendly = false;
			Projectile.hostile = false;
			Projectile.tileCollide = false;
			Projectile.ignoreWater = true;
			Projectile.penetrate = -1;
			Projectile.timeLeft = OneShotLifetime;
			Projectile.netImportant = true;
		}

		public override bool ShouldUpdatePosition() => false;
		public override bool? CanDamage() => false;

		public override void AI()
		{
			if (!Owner.active || Owner.dead || Owner.noItems || Owner.CCed || Owner.HeldItem.ModItem is not FiammettaHandCannon)
			{
				Projectile.Kill();
				return;
			}
			// 普攻和 S1 按住时保持同一把炮；S2/S3 仍然采用一次性举炮。
			if (IsContinuousFire)
			{
				// Releasing the button keeps the post-shot recovery; quick clicks cannot bypass it.
				if (!Owner.channel && fired && CycleAge >= FireInterval)
				{
					Projectile.Kill();
					return;
				}
				Projectile.timeLeft = 2;
			}

			UpdatePose(out Vector2 aimDirection, out Vector2 targetDirection);
			if (!fired ? CycleAge >= RaiseTicks : IsContinuousFire && Owner.channel && CycleAge >= FireInterval)
            {
                Fire(aimDirection, targetDirection);
                fired = true;
                Projectile.localAI[0] = 0;
                Projectile.localAI[1] = 1;
            }
			if (IsContinuousFire)
				Owner.itemTime = Owner.itemAnimation = Math.Max(2, FireInterval - CycleAge);
			Projectile.localAI[0]++;
			if (RecoilAge > 0 && RecoilAge < RecoilLifetime)
				Projectile.localAI[1]++;
		}

        // Choose a high arc for the existing gravity-integrated grenade. Use the same
        // flight time at the hand and at the muzzle so the barrel points along the launch.
        private Vector2 Lob(Vector2 from) => (Target - Owner.MountedCenter).SafeNormalize(Vector2.UnitX * Owner.direction) * ArtilleryBallistics.LaunchSpeed;

        private void UpdatePose(out Vector2 aimDirection, out Vector2 targetDirection)
		{
			UpdateLiveAimTarget();
			targetDirection = (Target - Owner.MountedCenter)
				.SafeNormalize(new Vector2(Owner.direction, 0f));
			if (Mode == 0)
                aimDirection = Lob(Owner.MountedCenter).SafeNormalize(targetDirection);
            else if (Mode == 2)
			{
				// “你须愧悔”是沿正面射出的灼痕弹，不借普通迫击炮曲线偷换动作。
				aimDirection = targetDirection;
			}
			else
			{
				// SHPC 迫击炮的举枪质感：炮口始终指向高空，鼠标只改变天空锚点的横向位置。
				aimDirection = ArtilleryBallistics.LaunchDirection(Owner, Target);
			}

            int track = Mode == 2 ? 1 : Mode == 3 ? 2 : 0;
            float frame = FiammettaMotion.Clock(track, !fired, CycleAge, CycleAge);
            Vector3 motion = FiammettaMotion.Pose(track, frame);
            if (!fired && Mode == 2)
                motion = CycleAge < 6 ? FiammettaMotion.Transition(track, 0, CycleAge / 6f)
                    : FiammettaMotion.Pose(track, 25f * (CycleAge - 6) / 6f);
            else if (!fired && Mode == 3)
                motion = CycleAge < 9 ? FiammettaMotion.Transition(track, 2, CycleAge / 9f)
                    : FiammettaMotion.Pose(track, (CycleAge - 9) / 3f);
            else if (fired && Mode == 3 && CycleAge >= 28)
                motion = FiammettaMotion.EmplacedRecovery(CycleAge);
            else if (fired && Mode == 2 && CycleAge >= 25)
                motion = FiammettaMotion.Transition(track, 1, (CycleAge - 25) / 7f);

            int facing = Target.X < Owner.Center.X ? -1 : 1;
            var basis = CastAim.From(aimDirection, facing, Owner.gravDir);
            Vector2 offset = basis.Map(new Vector2(16 + motion.X, .8f + motion.Y));
            float arm = Owner.gravDir * offset.SafeNormalize(aimDirection).ToRotation() - MathHelper.PiOver2;
            Owner.ChangeDir(facing);
            Owner.heldProj = Projectile.whoAmI;
            const Player.CompositeArmStretchAmount stretch = Player.CompositeArmStretchAmount.Full;
            Owner.SetCompositeArmFront(true, stretch, arm);
            Owner.SetCompositeArmBack(true, Player.CompositeArmStretchAmount.ThreeQuarters, arm - .31f * facing);
            Projectile.Center = Owner.GetFrontHandPosition(stretch, arm);
            // Limit the post-shot kick to the forward side without changing the launch vector.
            float tilt = fired && Mode != 2 ? Math.Max(motion.Z, -MathHelper.PiOver2 - basis.Pitch + .035f) : motion.Z;
            Projectile.velocity = basis.Axis(tilt);
            Projectile.rotation = Projectile.velocity.ToRotation();
            Projectile.spriteDirection = facing * basis.GravitySign;
        }

		private void UpdateLiveAimTarget()
		{
			// S3 必须守住开启时选定的固定落点；S2 仅在发射前锁定，普攻/S1 则全程跟随鼠标。
			if (Projectile.owner != Main.myPlayer || Mode == 3 || (Mode == 2 && fired))
				return;

			float maximumRange = Mode switch
			{
				1 => FiammettaHandCannon.ProvocateMaximumRange,
				2 => FiammettaHandCannon.PaeniteteMaximumRange,
				_ => FiammettaHandCannon.NormalMaximumRange
			};
			Vector2 target = FiammettaHandCannon.ClampTarget(Owner, Main.MouseWorld, maximumRange);
			if (Vector2.DistanceSquared(target, Target) < 1f)
				return;

			Projectile.ai[0] = target.X;
			Projectile.ai[1] = target.Y;
			if (CycleAge % 4 == 0 || !fired)
				Projectile.netUpdate = true;
		}

		private Vector2 MuzzlePosition(Vector2 direction) => Mount.Tip(Projectile.Center + Vector2.UnitY * Owner.gfxOffY, direction.ToRotation(), Projectile.spriteDirection < 0);

		private void Fire(Vector2 holdDirection, Vector2 targetDirection)
		{
			Vector2 muzzle = MuzzlePosition(holdDirection);
			if (Projectile.owner == Main.myPlayer)
			{
				int projectileType;
				int damage = Projectile.damage;
				Vector2 velocity;
				if (Mode == 0)
                {
                    projectileType = ModContent.ProjectileType<FiammettaGrenade>();
                    velocity = Lob(muzzle);
                }
                else if (Mode == 2)
				{
					projectileType = ModContent.ProjectileType<FiammettaScorchingShell>();
					damage = Math.Max(1, (int)(damage * 3.5f));
					velocity = targetDirection * 18f;
				}
				else
				{
					projectileType = ModContent.ProjectileType<FiammettaMortarShell>();
					if (Mode == 3)
						damage = Math.Max(1, (int)(damage * 1.05f));
					// Blissful Bombardier 的迫击炮离膛速度是其 24 速的 90%，即 21.6。
					velocity = holdDirection.RotatedByRandom(MathHelper.ToRadians(3f)) * ArtilleryBallistics.LaunchSpeed;
				}

				int index = Projectile.NewProjectile(Projectile.GetSource_FromThis(), muzzle, velocity,
					projectileType, damage, Projectile.knockBack, Projectile.owner,
					Mode == 0 ? .61f * Owner.gravDir : Target.X, Mode==0 ? Math.Max(8,Vector2.Distance(muzzle,Target)/ArtilleryBallistics.LaunchSpeed) : Target.Y, Mode);
				if (Main.projectile.IndexInRange(index))
					Main.projectile[index].CritChance = Projectile.CritChance;
				if (Mode is 0 or 1)
					Owner.GetModPlayer<WeaponPlayer>().OffensiveRecovery();
			}

			if (Main.dedServ) return;
			SoundEngine.PlaySound(SoundID.Item61 with
			{
				Volume = Mode == 2 ? 0.82f : 0.72f,
				Pitch = Mode == 2 ? 0.08f : -0.28f,
				PitchVariance = 0.08f,
				MaxInstances = 4
			}, muzzle);
			if (global::ArknightsMod.Content.OperatorSupport.OperatorWeaponRuntime.Performance(Projectile.owner) == null)
				SpawnMuzzleBurst(muzzle, Mode == 2 ? targetDirection : holdDirection);
		}

		private static void SpawnMuzzleBurst(Vector2 muzzle, Vector2 direction)
			=> ArtilleryMuzzleVisuals.Emit(muzzle, direction, 2);
		public override bool PreDraw(ref Color lightColor)
		{
			Texture2D texture = ModContent.Request<Texture2D>(Texture).Value;
			Vector2 drawPosition = Projectile.Center + Vector2.UnitY * Owner.gfxOffY - Main.screenPosition;
			Vector2 origin = Mount.Origin(texture, Projectile.spriteDirection < 0);
			SpriteEffects effects = Projectile.spriteDirection < 0 ? SpriteEffects.FlipVertically : SpriteEffects.None;
			float flash = RecoilAge <= 0 ? 0f : 1f - MathHelper.Clamp(RecoilAge / (float)RecoilLifetime, 0f, 1f);

			FiammettaVisuals.BeginAdditive();
			Color outline = Color.Lerp(new Color(215, 25, 16), new Color(255, 221, 124), flash);
			for (int i = 0; i < 8; i++)
			{
				Vector2 offset = (MathHelper.TwoPi * i / 8f).ToRotationVector2() * (2.2f + flash * 3.5f);
				Main.spriteBatch.Draw(texture, drawPosition + offset, null, outline * (0.34f + flash * 0.25f),
					Projectile.rotation, origin, Projectile.scale, effects, 0f);
			}

			Vector2 muzzle = Mount.Tip(drawPosition, Projectile.rotation, Projectile.spriteDirection < 0);
			Texture2D glow = TextureAssets.Extra[ExtrasID.ThePerfectGlow].Value;
			Main.spriteBatch.Draw(glow, muzzle, null, new Color(255, 78, 28) * (0.35f + flash * 0.65f),
				0f, glow.Size() * 0.5f, new Vector2(0.17f + flash * 0.25f, 0.08f + flash * 0.12f),
				SpriteEffects.None, 0f);
			FiammettaVisuals.EndAdditive();

			Main.spriteBatch.Draw(texture, drawPosition, null, Projectile.GetAlpha(lightColor),
				Projectile.rotation, origin, Projectile.scale, effects, 0f);
			return false;
		}
	}

	/// <summary>
	/// S3“你须偿还”的永久控制器：记录一次固定落点、持续显示法阵，并按节拍自动举炮发射。
	/// 再次按技能键只关闭它，不重新扣技力。
	/// </summary>
	public sealed class FiammettaReponiteController : ModProjectile
	{
		private const int BarrageInterval = FiammettaHandCannon.AttackIntervalTicks;

		private Player Owner => Main.player[Projectile.owner];
		private Vector2 Target => new(Projectile.ai[0], Projectile.ai[1]);

		public override string Texture => "Terraria/Images/MagicPixel";

		public override void SetDefaults()
		{
			Projectile.width = 2;
			Projectile.height = 2;
			Projectile.friendly = false;
			Projectile.hostile = false;
			Projectile.tileCollide = false;
			Projectile.ignoreWater = true;
			Projectile.penetrate = -1;
			Projectile.timeLeft = 2;
			Projectile.netImportant = true;
		}

		public override bool ShouldUpdatePosition() => false;
		public override bool? CanDamage() => false;

		public override void AI()
		{
			WeaponPlayer weaponPlayer = Owner.GetModPlayer<WeaponPlayer>();
			if (!Owner.active || Owner.dead || Owner.HeldItem.ModItem is not FiammettaHandCannon ||
				weaponPlayer.Skill != 2 || !weaponPlayer.SkillActive)
			{
				Projectile.Kill();
				return;
			}

			Projectile.Center = Target;
			Projectile.timeLeft = 2;

			int timer = (int)Projectile.localAI[0]++;
			if (timer % BarrageInterval == 0 && Projectile.owner == Main.myPlayer &&
				Owner.ownedProjectileCounts[ModContent.ProjectileType<FiammettaCannonHoldout>()] < 1)
			{
				FiammettaHandCannon.SpawnHoldout(Projectile.GetSource_FromThis(), Owner, Target,
					Owner.GetWeaponDamage(Owner.HeldItem), Owner.GetWeaponKnockback(Owner.HeldItem), 3);
			}

		}

		public override bool PreDraw(ref Color lightColor)
		{
			return false;
		}
	}
}
