using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace ArknightsMod.Content.NPCs.Enemy.Crazelyseon;

// One signature sequence at the head of each phase. These replace the regular
// dash + two motifs for their entire duration, including the recovery period.
public sealed partial class Crazelyseon
{
    private const int FractureDuration = 278;
    private const int MirrorPeriod = 162, MirrorDuration = 3 * MirrorPeriod;
    private const int SpiralDuration = 300;
    private const int PalindromeDuration = 370;
    private const int EclipseDuration = 464;
    private const int MirrorWarning = 48, FoldAt = 16;
    internal float FoldVisibility
    {
        get
        {
            int age = Attack switch
            {
                _ when IsBloomingFold => FoldAt - blinkClock,
                _ when IsGarden && Tick < GardenBeat * 2 => Math.Max(0, Tick - 1) % GardenBeat,
                Move.MirrorPass => Math.Max(0, Tick - 1) % MirrorPeriod,
                Move.Eclipse => Tick - 262,
                _ => -1
            };
            return age < 0 ? 1 : .18f + .82f * Smooth(Math.Abs(age - FoldAt) / 16f);
        }
    }

    internal bool IsRitual => Attack is Move.Fracture or Move.MirrorPass or Move.InwardSpiral or Move.Palindrome or Move.Eclipse;
    private static Vector2 ArenaPoint(Vector2 center)
    {
        // Only the landmarks are clamped. Never reposition or trap a player.
        Vector2 margin = new(1024, 956);
        return Vector2.Clamp(center, margin, new Vector2(Main.maxTilesX * 16f, Main.maxTilesY * 16f) - margin);
    }

    private void RunRitual(Player player)
    {
        switch (Attack)
        {
            case Move.Fracture: RunFracture(); break;
            case Move.MirrorPass:
                int pass = Math.Min(2, Tick / MirrorPeriod);
                Vector2 axis = pass == 0 ? Vector2.UnitX : pass == 1 ? -Vector2.UnitY : .59f.ToRotationVector2();
                Mirror(Tick - pass * MirrorPeriod, axis.RotatedBy((Variation - 1) * .57f),
                    (pass == 1 ? 1 : -1) * (300 + Variation * 64));
                break;
            case Move.InwardSpiral: RunSpiral(); break;
            case Move.Palindrome: RunPalindrome(player); break;
            case Move.Eclipse: RunEclipse(player); break;
        }
        FinishAt(CurrentScore.Length, player);
    }

    private void Seam(Vector2 axis, float offset, int delay)
    {
        Spawn(HazardKind.Seam, anchor + new Vector2(-axis.Y, axis.X) * offset, axis, delay);
    }

    private void RunFracture()
    {
        int wave = Math.Min(Tick / 86, 2);
        int t = Tick - wave * 86;
        const int warning = 50;
        float angle = wave == 0 ? 0 : wave == 1 ? MathHelper.PiOver2 : -.63f;
        Vector2 axis = (angle + (Variation - 1) * .5f).ToRotationVector2();
        if (t == 6)
        {
            // Start with parallel seams, rotate their broad passage, then tilt it.
            for (int i = -3; i <= 3; i++)
            {
                if (wave == 1 && i == 0) continue;
                Seam(axis, i * 307, warning);
            }
        }
        CuePulse(t - 6, warning);
        Glide(anchor + new Vector2(-633 * MathF.Cos(Tick * .019f), -412 - MathF.Sin(Tick * .032f) * 168), 26f, .13f);
    }

    private void Mirror(int t, Vector2 axis, float separation)
    {
        Vector2 entry = anchor - axis * CrazelyseonHazard.MirrorRange;
        Vector2 twin = anchor + new Vector2(-axis.Y, axis.X) * separation;
        if (t == 0)
        {
            Spawn(HazardKind.MirrorGate, anchor, axis, MirrorWarning);
            Spawn(HazardKind.MirrorShade, twin, -axis, MirrorWarning);
        }
        if (ShadePresent && t < MirrorWarning + CrazelyseonHazard.MirrorTravel + 9)
        {
            shadeDirected = true;
            Vector2 mirror = CrazelyseonHazard.MirrorPosition(twin, -axis, t - MirrorWarning);
            ShadeCenter = Vector2.Lerp(ShadeCenter, mirror, Smooth((t + 1f) / FoldAt));
        }
        CuePulse(t, MirrorWarning);
        int run = t - MirrorWarning;
        if (run == CrazelyseonHazard.MirrorTravel - 1)
        {
            // Both outflows follow the committed gate axes, even if the target has moved.
            Vector2 exit = anchor + axis * CrazelyseonHazard.MirrorRange;
            Spawn(HazardKind.Breach, exit, axis, BreachFan.Duration, 1);
            Spawn(HazardKind.Breach, twin - axis * CrazelyseonHazard.MirrorRange, -axis, BreachFan.Duration, -1);
            Play(SoundID.Item122 with { Pitch = .24f, Volume = .53f }, exit);
        }
        if (run < 0)
        {
            // Fold into the already visible entry. Both departure and arrival
            // are harmless. The body is visible at the gate for another 32 ticks.
            if (t < FoldAt)
            {
                NPC.velocity *= .79f;
                return;
            }
            if (t == FoldAt)
            {
                if (!Main.dedServ) CrazelyseonVisuals.EmitFold(NPC.Center, entry, axis);
                Play(SoundID.Item8 with { Pitch = -.68f, Volume = .41f }, entry);
                if (Authority) NPC.netUpdate = true;
            }
            NPC.velocity = Vector2.Zero;
            NPC.Center = entry;
        }
        else if (run < CrazelyseonHazard.MirrorTravel)
        {
            NPC.velocity = Vector2.Zero;
            NPC.Center = CrazelyseonHazard.MirrorPosition(anchor, axis, run);
            NPC.damage = NPC.defDamage;
            DashGlow = Smooth((CrazelyseonHazard.MirrorTravel - run) / 8f);
        }
        else
            Glide(anchor + new Vector2(axis.X * 491, -421), 24f, .12f);
    }

    private void Spiral(int count, float hand, int warning)
    {
        for (int i = 0; i < count; i++)
        {
            float angle = (i + .5f) * MathHelper.TwoPi / count;
            Spawn(HazardKind.Spiral, anchor, angle.ToRotationVector2(), warning, hand);
        }
    }

    private void RunSpiral()
    {
        int t = Tick < 143 ? Tick : Tick - 143;
        bool reverse = Tick >= 143;
        const int warning = 44;
        if (t == 0) Spiral(reverse ? 8 : 6, (reverse ? -1 : 1) * (Variation switch { 0 => .68f, 1 => 1f, _ => -1.16f }), warning);
        CuePulse(t, warning);
        float angle = (reverse ? -1 : 1) * MathHelper.Pi * Smooth(t / 135f);
        Glide(anchor + new Vector2(MathF.Cos(angle) * (reverse ? -638 : 638),
            -357 - MathF.Abs(MathF.Sin(angle)) * 258), 30f, .15f);
    }

    private void RunPalindrome(Player player)
    {
        // Three distinct world snapshots. The last imprint is the first to open.
        // Their damaging intervals never overlap, even if all three were placed
        // on the same tile. A fresh, brief audio cue precedes each release.
        if (Tick is 8 or 48 or 88)
        {
            int i = (Tick - 8) / 40;
            Spawn(HazardKind.Resonance, player.Center, Vector2.Zero, 267 - 106 * i, (i - 1) * (.54f + Variation * .42f));
            Play(SoundID.Item8 with { Pitch = .12f * i, Volume = .54f }, player.Center);
        }
        if (Tick >= 100)
        {
            int release = Math.Clamp((Tick - 100) / 66, 0, 2) * 66 + 143;
            CuePulse(Tick - release + 42, 42);
        }
        float phase = Tick * MathHelper.TwoPi / PalindromeDuration;
        Glide(anchor + new Vector2(726 * MathF.Sin(phase), -423 + 158 * MathF.Sin(phase * 2)), 29f, .13f);
    }

    private void RunEclipse(Player player)
    {
        // Previously learned signals now overlap *during wind-up*, never while live.
        if (Tick == 8 || Tick == 369)
        {
            Vector2 axis = ((Tick == 8 ? .67f : -.67f) + (Variation - 1) * .54f).ToRotationVector2();
            if (Tick == 8)
            {
                Seam(axis, 0, 47);
                Seam(new Vector2(-axis.Y, axis.X), 0, 47);
            }
            else
            {
                Seam(axis, 272, 47);
                Seam(-axis, 272, 47);
                Seam(axis, 792, 47);
                Seam(-axis, 792, 47);
                Seam(new Vector2(-axis.Y, axis.X), 0, 47);
            }
        }
        if (Tick == 65) Spiral(8, -1, 48);
        if (Tick == 159)
            Spawn(HazardKind.Resonance, player.Center, Vector2.Zero, 56, -.67f);
        if (Tick is >= 261 and < 369)
        {
            Mirror(Tick - 261, (.41f + (Variation - 1) * .64f).ToRotationVector2(), 390f);
            return;
        }
        if (Tick < 65) CuePulse(Tick - 8, 47);
        else if (Tick < 159) CuePulse(Tick - 65, 48);
        else if (Tick < 261) CuePulse(Tick - 159, 56);
        else CuePulse(Tick - 369, 47);
        Glide(anchor + new Vector2(670 * MathF.Sin(Tick * .027f), -404 - 166 * MathF.Cos(Tick * .047f)), 31f, .15f);
    }

    private void CuePulse(int t, int warning)
    {
        ChargeGlow = Smooth(t / (float)warning) * Smooth((warning + 17 - t) / 17f);
        if (t == warning - 20)
            Play(SoundID.Item122 with { Volume = .48f, Pitch = -.52f + .10f * Phase }, NPC.Center);
        if (t == warning)
            Play(SoundID.Item109 with { Volume = .61f, Pitch = -.28f + Phase * .08f }, NPC.Center);
    }
}
