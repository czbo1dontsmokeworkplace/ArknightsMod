using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace ArknightsMod.Content.NPCs.Enemy.Crazelyseon;

public sealed partial class Crazelyseon
{
    // 48 authored ticks per second. The longest regular score (MirrorPass)
    // still has time for a full tell before the next transit.
    private const int FoldPeriod = 14 * 48, FoldTail = 144;
    internal bool IsBloomingFold => Attack is Move.StarfallLoom or Move.BinaryRift or Move.Redshift;
    internal float FoldPulse => IsBloomingFold ? Smooth(1f - Math.Abs(blinkClock) / 40f) : 0f;
    private const float FoldRadius = 596f;
    internal Vector2 FoldDestination => anchor + aim * FoldRadius;

    private void RunBloomingFold(Player p)
    {
        int t = -blinkClock;
        if (t < -36)
        {
            Glide(p.Center + new Vector2(Hand * 584, -395), 24, .12f);
            if (Tick % 58 == 0)
            {
                float facing = (p.Center - NPC.Center).ToRotation();
                Fan(facing, 7 + 2 * Phase, .126f, 9.5f, 28);
                Spawn(HazardKind.Perimeter, p.Center, facing.ToRotationVector2(), 90, Hand * (int)RimPath.Petals);
            }
            return;
        }
        if (t == -36)
        {
            anchor = ArenaPoint(p.Center);
            aim = (-2.85f + (foldCount * 1.21f) % 2.5f).ToRotationVector2();
            if (Authority) NPC.netUpdate = true;
        }
        if (t < 0)
        {
            ChargeGlow = Smooth((t + 36f) / 36);
            NPC.velocity *= .80f;
            if (t == -28) Play(SoundID.Item15, NPC.Center);
            return;
        }
        if (t == 0)
        {
            if (!Main.dedServ) CrazelyseonVisuals.EmitFold(NPC.Center, FoldDestination, aim);
            NPC.Center = FoldDestination;
            NPC.velocity = Vector2.Zero;
            Play(SoundID.Item122 with { Volume = .7f, Pitch = -.52f }, NPC.Center);
            Sow(NPC.Center);
            // Frame the existing waves with two cuts around a fixed refuge.
            // Both axes are locked to the fold, including the second volley.
            Vector2 blade = Attack == Move.StarfallLoom ? Vector2.UnitY.RotatedBy(.39f * Hand) : aim;
            float turn = Attack switch
            {
                Move.StarfallLoom => MathHelper.PiOver2,
                Move.BinaryRift => 1.06f,
                _ => -.72f
            };
            Spawn(HazardKind.BlackSun, anchor, blade, 0, turn * Hand);
            foldCount++;
        }
        Glide(anchor + aim.RotatedBy(Hand * Smooth(t / 144f) * 2.1f) * FoldRadius, 24, .14f);
        if (t is 0 or 35 or 70)
        {
            int wave = t / 35;
            Play(SoundID.Item8 with { Volume = .43f, Pitch = -.25f + .2f * wave }, NPC.Center);
            if (Authority)
            {
                switch (Attack)
                {
                    case Move.StarfallLoom: WeaveLanes(wave); break;
                    case Move.BinaryRift: SplitOrbit(wave); break;
                    case Move.Redshift: RecoilHalo(wave); break;
                }
            }
        }
        if (t is BlackSun.First or BlackSun.Second) Play(SoundID.Item109 with { Volume = .48f, Pitch = -.3f }, anchor);
        if (t < FoldTail || !Authority) return;
        blinkClock = FoldPeriod - FoldTail;
        FinishAt(0, p);
    }

    // Opposed, tilted combs with a shared two-lane opening that steps sideways.
    private void WeaveLanes(int wave)
    {
        Vector2 down = Vector2.UnitY.RotatedBy(.39f * Hand);
        Vector2 across = new(down.Y, -down.X);
        for (int i = -7 - Phase; i <= 7 + Phase; i++)
        {
            if (Math.Abs(i - (wave - 1) * 2) <= 1) continue;
            int bank = (i & 1) == 0 ? 1 : -1;
            Vector2 from = anchor + across * (i * 108) - down * (bank * 755);
            Spawn(HazardKind.Shard, from, down * (bank * 14.3f), 27 + Math.Abs(i) % 3 * 2);
        }
    }

    // Two crossing fans. The axis between the foci remains open.
    private void SplitOrbit(int wave)
    {
        Vector2 axis = aim.RotatedBy(Hand * wave * .53f);
        for (int side = -1; side <= 1; side += 2)
        {
            Vector2 focus = anchor + axis * (side * 705);
            for (int i = -6 - Phase; i <= 6 + Phase; i++)
            {
                if (Math.Abs(i) < 2) continue;
                Vector2 v = (-axis * side).RotatedBy(i * .133f) * (13.9f + .35f * Phase);
                Spawn(HazardKind.Crescent, focus, v, 25 + Math.Abs(i), .14f * Math.Sign(i));
            }
        }
    }

    // Returning petals wrap around the inner refuge. Leave two open sectors.
    private void RecoilHalo(int wave)
    {
        int count = 30 + 4 * Phase;
        for (int i = 0; i < count; i++)
        {
            if (i % (count / 2) < 4) continue;
            Vector2 radial = (MathHelper.TwoPi * i / count + Hand * wave * .39f).ToRotationVector2();
            Spawn(HazardKind.Boomerang, anchor + radial * 817, -radial * 12.8f,
                25 + 4 * (i % 3), (wave == 1 ? -Hand : Hand) * 2.87f);
        }
    }
}
