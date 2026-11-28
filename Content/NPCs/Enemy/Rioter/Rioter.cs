using ArknightsMod.Systems;
using ArknightsMod.Systems.Gameplay.Damage;
using Terraria;
using Microsoft.Xna.Framework;
using System;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.Utilities;

namespace ArknightsMod.Content.NPCs.Enemy.Rioter;

public partial class Rioter : ModNPC
{
	public new enum Type
	{
		Move = 0,
		Attack = 1,
		Dead = 2,
		Idle = 3
	}
	// 状态、计时、跳跃冷却和攻击间隔放入 ai，随原版 NPC 数据同步。
	public Type npcType {
		get => (Type)(int)NPC.ai[0];
		private set => NPC.ai[0] = (float)value;
	}
	private ref float StateTimer => ref NPC.ai[1];
	private ref float JumpCooldown => ref NPC.ai[2];
	private ref float AttackCooldown => ref NPC.ai[3];
	private const int IdleFrames = 4, MoveFrames = 5, AttackFrames = 5, DeadFrames = 3;
	private const int TicksPerFrame = 5;
	private const int AttackInterval = 30;
	private const float MoveSpeed = 2.5f, Acceleration = 0.18f;
	private const int AttackReach = 40;
	// 自然生成权重；实际概率还取决于同一生成池中的其他 NPC。
	private const float NaturalSpawnWeight = 0.05f;
	private bool IsAuthority => Main.netMode != NetmodeID.MultiplayerClient;
	// 攻击动画的第 3、4 帧有伤害，前摇和收势不造成接触伤害。
	private bool IsAttackActive => npcType == Type.Attack
		&& StateTimer >= 2 * TicksPerFrame && StateTimer < 4 * TicksPerFrame;

	public override void SetStaticDefaults() => Main.npcFrameCount[NPC.type] = IdleFrames + MoveFrames + AttackFrames + DeadFrames;

	/// <summary>世界击败首个原版或本模组 Boss 后，加入地表昼夜的自然生成池。</summary>
	public override float SpawnChance(NPCSpawnInfo spawnInfo) {
		bool anyBossDowned = NPC.downedSlimeKing || NPC.downedBoss1 || NPC.downedBoss2
			|| NPC.downedBoss3 || NPC.downedQueenBee || NPC.downedDeerclops || Main.hardMode
			|| NPC.downedQueenSlime || NPC.downedMechBossAny || NPC.downedPlantBoss
			|| NPC.downedGolemBoss || NPC.downedFishron || NPC.downedEmpressOfLight
			|| NPC.downedAncientCultist || NPC.downedMoonlord
			|| DownedBossSystem.DownedPompeii || DownedBossSystem.DownedTheFirstToTalk
			|| DownedBossSystem.DownedFrostNova || DownedBossSystem.DownedAACT
			|| DownedBossSystem.DownedEvolution || DownedBossSystem.DownedW
			|| DownedBossSystem.DownedFaustAndMephisto || DownedBossSystem.DownedMaterialistAntagonizer;
		if (!anyBossDowned) return 0f;

		return (SpawnCondition.OverworldDaySlime.Chance + SpawnCondition.OverworldNightMonster.Chance)
			* NaturalSpawnWeight;
	}

	public override void SetDefaults() {
		NPC.width = Player.defaultWidth;
		NPC.height = Player.defaultHeight;
		NPC.damage = 12;
		NPC.defense = 2;
		NPC.lifeMax = 85;
		NPC.HitSound = SoundID.NPCHit2;
		NPC.DeathSound = SoundID.NPCDeath1;
		NPC.value = 32000;
		NPC.knockBackResist = 0.3f;
		NPC.aiStyle = -1; // 使用下方自定义 AI，重力和物块碰撞仍交给原版。
		AnimationType = -1;
		NPC.npcSlots = 5;
		NPC.friendly = false;
		NPC.noGravity = false;
		if (Main.expertMode) {
			NPC.lifeMax *= 2;
			NPC.damage *= 2;
			NPC.defense *= 2;
		}

		if (Main.masterMode) {
			NPC.lifeMax *= 3;
			NPC.damage *= 3;
			NPC.defense *= 3;
		}
		var genreNPC = NPC.GetGlobalNPC<DamageCategoryNPC>();
		genreNPC.artsResistance = 0.25f;
	}

	public override void FindFrame(int frameHeight)
	{
		NPC.spriteDirection = -NPC.direction;
		// 这里只选择图片，状态转换在 AI 中执行，专用服务器也能正常攻击和死亡。
		int frame = (int)StateTimer / TicksPerFrame;
		frame = npcType switch {
			Type.Idle => frame % IdleFrames,
			Type.Move => IdleFrames + frame % MoveFrames,
			Type.Attack => IdleFrames + MoveFrames + Math.Min(frame, AttackFrames - 1),
			Type.Dead => IdleFrames + MoveFrames + AttackFrames + Math.Min(frame, DeadFrames - 1),
			_ => 0
		};
		NPC.frame.Y = frame * frameHeight;
	}
	public override void AI() {
		if (JumpCooldown > 0) JumpCooldown--;
		if (AttackCooldown > 0) AttackCooldown--;
		StateTimer++;
		switch (npcType) {
			case Type.Idle:
			case Type.Move: Move(); break;
			case Type.Attack: Attack(); break;
			case Type.Dead: Dead(); break;
		}
	}

	public void Move() {
		if (IsAuthority) NPC.TargetClosest(false);
		if (!NPC.HasValidTarget) {
			if (IsAuthority) ChangeState(Type.Idle);
			NPC.velocity.X = Approach(NPC.velocity.X, 0f, Acceleration);
			if (IsAuthority) NPC.EncourageDespawn(60);
			return;
		}

		Player target = Main.player[NPC.target];
		float dx = target.Center.X - NPC.Center.X;
		if (Math.Abs(dx) > 1f) NPC.direction = dx > 0f ? 1 : -1;
		bool grounded = IsGrounded();
		bool inRange = GetAttackHitbox().Intersects(target.Hitbox)
			&& Collision.CanHitLine(NPC.position, NPC.width, NPC.height, target.position, target.width, target.height);
		if (grounded && inRange) {
			NPC.velocity.X = Approach(NPC.velocity.X, 0f, Acceleration * 2f);
			if (IsAuthority) ChangeState(AttackCooldown <= 0 ? Type.Attack : Type.Idle);
			return;
		}

		if (IsAuthority) ChangeState(Type.Move);
		if (FollowDropEntry(target, grounded)) return;

		NPC.velocity.X = Approach(NPC.velocity.X, NPC.direction * MoveSpeed, Acceleration);
		if (grounded) MoveAcrossTerrain();
	}

	public void Attack() {
		// 起手时已锁定朝向；玩家绕后不会让正在挥出的武器瞬间转向。
		NPC.velocity.X = 0f;
		if (IsAuthority && StateTimer >= AttackFrames * TicksPerFrame) {
			AttackCooldown = AttackInterval;
			ChangeState(Type.Idle);
		}
	}

	public void Dead() {
		NPC.velocity.X = 0f;
		NPC.damage = 0;
		NPC.dontTakeDamage = true;
		if (IsAuthority && StateTimer >= DeadFrames * TicksPerFrame) {
			NPC.life = 0;
			NPC.checkDead(); // 走正常死亡流程，保留掉落、击杀计数和联机同步。
		}
	}

	public override bool CheckDead() {
		if (npcType == Type.Dead && StateTimer >= DeadFrames * TicksPerFrame) return true;
		NPC.life = 1;
		NPC.damage = 0;
		NPC.dontTakeDamage = true;
		NPC.velocity.X = 0f;
		// 重复收到致死判定时不重新开始死亡动画。
		if (npcType != Type.Dead) ChangeState(Type.Dead);
		return false;
	}

	public override bool CheckActive() => npcType != Type.Dead;

	public override bool CanHitPlayer(Player target, ref int cooldownSlot)
		=> IsAttackActive && Collision.CanHitLine(NPC.position, NPC.width, NPC.height,
			target.position, target.width, target.height);

	public override bool CanHitNPC(NPC target) => IsAttackActive;

	public override bool ModifyCollisionData(Rectangle victimHitbox, ref int immunityCooldownSlot,
		ref MultipliableFloat damageMultiplier, ref Rectangle npcHitbox) {
		if (IsAttackActive) npcHitbox = GetAttackHitbox();
		return false;
	}

	public override bool? CanFallThroughPlatforms()
		=> npcType == Type.Move && NPC.HasValidTarget && Main.player[NPC.target].Bottom.Y > NPC.Bottom.Y + 32f;

	/// <summary>仅修改打人的范围，不扩大 NPC 受击框或物块碰撞体积。</summary>
	private Rectangle GetAttackHitbox() {
		int width = NPC.width / 2 + AttackReach;
		int x = (int)NPC.Center.X - (NPC.direction < 0 ? width : 0);
		return new Rectangle(x, (int)NPC.position.Y, width, NPC.height);
	}

	private bool IsGrounded() {
		if (NPC.velocity.Y < 0f || (!NPC.collideY && NPC.velocity.Y != 0f)) return false;
		return Collision.TileCollision(NPC.position, new Vector2(0f, 2f), NPC.width, NPC.height).Y < 2f;
	}

	private void ChangeState(Type state) {
		if (npcType == state) return;
		if (state != Type.Move) dropEntry = null;
		npcType = state;
		StateTimer = 0;
		NPC.frameCounter = 0;
		NPC.netUpdate = true;
	}

	private static float Approach(float current, float target, float amount) {
		return current < target ? Math.Min(current + amount, target) : Math.Max(current - amount, target);
	}
}
