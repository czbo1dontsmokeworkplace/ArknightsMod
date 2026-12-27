using ArknightsMod.Common.Particle.T;
using System;
using System.Collections.Generic;
using System.IO;
using ArknightsMod.Common.Particle;
using ArknightsMod.Content.Items.Weapons.Medic.Shining;
using ArknightsMod.Players;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.Medic.Shining
{
	public sealed class ShiningBladeProjectile : ModProjectile
	{
		private int Mode => (int)Projectile.ai[0];
		private ref float TargetIndex => ref Projectile.ai[1];
		private ref float Age => ref Projectile.ai[2];
		private const float HomingRange = 980f;
		private const float MaxSpeed = 16.5f;
		private const int HomingDelay = 18;
		private const float HomingInertia = 27f;
		private const int MaxHits = 3;
		private const int DissolveDuration = 30;
		private int hitCount;
		private int lastHitIndex = -1;
		private int retargetLock;
		private int dissolveAge = -1;

		private bool IsDissolving => dissolveAge >= 0;

		private float VisualOpacity
		{
			get
			{
				float fadeIn = MathHelper.SmoothStep(0f, 1f,
					MathHelper.Clamp(Age / 10f, 0f, 1f));
				if (!IsDissolving)
					return fadeIn;
				float fadeOut = 1f - MathHelper.SmoothStep(0f, 1f,
					MathHelper.Clamp(dissolveAge / (float)DissolveDuration, 0f, 1f));
				return fadeIn * fadeOut;
			}
		}

		public override string Texture => ArknightsMod.noTexture;

		public override void SetStaticDefaults()
		{
			ProjectileID.Sets.TrailCacheLength[Type] = 24;
			ProjectileID.Sets.TrailingMode[Type] = 2;
		}

		public override void SetDefaults()
		{
			Projectile.width = 22;
			Projectile.height = 14;
			Projectile.friendly = true;
			Projectile.hostile = false;
			Projectile.DamageType = DamageClass.Magic;
			// 闪灵的源石剑不受物块阻挡，追踪目标时可以完整穿墙。
			Projectile.tileCollide = false;
			Projectile.ignoreWater = true;
			// 穿透由本弹幕自行计数，第三次命中后进入可见的消散阶段，而不是瞬间死亡。
			Projectile.penetrate = -1;
			Projectile.usesLocalNPCImmunity = true;
			// extraUpdates = 1：同一敌人至少间隔十帧，不在重叠瞬间耗尽多次伤害。
			Projectile.localNPCHitCooldown = 20;
			Projectile.timeLeft = 150;
			Projectile.extraUpdates = 1;
		}

		public override void AI()
		{
			Age++;
			if (IsDissolving)
			{
				dissolveAge++;
				Projectile.velocity *= 0.88f;
				Projectile.rotation += 0.035f * (Projectile.identity % 2 == 0 ? 1f : -1f);
				if (!Main.dedServ && dissolveAge % 5 == 0 && VisualOpacity > 0.08f)
					ShiningVisuals.SpawnBladeDissolveMote(Projectile.Center, Projectile.velocity, VisualOpacity);
				if (dissolveAge >= DissolveDuration)
					Projectile.Kill();
				return;
			}

			if (Projectile.timeLeft <= DissolveDuration + 2)
			{
				BeginDissolve();
				return;
			}

			if (retargetLock > 0)
				retargetLock--;
			HomeTowardTarget();
			Projectile.rotation = Projectile.velocity.ToRotation();
			Lighting.AddLight(Projectile.Center, Mode == 3
				? new Vector3(0.35f, 0.42f, 0.52f)
				: new Vector3(0.22f, 0.28f, 0.36f));
			if (!Main.dedServ)
				ShiningVisuals.SpawnBladeTrail(Projectile, (int)Age, VisualOpacity);
		}

		private void HomeTowardTarget()
		{
			if (Age <= HomingDelay)
			{
				FreeDrift(0.996f);
				return;
			}

			// 只由持有者选择目标；ai 同步目标及轨迹进度，其他端执行相同的运动预测。
			if (Projectile.owner == Main.myPlayer)
			{
				int closest = -1;
				float distance = HomingRange;
				foreach (NPC npc in Main.ActiveNPCs)
				{
					if (!npc.CanBeChasedBy(Projectile)
						|| (retargetLock > 0 && npc.whoAmI == lastHitIndex))
						continue;
					float candidateDistance = Projectile.Distance(npc.Center);
					if (candidateDistance >= distance)
						continue;
					closest = npc.whoAmI;
					distance = candidateDistance;
				}
				if (TargetIndex != closest + 1 || (int)Age % 30 == 0)
					Projectile.netUpdate = true;
				TargetIndex = closest + 1;
			}

			int index = (int)TargetIndex - 1;
			if (!Main.npc.IndexInRange(index) || !Main.npc[index].CanBeChasedBy(Projectile)
				|| Projectile.Distance(Main.npc[index].Center) >= HomingRange)
			{
				FreeDrift(0.992f);
				return;
			}

			NPC target = Main.npc[index];
			Vector2 currentVelocity = Projectile.velocity;
			if (currentVelocity.Length() < 0.1f)
				currentVelocity = (target.Center - Projectile.Center).SafeNormalize(Vector2.UnitX) * 4f;
			Vector2 desiredDirection = (target.Center - Projectile.Center)
				.SafeNormalize(currentVelocity.SafeNormalize(Vector2.UnitX));
			float warmup = Utils.GetLerpValue(HomingDelay, HomingDelay + 36f, Age, true);
			float closePressure = Utils.GetLerpValue(360f, 70f, Projectile.Distance(target.Center), true);
			float pullStrength = MathHelper.Lerp(0.35f, 1f, Math.Max(warmup, closePressure * 0.75f));
			// 参考 BrinyBaron_HomingLightOrb：高惯性混合速度，柔和地弯向目标。
			float desiredSpeed = MathHelper.Lerp(10.5f, MaxSpeed, pullStrength);
			Vector2 desiredVelocity = desiredDirection * desiredSpeed;
			Projectile.velocity = (currentVelocity * HomingInertia + desiredVelocity) / (HomingInertia + 1f);
			float sway = MathF.Sin((Age + Projectile.identity * 7f) * 0.075f)
				* MathHelper.Lerp(0.012f, 0.004f, pullStrength);
			Projectile.velocity = Projectile.velocity.RotatedBy(sway);
			if (Projectile.velocity.Length() > MaxSpeed)
				Projectile.velocity = Projectile.velocity.SafeNormalize(desiredDirection) * MaxSpeed;
		}

		private void FreeDrift(float damping)
		{
			float wander = MathF.Sin((Age + Projectile.identity * 5f) * 0.08f) * 0.006f;
			Projectile.velocity = Projectile.velocity.RotatedBy(wander) * damping;
		}

		public override bool? CanDamage() => IsDissolving ? false : null;

		public override bool? CanHitNPC(NPC target)
		{
			if (IsDissolving || (retargetLock > 0 && target.whoAmI == lastHitIndex))
				return false;
			return null;
		}

		public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
		{
			hitCount++;
			lastHitIndex = target.whoAmI;
			retargetLock = 12;
			TargetIndex = 0f;
			Projectile.timeLeft = Math.Max(Projectile.timeLeft, 52);
			float deflection = (Projectile.identity + hitCount) % 2 == 0 ? 0.16f : -0.16f;
			Projectile.velocity = Projectile.velocity.RotatedBy(deflection) * 0.96f;

			if (!Main.dedServ)
			{
				ShiningVisuals.SpawnBladeImpact(target.Center, Projectile.velocity, Mode,
					hitCount, hitCount >= MaxHits);
				SoundEngine.PlaySound(SoundID.NPCHit53 with
				{
					Volume = 0.28f,
					Pitch = -0.08f + hitCount * 0.08f,
					MaxInstances = 5
				}, target.Center);
			}

			if (Projectile.owner == Main.myPlayer)
				Projectile.netUpdate = true;
			if (Projectile.owner == Main.myPlayer && damageDone > 0
				&& !target.friendly && target.type != NPCID.TargetDummy
				&& Main.player.IndexInRange(Projectile.owner))
				Main.player[Projectile.owner].GetModPlayer<ShiningStaffPlayer>()
					.TryHealFromAttack(target.Center, Projectile.damage);

			if (hitCount >= MaxHits)
				BeginDissolve();
		}

		public override bool OnTileCollide(Vector2 oldVelocity)
		{
			Projectile.velocity = -oldVelocity * 0.12f;
			BeginDissolve();
			return false;
		}

		private void BeginDissolve()
		{
			if (IsDissolving)
				return;
			dissolveAge = 0;
			TargetIndex = 0f;
			Projectile.tileCollide = false;
			Projectile.friendly = false;
			Projectile.timeLeft = DissolveDuration + 4;
			if (!Main.dedServ)
				ShiningVisuals.SpawnBladeDissolveStart(Projectile.Center, Projectile.velocity, Mode);
			if (Projectile.owner == Main.myPlayer)
				Projectile.netUpdate = true;
		}

		public override void OnKill(int timeLeft)
		{
			// 正常消散期间已经逐步释放碎屑；这里只兜底处理外部强制删除。
			if (!Main.dedServ && !IsDissolving)
				ShiningVisuals.SpawnBladeFragments(Projectile.Center, Projectile.velocity, Mode == 3 ? 8 : 5);
		}

		public override void SendExtraAI(BinaryWriter writer)
		{
			writer.Write(Projectile.timeLeft);
			writer.Write((byte)Math.Clamp(hitCount, 0, MaxHits));
			writer.Write((short)lastHitIndex);
			writer.Write((byte)Math.Clamp(retargetLock, 0, byte.MaxValue));
			writer.Write((short)dissolveAge);
		}

		public override void ReceiveExtraAI(BinaryReader reader)
		{
			Projectile.timeLeft = Math.Clamp(reader.ReadInt32(), 1, 150);
			hitCount = Math.Clamp((int)reader.ReadByte(), 0, MaxHits);
			lastHitIndex = reader.ReadInt16();
			retargetLock = reader.ReadByte();
			dissolveAge = Math.Clamp((int)reader.ReadInt16(), -1, DissolveDuration);
			if (IsDissolving)
			{
				Projectile.friendly = false;
				Projectile.tileCollide = false;
			}
		}

		public override bool PreDraw(ref Color lightColor)
		{
			return global::ArknightsMod.Content.Projectiles.ClassicWeaponSprite.Draw(Projectile, ProjectileID.IceBolt, Color.LightGreen);
		}
	}

	/// <summary>
	/// 命中产生的治疗术体。它先从敌人伤口侧向逸出，再转向施术者；抵达后才实际结算治疗。
	/// </summary>
	public sealed class ShiningHealingWispProjectile : ModProjectile
	{
		private int HealAmount => Math.Max(1, (int)Projectile.ai[0]);
		private ref float Phase => ref Projectile.ai[1];
		private ref float Age => ref Projectile.ai[2];
		private const int AbsorbDuration = 18;
		private const int MissFadeDuration = 24;

		public override string Texture => ArknightsMod.noTexture;

		public override void SetStaticDefaults()
		{
			ProjectileID.Sets.TrailCacheLength[Type] = 18;
			ProjectileID.Sets.TrailingMode[Type] = 2;
		}

		public override void SetDefaults()
		{
			Projectile.width = 18;
			Projectile.height = 18;
			Projectile.friendly = false;
			Projectile.hostile = false;
			Projectile.tileCollide = false;
			Projectile.ignoreWater = true;
			Projectile.penetrate = -1;
			Projectile.timeLeft = 180;
			Projectile.extraUpdates = 1;
			Projectile.netImportant = true;
		}

		public override bool? CanDamage() => false;

		public override bool ShouldUpdatePosition() => Phase == 0f;

		public override void AI()
		{
			if (!Main.player.IndexInRange(Projectile.owner))
			{
				Projectile.Kill();
				return;
			}

			Player owner = Main.player[Projectile.owner];
			if (!owner.active || owner.dead)
			{
				Projectile.Kill();
				return;
			}

			Age++;
			Vector2 destination = owner.MountedCenter - Vector2.UnitY * 6f;
			if (Phase == 1f)
			{
				Projectile.Center = Vector2.Lerp(Projectile.Center, destination, 0.38f);
				Projectile.velocity = Vector2.Zero;
				Projectile.rotation += 0.16f;
				if (Age >= AbsorbDuration)
					Projectile.Kill();
				return;
			}

			if (Phase == 2f)
			{
				Projectile.velocity *= 0.88f;
				Projectile.rotation += 0.08f;
				if (Age >= MissFadeDuration)
					Projectile.Kill();
				return;
			}

			if (Projectile.timeLeft <= MissFadeDuration + 2)
			{
				Phase = 2f;
				Age = 0f;
				if (Projectile.owner == Main.myPlayer)
					Projectile.netUpdate = true;
				return;
			}

			Vector2 toOwner = destination - Projectile.Center;
			float distance = toOwner.Length();
			if (distance <= 22f)
			{
				BeginAbsorption(owner, destination);
				return;
			}

			Vector2 desiredDirection = toOwner.SafeNormalize(Vector2.UnitY);
			if (Age <= 8f)
			{
				float openingCurve = Projectile.identity % 2 == 0 ? 0.035f : -0.035f;
				Projectile.velocity = Projectile.velocity.RotatedBy(openingCurve) * 0.985f;
			}
			else
			{
				float closePressure = Utils.GetLerpValue(340f, 55f, distance, true);
				float desiredSpeed = MathHelper.Lerp(8.5f, 18f, closePressure);
				float turnRate = MathHelper.Lerp(0.065f, 0.22f, closePressure);
				float currentAngle = Projectile.velocity.SafeNormalize(desiredDirection).ToRotation();
				float newAngle = currentAngle.AngleTowards(desiredDirection.ToRotation(), turnRate);
				float newSpeed = MathHelper.Lerp(Projectile.velocity.Length(), desiredSpeed,
					MathHelper.Lerp(0.08f, 0.22f, closePressure));
				Projectile.velocity = newAngle.ToRotationVector2() * newSpeed;
			}

			Projectile.rotation = Projectile.velocity.ToRotation();
			Lighting.AddLight(Projectile.Center, 0.08f, 0.12f, 0.13f);
			if (!Main.dedServ)
				ShiningVisuals.SpawnHealingTrail(Projectile, (int)Age);
		}

		private void BeginAbsorption(Player owner, Vector2 destination)
		{
			Phase = 1f;
			Age = 0f;
			Projectile.Center = destination;
			Projectile.velocity = Vector2.Zero;
			if (Projectile.localAI[0] == 0f && !Main.dedServ)
			{
				Projectile.localAI[0] = 1f;
				ShiningVisuals.SpawnHealingArrival(destination);
			}
			if (Main.netMode != NetmodeID.MultiplayerClient)
			{
				global::ArknightsMod.Content.Items.Weapons.Medic.MedicHealingNet.Heal(owner, owner, 2);
				Projectile.netUpdate = true;
			}
		}

		private float GetVisualOpacity()
		{
			if (Phase == 1f)
				return 1f - MathHelper.SmoothStep(0f, 1f,
					MathHelper.Clamp(Age / AbsorbDuration, 0f, 1f));
			if (Phase == 2f)
				return 1f - MathHelper.SmoothStep(0f, 1f,
					MathHelper.Clamp(Age / MissFadeDuration, 0f, 1f));
			return MathHelper.SmoothStep(0f, 1f, MathHelper.Clamp(Age / 8f, 0f, 1f));
		}

		public override bool PreDraw(ref Color lightColor)
		{
        return global::ArknightsMod.Content.Projectiles.ClassicWeaponSprite.Draw(Projectile,
            Terraria.ID.ProjectileID.IceBolt, Microsoft.Xna.Framework.Color.LightGreen);
    }
	}

	public sealed class ShiningBarrierProjectile : ModProjectile
	{
		private float lastReceivedHp = -1f;
		public override string Texture => ArknightsMod.noTexture;




		public override void SetStaticDefaults() => ProjectileID.Sets.DrawScreenCheckFluff[Type] = 360;

		public override void SetDefaults()
		{
			Projectile.width = 156;
			Projectile.height = 156;
			Projectile.friendly = false;
			Projectile.hostile = false;
			Projectile.tileCollide = false;
			Projectile.ignoreWater = true;
			Projectile.penetrate = -1;
			Projectile.timeLeft = 120;
			Projectile.netImportant = true;
		}

		public override bool ShouldUpdatePosition() => false;
		public override bool? CanDamage() => false;

		public override void AI()
		{
			if (!Main.player.IndexInRange(Projectile.owner))
			{
				Projectile.Kill();
				return;
			}

			Player owner = Main.player[Projectile.owner];
			if (!owner.active || owner.dead)
			{
				Projectile.Kill();
				return;
			}
			// 实际吸收伤害由持有者结算；远端只读取同步后的盾量，不读取未同步的 ModPlayer。
			if (Projectile.owner == Main.myPlayer)
			{
				ShiningStaffPlayer shield = owner.GetModPlayer<ShiningStaffPlayer>();
				if (shield.ShieldHp <= 0 || shield.ShieldTime <= 0)
				{
					Projectile.Kill();
					return;
				}
				Projectile.localAI[0]++;
				if (Projectile.ai[0] != shield.ShieldHp || Projectile.ai[1] != shield.ShieldMax
					|| Projectile.localAI[0] % 30f == 0f)
					Projectile.netUpdate = true;
				Projectile.ai[0] = shield.ShieldHp;
				Projectile.ai[1] = shield.ShieldMax;
				Projectile.ai[2] = shield.ShieldHitFlash;
				Projectile.timeLeft = 120;
			}
			else
				Projectile.ai[2] *= 0.86f;

			Projectile.Center = owner.MountedCenter;
			Projectile.rotation += 0.011f;
            if (!Main.dedServ && Main.rand.NextBool(3)) ShiningVisuals.SpawnBarrierParticles(Projectile.Center, true, 2);
			Lighting.AddLight(Projectile.Center, 0.18f, 0.21f, 0.28f);
		}

		public override void SendExtraAI(BinaryWriter writer) => writer.Write(Projectile.timeLeft);

		public override void ReceiveExtraAI(BinaryReader reader)
		{
			// 原版弹幕包不带 timeLeft；显式续期同时支持中途加入和断线后的超时清理。
			Projectile.timeLeft = Math.Clamp(reader.ReadInt32(), 1, 120);
			if (!Main.dedServ && Projectile.owner != Main.myPlayer)
			{
				if (lastReceivedHp < 0f)
					ShiningVisuals.SpawnBarrierParticles(Projectile.Center, true, 16);
				else if (Projectile.ai[0] < lastReceivedHp)
					ShiningVisuals.SpawnBarrierHit(Projectile.Center, false);
			}
			lastReceivedHp = Projectile.ai[0];
		}

		public override void DrawBehind(int index, List<int> behindNPCsAndTiles, List<int> behindNPCs,
			List<int> behindProjectiles, List<int> overPlayers, List<int> overWiresUI)
			=> overPlayers.Add(index);

		public override bool PreDraw(ref Color lightColor)
		{
			float ratio = Projectile.ai[1] > 0f ? Projectile.ai[0] / Projectile.ai[1] : 0f;
			
			return false;
		}

		public override void OnKill(int timeLeft)
		{
			if (!Main.dedServ)
				ShiningVisuals.SpawnBarrierParticles(Projectile.Center, false, 18);
		}
	}

	public sealed class ShiningSanctuaryProjectile : ModProjectile
	{
		private ref float Lifetime => ref Projectile.ai[0];
		private ref float Age => ref Projectile.ai[1];

		public override string Texture => ArknightsMod.noTexture;

		public override void SetStaticDefaults() => ProjectileID.Sets.DrawScreenCheckFluff[Type] = 720;

		public override void SetDefaults()
		{
			Projectile.width = 420;
			Projectile.height = 220;
			Projectile.friendly = false;
			Projectile.hostile = false;
			Projectile.tileCollide = false;
			Projectile.ignoreWater = true;
			Projectile.penetrate = -1;
			Projectile.timeLeft = 120;
			Projectile.netImportant = true;
		}

		public override bool ShouldUpdatePosition() => false;
		public override bool? CanDamage() => false;

		public override void AI()
		{
			if (!Main.player.IndexInRange(Projectile.owner))
			{
				Projectile.Kill();
				return;
			}

			Player owner = Main.player[Projectile.owner];
			WeaponPlayer weaponPlayer = owner.GetModPlayer<WeaponPlayer>();
			bool isOwner = Projectile.owner == Main.myPlayer;
			if (!owner.active || owner.dead || Age >= Lifetime
				|| (isOwner && (owner.HeldItem.ModItem is not ShiningStaff
					|| weaponPlayer.Skill != 2 || !weaponPlayer.SkillActive)))
			{
				Projectile.Kill();
				return;
			}

			Age++;
			Projectile.Center = owner.MountedCenter + new Vector2(0f, 28f);
			if (isOwner)
			{
				Projectile.timeLeft = 120;
				if (Age % 30f == 0f)
					Projectile.netUpdate = true;
			}
			Lighting.AddLight(owner.Center, 0.24f, 0.25f, 0.32f);
			if (!Main.dedServ && Age % 12f == 0f)
				ShiningVisuals.SpawnSanctuaryMote(Projectile.Center, 196f);
		}

		public override void SendExtraAI(BinaryWriter writer) => writer.Write(Projectile.timeLeft);

		public override void ReceiveExtraAI(BinaryReader reader)
			=> Projectile.timeLeft = Math.Clamp(reader.ReadInt32(), 1, 120);

		public override void DrawBehind(int index, List<int> behindNPCsAndTiles, List<int> behindNPCs,
			List<int> behindProjectiles, List<int> overPlayers, List<int> overWiresUI)
			=> behindNPCsAndTiles.Add(index);

		public override bool PreDraw(ref Color lightColor)
		{
			float duration = Math.Max(1f, Lifetime);
			float fadeIn = MathHelper.Clamp(Age / 24f, 0f, 1f);
			float fadeOut = MathHelper.Clamp((duration - Age) / 30f, 0f, 1f);
			
			return false;
		}
	}

    internal static class ShiningVisuals
    {
        private static void DustBurst(Vector2 center, int count, float speed)
        {
            if (Main.dedServ) return;
            for (int i = 0; i < count; i++)
            {
                Dust dust = Dust.NewDustPerfect(center, DustID.IceTorch,
                    Main.rand.NextVector2Circular(speed, speed), 100, default, 0.9f);
                dust.noGravity = true;
            }
        }
        internal static void SpawnBladeTrail(Projectile p, int age, float opacity)
        {
            if (age % 6 == 0) DustBurst(p.Center, 1, 0.7f);
        }
        internal static void SpawnBladeImpact(Vector2 c, Vector2 v, int mode, int hitCount, bool finalHit)
            => DustBurst(c, finalHit ? 9 : 5, 2f);
        internal static void SpawnBladeDissolveStart(Vector2 c, Vector2 v, int mode) => DustBurst(c, 4, 1.5f);
        internal static void SpawnBladeDissolveMote(Vector2 c, Vector2 v, float opacity) => DustBurst(c, 1, 0.7f);
        internal static void SpawnHealingTrail(Projectile p, int age)
        {
            if (age % 6 == 0) DustBurst(p.Center, 1, 0.5f);
        }
        internal static void SpawnHealingArrival(Vector2 c) => DustBurst(c, 6, 1.5f);
        internal static void SpawnBarrierParticles(Vector2 c, bool inward, int count)
        {
            if (Main.dedServ) return;
            for (int i = 0; i < Math.Min(count, 8); i++)
            {
                Vector2 radial = Main.rand.NextVector2Unit();
                Dust dust = Dust.NewDustPerfect(c + radial * 65f, DustID.IceTorch,
                    radial * (inward ? -0.6f : 1.8f), 100, default, 0.85f);
                dust.noGravity = true;
            }
        }
        internal static void SpawnBarrierHit(Vector2 c, bool broken) => DustBurst(c, broken ? 12 : 5, 2f);
        internal static void SpawnBladeFragments(Vector2 c, Vector2 v, int count) => DustBurst(c, count, 2f);
        internal static void SpawnSanctuaryMote(Vector2 c, float radius)
        {
            if (Main.dedServ) return;
            Dust dust = Dust.NewDustPerfect(c + new Vector2(Main.rand.NextFloat(-radius, radius), 0f),
                DustID.IceTorch, new Vector2(0f, -0.8f), 100, default, 1f);
            dust.noGravity = true;
        }
    }
}
