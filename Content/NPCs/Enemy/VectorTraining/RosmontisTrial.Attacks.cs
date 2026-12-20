using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.NPCs.Enemy.VectorTraining;

internal enum VectorKind { Bolt, Twin, Stake, Heavy, Row, Sweep, Landing, Wave }

public sealed partial class RosmontisTrial
{
    // Each tier opens with a different sequence. Finish committed blows before transitioning.
    private static readonly Move[][] Patterns = {
        new[] { Move.Throw, Move.Twin, Move.Leap, Move.Press, Move.Fault, Move.Mark },
        new[] { Move.Mark, Move.Wall, Move.Fault, Move.Leap, Move.Twin, Move.Barrage, Move.Press },
        new[] { Move.Barrage, Move.Leap, Move.Wall, Move.Mark, Move.Fault, Move.Press, Move.Twin }
    };

    // Ground attacks can land on a platform or the field itself, never underneath it.
    internal bool FindSupport(float x, float start, float end, out Vector2 result)
    {
        if (TrialGround.Find(x, start, Math.Min(end, ArenaFloor), out result)) return true;
        if (start > ArenaFloor || end < ArenaFloor || x < 192 || x >= (Main.maxTilesX - 12) * 16)
            return false;
        result = new Vector2(x, ArenaFloor);
        return true;
    }

    private bool FloorAt(float x, Player player, out Vector2 result)
    {
        // Prefer the platform underneath the target, not the roof above it.
        if (FindSupport(x, player.Bottom.Y - 6, player.Bottom.Y + 880, out result)) return true;
        return FindSupport(x, Ground - 96, Ground + 368, out result);
    }

    private void Fire(VectorKind kind, Vector2 point, int delay, float travel = 0)
    {
        if (!Authority) return;
        int damage = kind switch
        {
            VectorKind.Landing or VectorKind.Heavy => 64,
            VectorKind.Wave => 43, VectorKind.Bolt => 48, _ => 54
        };
        float scale = Main.masterMode ? .62f : Main.expertMode ? .74f : 1f;
        int index = Projectile.NewProjectile(NPC.GetSource_FromAI(), point, Vector2.Zero,
            ModContent.ProjectileType<VectorOrdnance>(), (int)((damage + Stage * 3) * scale),
            3f, Main.myPlayer, (int)kind, NPC.whoAmI, delay);
        if (Main.projectile.IndexInRange(index) && Main.projectile[index].ModProjectile is VectorOrdnance shot)
        {
            shot.Init(Serial, point, travel);
            shot.Projectile.netUpdate = true;
        }
    }

    internal void Quake(Vector2 point)
    {
        Fire(VectorKind.Wave, point, 0, -1);
        Fire(VectorKind.Wave, point, 0, 1);
    }

    private void DropAt(Player p, VectorKind kind, float x, int lead, float pattern = 0)
    {
        if (Authority && FloorAt(x, p, out Vector2 point))
            Fire(kind, point, lead, kind == VectorKind.Bolt ? Math.Clamp(NPC.Center.X - x, -480, 480) : pattern);
    }

    private void Columns(Player p, int half, int delay, bool advancing)
    {
        float center = p.Center.X;
        for (int i = -half; i <= half; i++)
        {
            // Stagger a travelling front, or leave an offset lane in a simultaneous wall.
            if (!advancing && i == NPC.direction * 2) continue;
            float spacing = advancing ? 124 : 136;
            int offset = advancing ? (i + half) * 8 : 0;
            // Keep the open lane clear on the return trip. The advancing front leans backwards.
            int side = advancing ? -NPC.direction : Math.Sign(i * NPC.direction - 2);
            int profile = (advancing ? 2 : 0) + (i % 2 == 0 ? 1 : 0);
            DropAt(p, VectorKind.Row, center + i * spacing * NPC.direction, delay + offset, side * (profile + 1));
        }
    }

    private int RunMove(Player p)
    {
        int t = Time;
        float lead = p.Center.X + Math.Clamp(p.velocity.X * 12, -100, 100);
        switch (Action)
        {
            case Move.Deploy:
                if (t == 0) Fire(VectorKind.Landing, NPC.Bottom, 32);
                return 76;
            case Move.Advance:
                return 64 - Stage * 12;
            case Move.Shift:
                if (t == 8) Fire(VectorKind.Landing, NPC.Bottom, 52);
                return 88;
            case Move.Throw: // 思维膨大: fast oblique impacts with a delayed second hit.
                if (t == 8 || t == 52 || t == 96) DropAt(p, VectorKind.Bolt, lead, 46);
                return 174;
            case Move.Twin: // 末梢阻断: pairs bracket a narrow opening, then close on the old centre.
                if (t == 10 || t == 80)
                    for (int side = -1; side <= 1; side += 2)
                        DropAt(p, VectorKind.Twin, lead + side * (t == 10 ? 152 : 95), 61 - Stage * 4, side);
                if (Stage > 0 && t == 132) DropAt(p, VectorKind.Heavy, lead, 62);
                return Stage > 0 ? 230 : 182;
            case Move.Leap:
                Leap(p);
                return Impact + 52 - Stage * 6;
            case Move.Mark: // 如你所愿: two embedded beacons relay the volley as airbursts.
                if (t == 6)
                    for (int side = -1; side <= 1; side += 2)
                        DropAt(p, VectorKind.Stake, lead + side * 244, 52, side);
                if (t == 72 || t == 120 || t == 168)
                    DropAt(p, VectorKind.Bolt, lead, 38);
                return 248;
            case Move.Wall:
                if (t == 8) Columns(p, 4 + Stage, 65, false);
                if (t == 92) DropAt(p, VectorKind.Heavy, lead, 56);
                return 190;
            case Move.Barrage:
                if (t == 6) Columns(p, 4 + Stage, 52, true);
                if (t == 153) Columns(p, 4 + Stage, 63, false);
                return 256;
            case Move.Press:
                if (t == 5)
                {
                    float sign = NPC.direction;
                    if (FloorAt(p.Center.X - sign * 540, p, out var from))
                        Fire(VectorKind.Sweep, from, 49, sign * 1160);
                    if (Stage > 0 && FloorAt(p.Center.X + sign * 540, p, out var other))
                        Fire(VectorKind.Sweep, other, 49, -sign * 1160);
                }
                return 156;
            case Move.Fault:
                if (t == 5 || Stage == 2 && t == 109) DropAt(p, VectorKind.Heavy, lead, 77);
                return Stage == 2 ? 233 : 145;
            default: return 1;
        }
    }
}
