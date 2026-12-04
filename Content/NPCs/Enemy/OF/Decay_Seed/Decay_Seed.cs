using ArknightsMod.Systems.Gameplay.Damage;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.NPCs.Enemy.OF.Decay_Seed;

/// <summary>持续飞向玩家，靠近后锁定方向冲刺一次，冲刺结束后死亡。</summary>
public partial class Decay_Seed : ModNPC
{
    public new enum Type
    {
        Move = 0,
        Dash = 1,
        Dead = 2
    }

    // 状态和计时使用 ai，服务器决定状态转换并同步。
    public Type npcType {
        get => (Type)(int)NPC.ai[0];
        private set => NPC.ai[0] = (float)value;
    }
    private ref float StateTimer => ref NPC.ai[1];
    private bool IsAuthority => Main.netMode != NetmodeID.MultiplayerClient;

    // 帧编号从 0 开始：0～10 循环移动，第 11 帧固定用于冲刺。
    private const int MoveFrames = 11, DashFrame = 11;
    private const int TicksPerFrame = 5;
    private const float MoveSpeed = 1.5f, Acceleration = 0.10f;
    private const float DashStartRange = 160f; // 距离玩家中心 10 格内开始冲刺。
    private const float DashSpeed = 6f;
    private const int DashDuration = 42; // 放慢冲刺，保留约 250 像素的原冲刺路程。
    private const float PursuitRange = 150f * 16f; // 使徒远处召唤的种子也需能抵达玩家。
    // 锁定方向放进 ai，随状态一同同步给客户端。
    private Vector2 DashDirection {
        get => new Vector2(NPC.ai[2], NPC.ai[3]);
        set { NPC.ai[2] = value.X; NPC.ai[3] = value.Y; }
    }
    private bool IsDashActive => npcType == Type.Dash && StateTimer < DashDuration;

    public override void SetStaticDefaults() => Main.npcFrameCount[NPC.type] = DashFrame + 1;

    public override void SetDefaults() {
        // 移动和冲刺均放慢，降低接触伤害；关闭重力，在空中追踪目标。
        NPC.width = Player.defaultWidth;
        NPC.height = Player.defaultHeight;
        NPC.damage = 14;
        NPC.defense = 0;
        NPC.lifeMax = 24;
        NPC.HitSound = SoundID.NPCHit2;
        NPC.DeathSound = SoundID.NPCDeath1;
        NPC.value = 32000;
        NPC.knockBackResist = 0.3f;
        NPC.aiStyle = -1;
        AnimationType = -1;
        NPC.npcSlots = 5;
        NPC.friendly = false;
        NPC.noGravity = true;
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

    public override void FindFrame(int frameHeight) {
        NPC.spriteDirection = -NPC.direction;
        int frame = npcType == Type.Move
            ? (int)(StateTimer / TicksPerFrame) % MoveFrames
            : DashFrame;
        NPC.frame.Y = frame * frameHeight;
    }

    public override void AI() {
        StateTimer++;
        switch (npcType) {
            case Type.Move:
                Move();
                break;
            case Type.Dash:
                Dash();
                break;
            case Type.Dead:
                // 客户端等待服务器的死亡同步，不再次攻击或自行结算掉落。
                NPC.velocity = Vector2.Zero;
                NPC.damage = 0;
                break;
        }
    }

    public void Dash() {
        // 冲刺途中不重新瞄准；客户端用同步的 ai 方向播放相同的运动。
        if (StateTimer < DashDuration) {
            NPC.velocity = DashDirection * DashSpeed;
            return;
        }
        NPC.velocity = Vector2.Zero;
        if (!IsAuthority) return;
        ChangeState(Type.Dead);
        NPC.damage = 0;
        // 正常即时击杀会触发掉落、击杀统计及死亡同步，不直接将 active 设为 false。
        NPC.StrikeInstantKill();
        if (Main.netMode == NetmodeID.Server)
            NetMessage.SendData(MessageID.SyncNPC, number: NPC.whoAmI);
    }

    // 远处生成的种子在追踪途中保留；离开范围或失去目标后交还原版消失逻辑。
    public override bool CheckActive() => npcType == Type.Move
        && (!NPC.HasValidTarget || Vector2.DistanceSquared(NPC.Center, Main.player[NPC.target].Center)
            > PursuitRange * PursuitRange);

    public override bool CanHitPlayer(Player target, ref int cooldownSlot)
        => IsDashActive && Collision.CanHitLine(NPC.position, NPC.width, NPC.height,
            target.position, target.width, target.height);

    // 冲刺以 NPC 自身碰撞体积造成伤害，不再使用旧近战的前方扩展判定。
    public override bool CanHitNPC(NPC target) => IsDashActive;

    private void ChangeState(Type state) {
        if (npcType == state) return;
        npcType = state;
        StateTimer = 0;
        NPC.frameCounter = 0;
        NPC.netUpdate = true;
    }
}
