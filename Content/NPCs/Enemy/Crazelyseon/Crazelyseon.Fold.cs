using System;
using Microsoft.Xna.Framework;
using Terraria;

namespace ArknightsMod.Content.NPCs.Enemy.Crazelyseon;

public sealed partial class Crazelyseon
{
    // 40 authored ticks per second. The longest regular score (MirrorPass)
    // still has time for a full tell before the next transit.
    private const int FoldPeriod = 14 * TicksPerSecond, FoldTail = 144;
    private bool IsLateFold => Attack is Move.Switchback or Move.TidalLock or Move.Prism;
    internal bool IsBloomingFold => IsLateFold || Attack is Move.StarfallLoom or Move.BinaryRift or Move.Redshift;

    private int lateFolds;
    private Move NextFold()
    {
        if (Phase < 3)
            return (foldCount % 3) switch { 0 => Move.StarfallLoom, 1 => Move.BinaryRift, _ => Move.Redshift };
        // Use different openers even if damage races through the previous phase.
        if (Attack == Move.Rebirth)
        {
            lateFolds = 0;
            return Phase switch { 3 => Move.Switchback, 4 => Move.TidalLock, _ => Move.Prism };
        }
        return (++lateFolds % 6) switch
        {
            1 => Move.BinaryRift, 3 => Move.Redshift, 5 => Move.StarfallLoom,
            _ => ((Phase + lateFolds / 2) % 3) switch { 0 => Move.Switchback, 1 => Move.TidalLock, _ => Move.Prism }
        };
    }
    internal float FoldPulse => IsBloomingFold ? Smooth(1f - Math.Abs(blinkClock) / 40f) : 0f;
    private const float FoldRadius = 596f;
    internal Vector2 FoldDestination => anchor + aim * FoldRadius;

    private void RunBloomingFold(Player p)
    {
        int t = -blinkClock;
        if (t < -36)
        {
            Glide(p.Center + new Vector2(Hand * 584, -395), 24, .12f);
            if (Tick % 58 == 0 && blinkClock >= 86)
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
            if (t == -28) Cue(EchoCue.Draw, NPC.Center);
            return;
        }
        if (t == 0)
        {
            if (!Main.dedServ) CrazelyseonVisuals.EmitFold(NPC.Center, FoldDestination, aim);
            NPC.Center = FoldDestination;
            NPC.velocity = Vector2.Zero;
            Cue(EchoCue.Fold, NPC.Center);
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
            if (!IsLateFold) Spawn(HazardKind.BlackSun, anchor, blade, 0, turn * Hand);
            foldCount++;
        }
        Glide(anchor + aim.RotatedBy(Hand * Smooth(t / 144f) * 2.1f) * FoldRadius, 24, .14f);
        if (IsLateFold) RunLateFold(t);
        else if (t is 0 or 35 or 70)
        {
            int wave = t / 35;
            if (wave != 0) Cue(EchoCue.Bloom, NPC.Center);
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
        if (t < FoldTail || !Authority) return;
        blinkClock = FoldPeriod - FoldTail;
        FinishAt(0, p);
    }

    private void RunLateFold(int t)
    {
        Vector2 normal = new(-aim.Y, aim.X);
        switch (Attack)
        {
            case Move.Switchback:
                // Read a stepped gap, then slip back through the return bank.
                if (t is not (0 or 39 or 78)) return;
                int step = t / 39;
                int direction = step == 1 ? -1 : 1;
                Vector2 along = aim.RotatedBy(direction * .32f);
                Vector2 across = new(-along.Y, along.X);
                for (int i = -5; i <= 5; i++)
                {
                    if (Math.Abs(i - direction) <= 1) continue;
                    Vector2 start = anchor + across * (i * 146) - along * (direction * 790);
                    Spawn(HazardKind.Echo, start, along * (direction * 58), 29 + Math.Abs(i));
                }
                break;
            case Move.TidalLock:
                // The spiral always stops short of the refuge. Two rails
                // bracket the same space before the outside mines detonate.
                if (t == 0) Spiral(7, Hand, 44);
                else if (t == 38)
                    for (int side = -1; side <= 1; side += 2) Seam(aim, 307 * side, 42);
                else if (t == 71)
                    for (int i = 0; i < 6; i++)
                        Spawn(HazardKind.Mine, anchor + aim.RotatedBy(i * MathHelper.Pi / 3) * 460, Vector2.Zero, 44);
                else return;
                break;
            case Move.Prism:
                // Sweep a triangular aperture around the fold, then reverse
                // the corner shots. The three rails never cross the center.
                if (t is 0 or 24 or 48)
                {
                    Vector2 edge = normal.RotatedBy(Hand * t / 24 * MathHelper.TwoPi / 3);
                    Seam(edge, 254, 42);
                    Vector2 vertex = anchor + edge * 654;
                    for (int j = -2; j <= 2; j++)
                        if (j != 0) Spawn(HazardKind.Boomerang, vertex, -edge.RotatedBy(j * .47f) * 12, 31, -Math.Sign(j) * 2.65f);
                }
                else return;
                break;
        }
        Cue(EchoCue.Bloom, NPC.Center);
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
