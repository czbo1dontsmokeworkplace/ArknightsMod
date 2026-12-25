using System;
using Microsoft.Xna.Framework;
using Terraria;

namespace ArknightsMod.Content.NPCs.Enemy.Crazelyseon;

public sealed partial class Crazelyseon
{
    private enum Motif { Sides, Tide, Sweep, Lattice, Cradle, Rosette, Pillars, Scissors, Fan, Halo, Minefield, Infall, Return, Counterflow, Orbitals, Gates }
    private Score CurrentScore => Scores[Phase - 1][Cycle];
    private int Variation => CurrentScore.Variant;
    private float Hand => (Cycle + Phase) % 2 == 0 ? 1f : -1f;

    // Each wave commits to the arena snapshot. Later waves can mirror the route.
    private void ScoreLayers(Player p)
    {
        if (IsRitual || IsGarden || Attack is Move.Arrival or Move.Rebirth or Move.Death or Move.Convergence or Move.Skyfall) return;
        Score score = CurrentScore;
        int t = Tick;
        // Avoid telegraphs that get cut off before they can reach the player.
        int beat = 76 - Phase * 3 + Variation % 3 * 5;
        int age = t - (8 + Variation * 2);
        if (age < 0 || age % beat != 0 || age / beat >= Phase + 2) return;
        int wave = age / beat;
        Motif motif = (wave & 1) == 0 ? score.A : score.B;
        // The last crossing must still fit before the next epoch clears the projectiles.
        // Allow seeds time to split (72 beats) and gates to release their delayed crescents.
        int reserve = motif switch
        {
            Motif.Cradle => 168,
            Motif.Gates or Motif.Return => 158,
            Motif.Scissors or Motif.Lattice or Motif.Counterflow => 147,
            Motif.Minefield or Motif.Pillars or Motif.Halo or Motif.Rosette => 106,
            _ => 128
        };
        if (score.Length - t >= reserve) MotifWave(motif, wave, p);
    }

    private void RunScore(Player p)
    {
        int t = Tick, block = t / 120, sub = t % 120;
        float side = (block + Cycle) % 2 == 0 ? -1 : 1;
        if (block >= 2)
            Glide(p.Center - new Vector2(0, 455), 24f, .10f);
        else if (Attack == Move.OrbitPass && block == 0)
        {
            float angle = MathHelper.Pi * (.14f + .78f * Smooth(sub / 119f));
            Glide(anchor + new Vector2(side * 970f * MathF.Cos(angle), -235f - 415f * MathF.Sin(angle)), 33f, .13f);
        }
        else if (Attack == Move.RelayPass && block == 0)
        {
            float shift = Smooth((sub - 26) / 76f);
            Glide(anchor + new Vector2(MathHelper.Lerp(930f, -930f, shift) * side, -380f - 225f * MathF.Sin(shift * MathHelper.Pi)), 37f, .15f);
            ChargeGlow = Smooth(sub / 24f) * Smooth((119 - sub) / 31f) * .6f;
        }
        else if (Attack == Move.Retreat && block == 1)
        {
            float shift = Smooth(sub / 105f);
            Glide(anchor + new Vector2(side * (610f + 315f * MathF.Sin(shift * MathHelper.Pi)), MathHelper.Lerp(375f, -510f, shift)), 31f, .13f);
        }
        else
        {
            Vector2 target = p.Center + new Vector2(side * (575 + (Cycle % 3) * 75), block == 0 ? -380 : 335);
            bool single = Attack != Move.Score;
            int windup = Math.Max(33, 45 - Phase * 2) + (single ? 5 : 0);
            float speed = (36 + Phase * 2f) * (single ? .94f : 1f);
            RunDash(p, sub, target, 32, windup, single ? 31 : 34, speed, Cycle % 3 == 2 ? side * 92f : 0);
        }
        FinishAt(CurrentScore.Length, p);
    }

    private void MotifWave(Motif motif, int wave, Player p)
    {
        if (!Authority) return;
        // Mirror the returning A wave too, not only the intervening B wave.
        float sign = ((wave + wave / 2 + Cycle + Phase) & 1) == 0 ? -1 : 1;
        int warm = 39 - Phase;
        float theta = (Cycle * .43f + wave * .41f) * sign;
        Vector2 center = anchor;
        if (wave > 0 && Attack is not (Move.Collapse or Move.EventHorizon))
        {
            Vector2 offset = p.Center - anchor;
            center = p.Center - offset.SafeNormalize(Vector2.Zero) * Math.Min(200f, offset.Length() * .2f);
        }
        switch (motif)
        {
            case Motif.Sides:
                FireCurtain(center, sign * Vector2.UnitX, 21 + 2 * Phase, 4, 85, 1200, 12, warm);
                break;
            case Motif.Tide:
                // The whole front bends together, so its two escape lanes bend with it.
                FireCurtain(center, sign * Vector2.UnitY, 25 + 2 * Phase, 3 + wave % 3, 87, 920, 16, warm + 5, sign * .32f);
                break;
            case Motif.Sweep:
                FireCurtain(center, (theta + MathHelper.PiOver4).ToRotationVector2(), 23 + 2 * Phase, 3, 90, 1230, 13, warm);
                break;
            case Motif.Lattice:
                FireCurtain(center, sign * Vector2.UnitX, 19 + 2 * Phase, 0, 93, 1140, 13, warm);
                FireCurtain(center, -sign * Vector2.UnitY, 19 + 2 * Phase, 4, 103, 930, 15, warm + 29);
                break;
            case Motif.Cradle:
                for (int lane = -4; lane <= 4; lane++)
                {
                    if (Math.Abs(lane) <= 1) continue;
                    // Opposite banks seed a staggered split across the equator.
                    float bank = Math.Sign(lane) * sign;
                    Vector2 origin = center + new Vector2(lane * 235, bank * 855);
                    Spawn(HazardKind.Seed, origin, new Vector2(-lane * 1.22f, -bank * 11.6f), warm + (4 - Math.Abs(lane)) * 6);
                }
                break;
            case Motif.Rosette:
                for (int bank = -1; bank <= 1; bank += 2)
                    Radial(center + new Vector2(bank * 520, -bank * sign * 270), 14 + Phase, theta * bank, 148,
                        false, warm + (bank > 0 ? 20 : 0), HazardKind.Wavelet);
                break;
            case Motif.Pillars:
                for (int i = -9; i <= 9; i++)
                {
                    if (Math.Abs(i - (wave % 3 - 1) * 2) <= 1) continue;
                    float bank = (i & 1) == 0 ? sign : -sign;
                    EchoLine(center + new Vector2(i * 144, 0), Vector2.UnitY * bank, 965, warm + (9 - Math.Abs(i)) * 4);
                }
                break;
            case Motif.Scissors:
                Vector2 d = (theta + MathHelper.PiOver4).ToRotationVector2();
                FireCurtain(center, d, 21 + 2 * Phase, 3, 92, 1130, 14, warm);
                FireCurtain(center, d.RotatedBy(-sign * MathHelper.PiOver2), 21 + 2 * Phase, 4, 94, 1080, 17, warm + 24, -sign * .19f);
                break;
            case Motif.Fan:
                // Two offset fans pivot about the same distant edge, locked at spawn.
                for (int bank = -1; bank <= 1; bank += 2)
                {
                    Vector2 edge = center + new Vector2(sign * 1090, bank * 415);
                    float at = (center - edge).ToRotation();
                    for (int i = -7; i <= 7; i++)
                        if (Math.Abs(i - bank * 2) > 1)
                            Spawn(HazardKind.Shard, edge, (at + i * .107f).ToRotationVector2() * 12f, warm + (bank > 0 ? 20 : 0));
                }
                break;
            case Motif.Halo:
                Radial(center, 21 + Phase * 3, theta, 290, false, warm, HazardKind.Shard);
                Radial(center, 17 + Phase * 3, theta + .20f, 455, false, warm + 33, HazardKind.Wavelet);
                break;
            case Motif.Minefield:
                for (int row = -2; row <= 2; row++)
                for (int column = -3; column <= 3; column++)
                {
                    if ((column + row) % 2 != 0 || column == wave % 3 - 1) continue;
                    Vector2 origin = center + new Vector2(column * 340 + row * sign * 82, row * 345);
                    Spawn(HazardKind.Mine, origin, Vector2.Zero, warm + 12 + (3 - Math.Abs(column)) * 12);
                }
                break;
            case Motif.Infall:
                // A clear diameter through the inward ring, then two parallel echoes
                // travel down its shoulders, leaving the axis itself open.
                Radial(center, 27 + Phase * 3, theta, 1190, true, warm, HazardKind.Shard);
                Vector2 corridor = theta.ToRotationVector2();
                for (int bank = -1; bank <= 1; bank += 2)
                    EchoLine(center + corridor.RotatedBy(MathHelper.PiOver2) * (bank * 243), corridor * bank, 1190, warm + 50);
                break;
            case Motif.Return:
                Vector2 axis = (sign * Vector2.UnitX).RotatedBy(MathF.Sin(theta) * .26f);
                Vector2 normal = axis.RotatedBy(MathHelper.PiOver2);
                for (int lane = -7; lane <= 7; lane++)
                {
                    if (Math.Abs(lane) <= 1) continue;
                    // Hook away from the middle channel, from alternating sides.
                    float bank = Math.Sign(lane);
                    Vector2 origin = center - axis * (bank * 785) + normal * lane * 126f;
                    Spawn(HazardKind.Boomerang, origin, axis * (bank * 17.8f), warm + (7 - Math.Abs(lane)) * 3, 2.32f);
                }
                break;
            case Motif.Counterflow:
                for (int bank = -1; bank <= 1; bank += 2)
                for (int i = 0; i < 6; i++)
                {
                    Vector2 origin = center + new Vector2(-bank * sign * 1040, bank * (175 + i * 139));
                    Spawn(HazardKind.Crescent, origin, Vector2.UnitX * (bank * sign * 17f),
                        warm + i * 4 + (bank > 0 ? 13 : 0), sign * .38f);
                }
                break;
            case Motif.Orbitals:
                for (int i = 0; i < 16; i++)
                {
                    if (i is 0 or 8) continue;
                    Vector2 radial = (i * MathHelper.TwoPi / 16f + .32f * MathF.Sin(theta)).ToRotationVector2();
                    Vector2 origin = center + radial * 885f;
                    float turn = i < 8 ? sign : -sign;
                    Vector2 tangent = radial.RotatedBy(turn * 2.38f);
                    Spawn(HazardKind.Satellite, origin, tangent * 14.5f, warm + (i % 8) * 2, turn);
                }
                break;
            case Motif.Gates:
                for (int i = 0; i < 6; i++)
                {
                    float bank = i < 3 ? -1f : 1f;
                    float facing = (i & 1) == 0 ? sign : -sign;
                    Vector2 origin = center + new Vector2(-facing * 982, bank * (285 + i % 3 * 220));
                    Vector2 axisOut = new Vector2(facing, -bank * .13f).SafeNormalize(Vector2.UnitX);
                    Spawn(HazardKind.Rift, origin, axisOut * 17f, warm + 7 + (2 - i % 3) * 13, bank * facing);
                }
                break;
        }
    }

    private void EchoLine(Vector2 middle, Vector2 axis, float reach, int delay) =>
        Spawn(HazardKind.Echo, middle - axis * reach, axis * (2f * reach / CrazelyseonHazard.EchoTravel), delay);

    private void FireCurtain(Vector2 center, Vector2 direction, int count, int gap, float spacing,
        float reach, float speed, int delay, float bend = 0f)
    {
        Vector2 normal = direction.RotatedBy(MathHelper.PiOver2);
        Vector2 edge = center - direction * reach;
        int half = count / 2;
        for (int lane = -half; lane <= half; lane++)
        {
            // Two outer wings break first, then the middle of the wave follows.
            int distance = Math.Abs(lane);
            if (Math.Abs(distance - gap) <= 1) continue;
            int launch = delay + (half - distance);
            Spawn(bend == 0 ? HazardKind.Shard : HazardKind.Crescent, edge + normal * lane * spacing,
                direction * speed, launch, bend);
        }
    }

    private void Radial(Vector2 center, int count, float angle, float radius, bool inward, int delay, HazardKind kind)
    {
        for (int i = 0; i < count; i++)
        {
            float arc = MathHelper.TwoPi * i / count;
            if (Math.Abs(MathHelper.WrapAngle(arc)) < .37f ||
                Math.Abs(MathHelper.WrapAngle(arc - MathHelper.Pi)) < .37f) continue;
            Vector2 direction = (angle + arc).ToRotationVector2();
            Spawn(kind, center + direction * radius, direction * (inward ? -13f : 10f + Phase * .6f), delay + (i % 3) * 2);
        }
    }
}
