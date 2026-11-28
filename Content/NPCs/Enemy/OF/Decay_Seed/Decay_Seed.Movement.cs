using System;
using Microsoft.Xna.Framework;
using Terraria;

namespace ArknightsMod.Content.NPCs.Enemy.OF.Decay_Seed;

public partial class Decay_Seed
{
    /// <summary>持续飞向玩家，靠近且视线无遮挡时立刻切换为冲刺。</summary>
    public void Move() {
        if (IsAuthority) NPC.TargetClosest(false);
        if (!NPC.HasValidTarget) {
            ApproachFlightVelocity(Vector2.Zero);
            if (IsAuthority) NPC.EncourageDespawn(60);
            return;
        }

        Player target = Main.player[NPC.target];
        Vector2 offset = target.Center - NPC.Center;
        float distance = offset.Length();
        if (Math.Abs(offset.X) > 1f) NPC.direction = offset.X > 0f ? 1 : -1;
        if (IsAuthority && distance <= DashStartRange
            && Collision.CanHitLine(NPC.position, NPC.width, NPC.height,
                target.position, target.width, target.height)) {
            // 与目标完全重叠时沿当前朝向冲刺，避免零向量归一化。
            DashDirection = distance > 0.001f
                ? offset * (1f / distance)
                : new Vector2(NPC.direction < 0 ? -1f : 1f, 0f);
            ChangeState(Type.Dash);
            NPC.velocity = DashDirection * DashSpeed;
            return;
        }

        // 以二维向量限制总速度，斜向飞行与水平飞行速度一致。
        Vector2 desiredVelocity = distance > MoveSpeed ? offset * (MoveSpeed / distance) : offset;
        ApproachFlightVelocity(desiredVelocity);
    }

    /// <summary>同时调整水平和垂直速度，转向保留短暂惯性。</summary>
    private void ApproachFlightVelocity(Vector2 desiredVelocity) {
        Vector2 change = desiredVelocity - NPC.velocity;
        float difference = change.Length();
        NPC.velocity = difference <= Acceleration
            ? desiredVelocity
            : NPC.velocity + change * (Acceleration / difference);
    }

    public override bool? CanFallThroughPlatforms()
        => npcType == Type.Dash ? DashDirection.Y > 0f
            : npcType == Type.Move && NPC.HasValidTarget
                && Main.player[NPC.target].Center.Y > NPC.Center.Y;
}
