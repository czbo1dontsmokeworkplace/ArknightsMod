using System;
using ArknightsMod.Common.Networking;
using ArknightsMod.Systems;
using ArknightsMod.Systems.Gameplay.Damage;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.Utilities;
using DecaySeedNPC = ArknightsMod.Content.NPCs.Enemy.OF.Decay_Seed.Decay_Seed;

namespace ArknightsMod.Content.NPCs.Enemy.OF.Apostle;


public class Apostle : ModNPC
{
    private enum ActionState { Move, Summon }


    private const int TextureFrameCount = 6;
    private const int SummonFrameCount = 4;
    private const int SummonTicksPerFrame = 6;
    private const int SummonDuration = SummonFrameCount * SummonTicksPerFrame;
    private const int SummonInterval = 5 * 60;
    private const int SeedsPerSummon = 2;
    private const float FlySpeed = 1.5f, FlyAcceleration = 0.08f;
    private const float ApproachDistance = 10f * 16f; // 水平方向只靠近到十格，不主动远离玩家。
    private const float GroundClearance = 6f * 16f; // 身体底部到地面的悬浮高度。
    private const int GroundSearchTiles = 40;
    private const float DetectionRange = 150f * 16f; // 150 格内持续索敌、追踪和召唤。

    private bool IsAuthority => Main.netMode != NetmodeID.MultiplayerClient;
    private bool HasTargetInRange => NPC.HasValidTarget
        && Vector2.DistanceSquared(NPC.Center, Main.player[NPC.target].Center) <= DetectionRange * DetectionRange;
    private ActionState State {
        get => (ActionState)(int)NPC.ai[0];
        set => NPC.ai[0] = (float)value;
    }
    private ref float CycleTimer => ref NPC.ai[1];
    private ref float AnimationTimer => ref NPC.ai[2];

    public override void SetStaticDefaults() => Main.npcFrameCount[Type] = TextureFrameCount;

    public override void SetDefaults() {
        NPC.width = 32;
        NPC.height = 90;
        NPC.lifeMax = 600;
        NPC.defense = 4;
        NPC.damage = 10;
        NPC.knockBackResist = 0.3f;
        NPC.HitSound = SoundID.NPCHit2;
        NPC.DeathSound = SoundID.NPCDeath1;
        NPC.aiStyle = -1;
        AnimationType = -1;
        NPC.noGravity = true;
        NPC.noTileCollide = false;
        NPC.npcSlots = 1f;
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
        if (IsAuthority) NPC.TargetClosest(false);
        if (!HasTargetInRange) {
            ApproachFlightVelocity(Vector2.Zero);
            if (IsAuthority) {
                // 范围内没有存活目标时取消召唤，重新索敌后再计满五秒。
                bool changed = State != ActionState.Move || CycleTimer != 0f;
                State = ActionState.Move;
                CycleTimer = 0f;
                AnimationTimer = 0f;
                if (changed) NPC.netUpdate = true;
                NPC.EncourageDespawn(60);
            }
            return;
        }

        FlyTowards(Main.player[NPC.target]);
        UpdateSummoning();
    }

    /// <summary>只在十格外向玩家靠近；玩家主动靠近时水平减速悬停，召唤不受影响。</summary>
    private void FlyTowards(Player target) {
        float offsetX = target.Center.X - NPC.Center.X;
        if (Math.Abs(offsetX) > 1f) NPC.direction = offsetX > 0f ? 1 : -1;
        // 截断为非负值，距离小于十格时不会反向飞离玩家。
        float approachX = Math.Sign(offsetX) * Math.Max(0f, Math.Abs(offsetX) - ApproachDistance);
        Vector2 offset = new Vector2(approachX, FindHoverCenterY(target) - NPC.Center.Y);
        float distance = offset.Length();
        Vector2 desiredVelocity = distance > FlySpeed ? offset * (FlySpeed / distance) : offset;
        ApproachFlightVelocity(desiredVelocity);
        // 限制本帧位移，防止惯性越过停靠边界或悬浮高度后再来回修正。
        NPC.velocity.X = Math.Clamp(NPC.velocity.X, -Math.Abs(approachX), Math.Abs(approachX));
        NPC.velocity.Y = Math.Clamp(NPC.velocity.Y, -Math.Abs(offset.Y), Math.Abs(offset.Y));
    }

    /// <summary>按脚下物块决定高度；下方没有地面时，以目标脚底高度作为参考。</summary>
    private float FindHoverCenterY(Player target) {
        int x = (int)(NPC.Center.X / 16f);
        int startY = (int)(NPC.Bottom.Y / 16f);
        for (int i = 0; i < GroundSearchTiles; i++) {
            int y = startY + i;
            if (!WorldGen.InWorld(x, y, 1)) break;
            Tile tile = Framing.GetTileSafely(x, y);
            if (!tile.HasTile || tile.IsActuated
                || !(Main.tileSolid[tile.TileType] || Main.tileSolidTop[tile.TileType])) continue;
            float groundY = y * 16f + (tile.IsHalfBlock ? 8f : 0f);
            return groundY - GroundClearance - NPC.height * 0.5f;
        }
        return target.Bottom.Y - GroundClearance - NPC.height * 0.5f;
    }

    /// <summary>同时调整水平与垂直速度，限制斜向飞行的总速度。</summary>
    private void ApproachFlightVelocity(Vector2 desiredVelocity) {
        Vector2 change = desiredVelocity - NPC.velocity;
        float difference = change.Length();
        NPC.velocity = difference <= FlyAcceleration
            ? desiredVelocity
            : NPC.velocity + change * (FlyAcceleration / difference);
    }

    private void UpdateSummoning() {
        CycleTimer = Math.Min(CycleTimer + 1f, SummonInterval);
        if (State == ActionState.Summon) {
            AnimationTimer = Math.Min(AnimationTimer + 1f, SummonDuration);
            if (IsAuthority && AnimationTimer >= SummonDuration) {
                SummonSeeds();
                State = ActionState.Move;
                CycleTimer = 0f;
                AnimationTimer = 0f;
                NPC.netUpdate = true;
            }
        }
        else if (IsAuthority && CycleTimer >= SummonInterval - SummonDuration) {
            // 提前播放四格动画，使每一批实际生成之间恰好间隔 300 tick。
            State = ActionState.Summon;
            AnimationTimer = 0f;
            NPC.netUpdate = true;
        }
    }

    private void SummonSeeds() {
        if (!IsAuthority) return;
        int seedType = ModContent.NPCType<DecaySeedNPC>();
        for (int i = 0; i < SeedsPerSummon; i++) {
            float side = i == 0 ? -1f : 1f;
            Vector2 center = NPC.Center + new Vector2(side * (NPC.width * 0.5f + 12f), -12f);
            int index = EnemyAuthority.NewNPC(NPC.GetSource_FromAI(), (int)center.X,
                (int)center.Y, seedType, Target: NPC.target);
            if (index < 0 || index >= Main.maxNPCs) continue;

            NPC seed = Main.npc[index];
            seed.Center = center;
            // 使徒贴墙时，避免把不会穿墙的枯朽之种生成在墙里。
            if (Collision.SolidCollision(seed.position, seed.width, seed.height))
                seed.Center = NPC.Center;
            seed.netUpdate = true;
            if (Main.netMode == NetmodeID.Server)
                NetMessage.SendData(MessageID.SyncNPC, number: index);
        }
    }

    public override void FindFrame(int frameHeight) {
        NPC.spriteDirection = -NPC.direction;
        int frame = State == ActionState.Summon
            ? 1 + Math.Min((int)AnimationTimer / SummonTicksPerFrame, SummonFrameCount - 1)
            : 0;
        NPC.frame.Y = frame * frameHeight;
    }

    // 防止远处目标仍在检测范围内，使徒却被原版的屏外消失逻辑移除。
    public override bool CheckActive() => !HasTargetInRange;

    public override bool CanHitPlayer(Player target, ref int cooldownSlot) => false;
    public override bool CanHitNPC(NPC target) => false;

    public override bool? CanFallThroughPlatforms()
        => HasTargetInRange && NPC.velocity.Y > 0f;

    private const float NaturalSpawnWeight = 0.05f;
    public override float SpawnChance(NPCSpawnInfo spawnInfo) {
	    if (!NPC.downedFishron) return 0f;

	    return (SpawnCondition.OverworldDaySlime.Chance + SpawnCondition.OverworldNightMonster.Chance)
	           * NaturalSpawnWeight;
    }
}
