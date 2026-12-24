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
        int reserve = motif is Motif.Cradle or Motif.Return ? 128 : 96;
        if (score.Length - t >= reserve) MotifWave(motif, wave, p);
    }

    private void RunScore(Player p)
    {
        int t = Tick, block = t / 120, sub = t % 120;
        float side = (block + Cycle) % 2 == 0 ? -1 : 1;
        if (t >= 239)
            Glide(p.Center - new Vector2(0, 230), 11f, .08f);
        else if (Attack == Move.OrbitPass && block == 0)
        {
            float angle = MathHelper.Pi * (.14f + .78f * Smooth(sub / 119f));
            Glide(anchor + new Vector2(side * 440f * MathF.Cos(angle), -145f - 180f * MathF.Sin(angle)), 15f, .11f);
        }
        else if (Attack == Move.RelayPass && block == 0)
        {
            float shift = Smooth((sub - 32) / 65f);
            Glide(anchor + new Vector2(MathHelper.Lerp(425f, -425f, shift) * side, -230f - 90f * MathF.Sin(shift * MathHelper.Pi)), 16f, .12f);
            ChargeGlow = Smooth(sub / 24f) * Smooth((119 - sub) / 31f) * .6f;
        }
        else if (Attack == Move.Retreat && block == 1)
        {
            float shift = Smooth(sub / 105f);
            Glide(anchor + new Vector2(side * (310f + 120f * MathF.Sin(shift * MathHelper.Pi)), MathHelper.Lerp(165f, -250f, shift)), 14f, .11f);
        }
        else
        {
            Vector2 target = p.Center + new Vector2(side * (290 + (Cycle % 3) * 38), block == 0 ? -210 : 165);
            bool single = Attack != Move.Score;
            int windup = Math.Max(33, 45 - Phase * 2) + (single ? 5 : 0);
            float speed = (20 + Phase * 1.9f) * (single ? .88f : 1f);
            RunDash(p, sub, target, 29, windup, single ? 23 : 25, speed, Cycle % 3 == 2 ? side * 52f : 0);
        }
        FinishAt(CurrentScore.Length, p);
    }

    private void MotifWave(Motif motif, int wave, Player p)
    {
        if (!Authority) return;
        float sign = (wave + Cycle + Phase) % 2 == 0 ? -1 : 1;
        int warm = 35 - Phase * 2;
        float theta = (Cycle * .43f + wave * .41f) * sign;
        // New waves can catch up with a runner. Once visible, a wave never follows.
        Vector2 center = Attack is Move.Collapse or Move.EventHorizon ? anchor :
            Vector2.Lerp(anchor, p.Center, wave == 0 ? 0 : .8f);
        switch (motif)
        {
            case Motif.Sides:
                FireCurtain(center, sign * Vector2.UnitX, 15+Phase*2, wave % 2 == 0 ? -3 : 3, 41, 615, 8 + Phase*.55f, warm);
                break;
            case Motif.Tide:
                FireCurtain(center, sign * Vector2.UnitY, 15+Phase*2, (wave % 3 - 1)*3, 42, 545, 6.8f + Phase*.5f, warm + 7, HazardKind.Wavelet);
                break;
            case Motif.Sweep:
                FireCurtain(center, (theta + MathHelper.PiOver4).ToRotationVector2(), 14+Phase, wave % 2 == 0 ? -2 : 2, 51, 645, 10, warm + 5);
                break;
            case Motif.Lattice:
                FireCurtain(center, sign*Vector2.UnitX, 13+Phase, 0, 52, 565, 9f, warm);
                FireCurtain(center, -sign*Vector2.UnitY, 12+Phase, wave % 2 == 0 ? 2 : -2, 56, 505, 8.8f, warm + 28);
                break;
            case Motif.Cradle:
                for (int i = 0; i < 5 + Phase; i++)
                {
                    if (i == 2 || i == 3) continue;
                    Vector2 origin = center + new Vector2((i - 3) * 115, sign * 410);
                    Spawn(HazardKind.Seed, origin, new Vector2(.7f * sign, -sign * (4.9f + i * .10f)), warm + i * 3);
                }
                break;
            case Motif.Rosette:
                Radial(center + new Vector2(0, -170), 18 + 3*Phase, theta, 105, false, warm + 3, HazardKind.Wavelet);
                break;
            case Motif.Pillars:
                for (int i = -5; i <= 5; i++)
                {
                    if (i >= (wave % 3 - 2) && i <= (wave % 3)) continue;
                    Vector2 origin = center + new Vector2(i * 112, sign * 500);
                    Spawn(HazardKind.Echo, origin, new Vector2(0, -sign * 26), warm + 18 + (int)Math.Abs(i)*3);
                }
                break;
            case Motif.Scissors:
                Vector2 d = (theta + MathHelper.PiOver4).ToRotationVector2();
                FireCurtain(center, d, 13 + Phase, -2, 55, 610, 9.4f, warm + 4);
                FireCurtain(center, d.RotatedBy(-sign * MathHelper.PiOver2), 12 + Phase, 2, 57, 605, 10.2f, warm + 24, HazardKind.Wavelet);
                break;
            case Motif.Fan:
                Vector2 edge = center + new Vector2(sign*495, -210 + (wave % 3)*145);
                float at = (p.Center - edge).ToRotation();
                for (int i = -9; i <= 9; i++)
                    if (Math.Abs(i - (wave % 2 == 0 ? -4 : 3)) > 1)
                        Spawn(HazardKind.Shard, edge, (at + i*.12f).ToRotationVector2() * (7f + Phase*.55f), warm + 8);
                break;
            case Motif.Halo:
                Radial(center, 22+Phase*4, theta, 200, false, warm, HazardKind.Shard);
                Radial(center, 19+Phase*3, theta + .3f, 262, false, warm+34, HazardKind.Wavelet);
                break;
            case Motif.Minefield:
                for (int i = 0; i < 9; i++)
                {
                    if (i == wave % 3 || i == (wave%3 + 4)) continue;
                    Vector2 origin = center + new Vector2((i%3 - 1) * 225 + (wave%2)*48, (i/3 - 1)*184);
                    Spawn(HazardKind.Mine, origin, Vector2.Zero, warm + 28 + (i * 11)%29);
                }
                break;
            case Motif.Infall:
                Radial(center, 24+Phase*3, theta, 590, true, warm + 12, HazardKind.Shard);
                break;
            case Motif.Return:
                Vector2 axis = (sign * Vector2.UnitX).RotatedBy(MathF.Sin(theta) * .26f);
                Vector2 normal = axis.RotatedBy(MathHelper.PiOver2);
                for (int lane = -5; lane <= 5; lane++)
                {
                    if (Math.Abs(lane) <= 1) continue;
                    Vector2 origin = center - axis * 390f + normal * lane * 76f;
                    Spawn(HazardKind.Boomerang, origin, axis * 7.4f, warm + 9 + Math.Abs(lane) * 2,
                        Math.Sign(lane) * (1.72f + Math.Abs(lane) * .064f));
                }
                break;
            case Motif.Counterflow:
                for (int bank = -1; bank <= 1; bank += 2)
                for (int i = 0; i < 4; i++)
                {
                    Vector2 origin = center + new Vector2(-bank * sign * 570f, bank * (146f + i * 91f));
                    Spawn(HazardKind.Crescent, origin, Vector2.UnitX * (bank * sign * 8.2f),
                        warm + 10 + i * 5 + (bank > 0 ? 10 : 0), sign * .26f);
                }
                break;
            case Motif.Orbitals:
                for (int i = 0; i < 10; i++)
                {
                    if (i is 0 or 5) continue;
                    Vector2 radial = (i * MathHelper.TwoPi / 10f + .32f * MathF.Sin(theta)).ToRotationVector2();
                    Vector2 origin = center + radial * new Vector2(382f, 288f);
                    float turn = i < 5 ? sign : -sign;
                    Spawn(HazardKind.Satellite, origin, radial.RotatedBy(turn * MathHelper.PiOver2) * 6.2f,
                        warm + 11 + (i % 5) * 3, turn);
                }
                break;
            case Motif.Gates:
                for (int i = 0; i < 4; i++)
                {
                    float bank = i < 2 ? -1f : 1f;
                    float facing = i % 2 == 0 ? sign : -sign;
                    Vector2 origin = center + new Vector2(-facing * (i % 2 == 0 ? 505f : 425f), bank * (i % 2 == 0 ? 218f : 366f));
                    Vector2 outward = new Vector2(facing, bank * .10f).SafeNormalize(Vector2.UnitX);
                    Spawn(HazardKind.Rift, origin, outward * 7.4f, warm + 16 + i * 9, bank * facing);
                }
                break;
        }
    }
    private void FireCurtain(Vector2 center, Vector2 direction, int count, int gap, float spacing,
        float reach, float speed, int delay, HazardKind kind = HazardKind.Shard)
    {
        Vector2 normal = direction.RotatedBy(MathHelper.PiOver2);
        Vector2 edge = center - direction * reach;
        for (int i = 0; i < count; i++)
        {
            float lane = i - (count - 1) * .5f;
            if (Math.Abs(lane - gap) <= 1.7f || Math.Abs(lane + gap) <= 1.2f) continue;
            Spawn(kind, edge + normal * lane * spacing, direction * speed, delay + (int)(Math.Abs(lane) * .7f));
        }
    }
    private void Radial(Vector2 center, int count, float angle, float radius, bool inward, int delay, HazardKind kind)
    {
        for (int i = 0; i < count; i++)
        {
            if (Math.Abs(MathHelper.WrapAngle(i * MathHelper.TwoPi / count)) < .37f ||
                Math.Abs(MathHelper.WrapAngle(i * MathHelper.TwoPi / count - MathHelper.Pi)) < .33f) continue;
            Vector2 direction = (angle + MathHelper.TwoPi * i / count).ToRotationVector2();
            Spawn(kind, center + direction * radius, direction * (inward ? -9f : 6.3f + Phase*.5f), delay + (i%3)*2);
        }
    }
}
