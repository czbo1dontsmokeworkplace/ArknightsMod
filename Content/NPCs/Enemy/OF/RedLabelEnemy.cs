using System;
using ArknightsMod.Common.Networking;
using ArknightsMod.Systems.Gameplay.Damage;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.NPCs.Enemy.OF;

/// <summary>红标敌人的共用状态机；地形移动沿用暴徒，各 NPC 分别配置动画和近远程攻击。</summary>
public abstract partial class RedLabelEnemy : ModNPC
{
    private enum ActionState { Move, Shoot, Melee, Idle }
    private ActionState State {
        get => (ActionState)(int)NPC.ai[0];
        set => NPC.ai[0] = (float)value;
    }
    private ref float StateTimer => ref NPC.ai[1];
    private ref float JumpCooldown => ref NPC.ai[2];
    private ref float AttackCooldown => ref NPC.ai[3];
    private bool IsAuthority => Main.netMode != NetmodeID.MultiplayerClient;

    private const int TicksPerFrame = 5;
    private const float MoveSpeed = 2.5f, Acceleration = 0.18f;
    protected virtual float ShootRange => 30f * 16f;
    protected virtual float ShotSpeed => 10f;
    protected virtual int ShotDamage => 6;
    /// <summary>各红标敌人可单独指定射击弹幕，避免替换其他敌人的原版子弹。</summary>
    protected virtual int ShotProjectileType => ProjectileID.BulletDeadeye;
    protected virtual int ShotCooldown => 60;
    protected virtual int MeleeCooldown => 30;
    protected virtual int MeleeReach => 40;
    protected abstract int FrameCount { get; }
    protected abstract int IdleStart { get; }
    protected abstract int IdleFrames { get; }
    protected abstract int MoveStart { get; }
    protected abstract int MoveFrames { get; }
    protected abstract int ShootStart { get; }
    protected abstract int ShootFrames { get; }
    /// <summary>相对于射击动画首帧的开火帧编号，0 表示起手就开火。</summary>
    protected abstract int ShootReleaseFrame { get; }
    protected abstract Vector2 MuzzleOffset { get; }
    protected virtual int MeleeStart => 0;
    protected virtual int MeleeFrames => 0;
    protected virtual int MeleeHitStart => 0;
    protected virtual int MeleeHitEnd => 0;
    private bool IsMeleeActive => State == ActionState.Melee
        && StateTimer >= MeleeHitStart * TicksPerFrame && StateTimer < MeleeHitEnd * TicksPerFrame;

    public override void SetStaticDefaults() => Main.npcFrameCount[Type] = FrameCount;

    public override void SetDefaults() {
        // 基础数值暂沿用暴徒；动画和攻击类型由两个红标 NPC 分别配置。
        NPC.width = Player.defaultWidth;
        NPC.height = Player.defaultHeight;
        NPC.damage = 12;
        NPC.defense = 2;
        NPC.lifeMax = 85;
        NPC.HitSound = SoundID.NPCHit2;
        NPC.DeathSound = SoundID.NPCDeath1;
        NPC.value = 32000;
        NPC.knockBackResist = 0.3f;
        NPC.aiStyle = -1;
        AnimationType = -1;
        NPC.npcSlots = 5;
        NPC.friendly = false;
        NPC.noGravity = false;
        NPC.noTileCollide = false;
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
        NPC.GetGlobalNPC<DamageCategoryNPC>().artsResistance = 0.25f;
    }

    public override void AI() {
        if (JumpCooldown > 0f) JumpCooldown--;
        if (AttackCooldown > 0f) AttackCooldown--;
        StateTimer++;
        switch (State) {
            case ActionState.Move:
            case ActionState.Idle: Move(); break;
            case ActionState.Shoot: Shoot(); break;
            case ActionState.Melee: Melee(); break;
        }
    }

    private void FaceTarget(Player target) {
        float dx = target.Center.X - NPC.Center.X;
        if (Math.Abs(dx) > 1f) NPC.direction = dx > 0f ? 1 : -1;
    }

    private bool CanSee(Player target) => Collision.CanHitLine(NPC.position, NPC.width, NPC.height,
        target.position, target.width, target.height);

    private bool IsMeleeTarget(Player target) => MeleeFrames > 0
        && GetMeleeHitbox().Intersects(target.Hitbox) && CanSee(target);

    private void Move() {
        if (IsAuthority) NPC.TargetClosest(false);
        if (!NPC.HasValidTarget) {
            if (IsAuthority) ChangeState(ActionState.Idle);
            NPC.velocity.X = Approach(NPC.velocity.X, 0f, Acceleration);
            if (IsAuthority) NPC.EncourageDespawn(60);
            return;
        }
        Player target = Main.player[NPC.target];
        FaceTarget(target);
        bool grounded = IsGrounded();
        // 根除者先判断近战；渗透者没有近战动画，贴身仍然射击。
        if (grounded && IsMeleeTarget(target)) {
            NPC.velocity.X = 0f;
            if (IsAuthority) ChangeState(AttackCooldown <= 0f ? ActionState.Melee : ActionState.Idle);
            return;
        }
        if (grounded && Vector2.DistanceSquared(NPC.Center, target.Center) <= ShootRange * ShootRange
            && CanSee(target)) {
            NPC.velocity.X = 0f;
            if (IsAuthority) ChangeState(AttackCooldown <= 0f ? ActionState.Shoot : ActionState.Idle);
            return;
        }

        if (IsAuthority) ChangeState(ActionState.Move);
        if (FollowDropEntry(target, grounded)) return;
        NPC.velocity.X = Approach(NPC.velocity.X, NPC.direction * MoveSpeed, Acceleration);
        if (grounded) MoveAcrossTerrain();
    }

    private void Shoot() {
        NPC.velocity.X = 0f;
        if (!NPC.HasValidTarget) {
            if (IsAuthority) FinishAttack(ShotCooldown);
            return;
        }
        Player target = Main.player[NPC.target];
        FaceTarget(target);
        if (IsAuthority && IsGrounded() && IsMeleeTarget(target)) {
            // 玩家贴身后直接切入近战起手，不能同时开枪和近战命中。
            ChangeState(ActionState.Melee);
            return;
        }
        // 不在 FindFrame 发弹：专用服务器不绘制帧图，AI 计时才是实际开火依据。
        if (IsAuthority && StateTimer == ShootReleaseFrame * TicksPerFrame) {
            if (Vector2.DistanceSquared(NPC.Center, target.Center) <= ShootRange * ShootRange && CanSee(target))
                FireAt(target);
        }
        if (IsAuthority && StateTimer >= ShootFrames * TicksPerFrame)
            FinishAttack(ShotCooldown);
    }

    private void FireAt(Player target) {
        Vector2 offset = MuzzleOffset;
        Vector2 muzzle = NPC.Center + new Vector2(offset.X * NPC.direction, offset.Y);
        // 枪口不能越过紧贴身体的墙；受阻时取消本次发射。
        if (!Collision.CanHitLine(NPC.Center, 1, 1, muzzle, 1, 1)
            || Collision.SolidCollision(muzzle - new Vector2(3f, 3f), 6, 6)) return;
        Vector2 aim = target.Center - muzzle;
        float length = aim.Length();
        Vector2 direction = length > 0.001f ? aim * (1f / length) : new Vector2(NPC.direction, 0f);
        // 使用当前 NPC 配置的敌对弹幕；碰到物块会消失，不会穿墙射击。
        EnemyAuthority.NewProjectile(NPC.GetSource_FromAI(), muzzle, direction * ShotSpeed,
            ShotProjectileType, ShotDamage, 0f, Main.myPlayer, ai1: NPC.whoAmI);
    }

    private void Melee() {
        NPC.velocity.X = 0f;
        // 进入近战时锁定朝向，玩家绕后也不会让挥出的刀瞬间转身。
        if (IsAuthority && StateTimer >= MeleeFrames * TicksPerFrame)
            FinishAttack(MeleeCooldown);
    }

    private void FinishAttack(int cooldown) {
        AttackCooldown = cooldown;
        ChangeState(ActionState.Idle);
    }

    public override void FindFrame(int frameHeight) {
        NPC.spriteDirection = -NPC.direction;
        int frame = (int)StateTimer / TicksPerFrame;
        int index = State switch {
            ActionState.Move => MoveStart + frame % MoveFrames,
            ActionState.Shoot => ShootStart + Math.Min(frame, ShootFrames - 1),
            ActionState.Melee when MeleeFrames > 0 => MeleeStart + Math.Min(frame, MeleeFrames - 1),
            _ => IdleStart + frame % IdleFrames
        };
        NPC.frame.Y = index * frameHeight;
    }

    public override bool CanHitPlayer(Player target, ref int cooldownSlot) => IsMeleeActive && CanSee(target);
    public override bool CanHitNPC(NPC target) => IsMeleeActive;

    public override bool ModifyCollisionData(Rectangle victimHitbox, ref int immunityCooldownSlot,
        ref MultipliableFloat damageMultiplier, ref Rectangle npcHitbox) {
        if (IsMeleeActive) npcHitbox = GetMeleeHitbox();
        return false;
    }

    private Rectangle GetMeleeHitbox() {
        int width = NPC.width / 2 + MeleeReach;
        int x = (int)NPC.Center.X - (NPC.direction < 0 ? width : 0);
        return new Rectangle(x, (int)NPC.position.Y, width, NPC.height);
    }

    public override bool? CanFallThroughPlatforms()
        => State == ActionState.Move && NPC.HasValidTarget && Main.player[NPC.target].Bottom.Y > NPC.Bottom.Y + 32f;

    private bool IsGrounded() {
        if (NPC.velocity.Y < 0f || (!NPC.collideY && NPC.velocity.Y != 0f)) return false;
        return Collision.TileCollision(NPC.position, new Vector2(0f, 2f), NPC.width, NPC.height).Y < 2f;
    }

    private void ChangeState(ActionState state) {
        if (State == state) return;
        if (state != ActionState.Move) dropEntry = null;
        State = state;
        StateTimer = 0f;
        NPC.frameCounter = 0;
        NPC.netUpdate = true;
    }

    private static float Approach(float current, float target, float amount)
        => current < target ? Math.Min(current + amount, target) : Math.Max(current - amount, target);
}
