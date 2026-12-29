using System;
using Microsoft.Xna.Framework;
using Terraria;

namespace ArknightsMod.Content.NPCs.Enemy.Isharmla;

public sealed partial class IsharmlaDragon
{
    internal const int FanBurstPattern = 9;
    internal const int FanBurstAim = 50;
    private const int FanBurstBrake = 66;
    internal const int FanBurstLock = 295;
    internal const int FanBurstFire = 350;
    internal const int FanBurstRecovery = FanBurstFire + IsharmlaFanPulse.GlowTicks;
    private float fanAnchorAngle, fanAngularVelocity, fanBankVelocity;
    private int fanRearTurnSign;
    private bool fanUsesSouls => Pattern == (int)TideMotion.SoulFanBurst;
    internal bool FanPattern => Pattern == FanBurstPattern || fanUsesSouls;
    internal const int SoulSalvoInterval = 6, SoulSalvoCount = 30, SoulsPerSalvo = 7;
    internal static bool IsSoulSalvo(int age) => age >= 0 && age < SoulSalvoInterval * SoulSalvoCount &&
        age % SoulSalvoInterval == 0;
    internal const int FanBurstDuration = FanBurstRecovery + 51;
    internal const int SoulFanBurstDuration = FanBurstFire + SoulSalvoInterval * SoulSalvoCount + 13 + 51;
    internal int FanRecoveryClock => fanUsesSouls ? SoulFanBurstDuration - 51 : FanBurstRecovery;
    internal bool FanBurstFacing => FanPattern && LocalTimer >= FanBurstAim && LocalTimer < FanRecoveryClock
        && Dying == 0 && Boss is { Transition: 0 };
    internal bool FanCameraActive => FanBurstFacing && LocalTimer < FanBurstFire +
        (fanUsesSouls ? (SoulSalvoCount - 1) * SoulSalvoInterval + 1 : IsharmlaFanPulse.LiveTicks);

    private void FanBurstAssault(Isharmla boss, Player player, bool final)
    {
        int clock = LocalTimer;
        ContactActive = false;
        NPC.damage = 0;
        float gather = IsharmlaRules.Smooth((clock - FanBurstAim) / (float)(FanBurstFire - FanBurstAim));
        float vent = 1f - IsharmlaRules.Smooth((clock - FanBurstFire) / (float)(FanRecoveryClock - FanBurstFire));
        Charge = gather * vent;
        Jaw = MathHelper.Lerp(Jaw, Charge * .44f, .12f);
        if (clock < FanBurstBrake)
        {
            // Bank toward an open ocean position before committing to the coast.
            float worldWidth = Main.maxTilesX * 16f;
            int side = Aim.X < 1450f ? 1 : Aim.X > worldWidth - 1450f ? -1 : AttackSide;
            Navigate(Aim + new Vector2(side * 970f, -310f), final ? 36f : 32f, .054f);
            if (clock < FanBurstAim) return;
        }
        if (clock < FanBurstLock)
        {
            if (clock == FanBurstAim)
            {
                fanAnchorAngle = NPC.velocity.SafeNormalize(Direction).ToRotation();
                fanAngularVelocity = fanBankVelocity = 0f;
                fanRearTurnSign = 0;
                if (Authority) NPC.netUpdate = true;
            }
            // Preview the drift from the same velocity that drives the recorded spine.
            Vector2 predicted = PredictFanCenter(NPC.Center, NPC.velocity, FanBurstFire - FanBurstLock);
            float distance = Vector2.Distance(predicted, player.Center);
            float angle = FanAimAngle(predicted, player.Center, FacingAngle, MirrorHead);
            if (clock >= FanBurstBrake)
            {
                float goal = OceanHeading(angle.ToRotationVector2()).ToRotation();
                fanAnchorAngle = FanBankTurn(fanAnchorAngle, goal, distance, clock, AttackSide,
                    ref fanBankVelocity, ref fanRearTurnSign);
                float speedFloor = MathHelper.Lerp(1.65f, 4.1f,
                    IsharmlaRules.Smooth(MathF.Abs(fanBankVelocity) / .022f));
                float speed = MathHelper.Lerp(speedFloor, NPC.velocity.Length(), .91f);
                NPC.velocity = fanAnchorAngle.ToRotationVector2() * speed;
                predicted = PredictFanCenter(NPC.Center, NPC.velocity, FanBurstFire - FanBurstLock);
                angle = FanAimAngle(predicted, player.Center, FacingAngle, MirrorHead);
            }
            else fanAnchorAngle = NPC.velocity.SafeNormalize(Direction).ToRotation();

            // Use the front section of the recorded route, keeping the neck visually
            // attached even while the body tangent is still banking toward the target.
            float neck = fanAnchorAngle;
            if (Spine.Initialized)
            {
                float trailAngle = Spine.Sample(52f).Forward.ToRotation();
                neck = trailAngle.AngleTowards(neck, .32f);
            }
            float turn = FanTurn(FacingAngle, neck, angle, distance, clock, ref fanAngularVelocity);
            Direction = turn.ToRotationVector2();

            if (clock == FanBurstAim + 7) IsharmlaPresentation.Cue(5, Muzzle);
        }
        else if (clock < FanRecoveryClock)
        {
            if (clock == FanBurstLock && Authority)
            {
                // Existing NPC velocity packets synchronize the glide; Start/SweepDirection
                // carry a separate immutable strike. Simulate the same world-edge clamps.
                Vector2 predicted = PredictFanCenter(NPC.Center, NPC.velocity, FanBurstFire - FanBurstLock);
                SweepDirection = Direction.SafeNormalize(Vector2.UnitX);
                MirrorHead = IsharmlaRules.MirrorDragon(Direction, MirrorHead);
                Start = predicted + HeadSocket(IsharmlaRules.DragonMuzzleOffset);
                if (!fanUsesSouls) IsharmlaFanPulse.Spawn(this, Start, SweepDirection, final ? TideDamage.Blast : TideDamage.Shot);
                NPC.netUpdate = true;
            }
            if (SweepDirection.LengthSquared() > .5f)
            {
                // The warning locks the initial heading. Live beams then follow the moving mouth
                // and turn very gently rather than sweeping or leaving the head behind.
                if (!fanUsesSouls && clock > FanBurstFire && IsharmlaFanPulse.IsLive(clock))
                    SweepDirection = SweepDirection.ToRotation().AngleTowards(
                        (player.Center - Muzzle).SafeNormalize(SweepDirection).ToRotation(), .0028f).ToRotationVector2();
                Direction = SweepDirection;
                if (Authority && !fanUsesSouls && IsharmlaFanPulse.IsLive(clock) && (clock - FanBurstFire) % 15 == 0)
                    NPC.netUpdate = true;
            }
            if (fanUsesSouls && Authority && IsSoulSalvo(clock - FanBurstFire))
                EmitSoulSalvo(boss, (clock - FanBurstFire) / SoulSalvoInterval, final);
            if (clock == FanBurstFire)
            {
                IsharmlaPresentation.Cue(4, Muzzle);
                IsharmlaPresentation.Impact(Muzzle, 2.3f);
            }
        }
        else
        {
            // Recover along the existing heading before joining the next movement.
            Vector2 destination = NPC.Center + Direction * 790f + new Vector2(0, -285f);
            Navigate(destination, 22f, .038f);
        }

        if (!Main.dedServ && clock < FanBurstFire)
            GatherFanEnergy(gather, clock);
    }

    internal void DrawEarlyFanGuide()
    {
        if (fanUsesSouls)
        {
            if (LocalTimer is < FanBurstAim or >= FanBurstFire) return;
            float power = IsharmlaRules.Smooth((LocalTimer - FanBurstAim) / (float)(FanBurstFire - FanBurstAim));
            Vector2 axis = SweepDirection.SafeNormalize(Direction);
            // Swirling silhouettes advertise the continuous spirit stream without
            // promising five straight damage lanes that this version won't use.
            for (int i = 0; i < 9; i++)
            {
                float phase = LocalTimer * .072f + i * 2.39996f;
                Vector2 atMouth = Muzzle + axis * (14f + i * (6f + power * 8f)) +
                    axis.RotatedBy(MathHelper.PiOver2) * (MathF.Sin(phase) * (11f + 42f * power));
                IsharmlaVisuals.Orb(atMouth, new Vector2(15f + power * 17f, 7f + i % 4),
                    new Color(120, 214, 255) * (.48f * power));
            }
            return;
        }
        if (LocalTimer >= FanBurstLock) return; // the matching locked projectile renders from here
        Vector2 at = PredictFanCenter(NPC.Center, NPC.velocity, FanBurstFire - FanBurstLock)
            + HeadSocket(IsharmlaRules.DragonMuzzleOffset);
        IsharmlaFanPulse.DrawPulse(LocalTimer, at, Direction);
    }

    private void EmitSoulSalvo(Isharmla boss, int wave, bool final)
    {
        Vector2 axis = boss.Stage == TideStage.Finale ? Direction : SweepDirection.SafeNormalize(Direction);
        Vector2 side = axis.RotatedBy(MathHelper.PiOver2);
        for (int i = 0; i < SoulsPerSalvo; i++)
        {
            float random = MathF.Sin((Serial + 7) * 11.27f + wave * 34.11f + i * 73.41f) * 11.13f;
            float fraction = random - MathF.Floor(random);
            float lateral = (i - (SoulsPerSalvo - 1) * .5f) * 11f + (fraction - .5f) * 15f;
            float skew = MathHelper.Lerp(-.64f, .64f, (i + fraction) / (SoulsPerSalvo - 1f + 1f));
            Vector2 heading = axis.RotatedBy(skew + MathF.Sin(wave * 1.4f) * .079f);
            IsharmlaBlueSouls.Emit(boss, Muzzle + side * lateral + axis * 14f, heading, final ? TideDamage.Shot : TideDamage.Volley);
        }
    }

    internal static float FanBankTurn(float body, float requested, float distance, int clock, int preferredSide,
        ref float bankVelocity, ref int rearTurnSign)
    {
        float difference = MathHelper.WrapAngle(requested - body);
        float error = MathF.Abs(difference);
        if (error > 2.60f && rearTurnSign == 0)
            rearTurnSign = MathF.Abs(bankVelocity) > .002f ? Math.Sign(bankVelocity)
                : error > 3.05f ? (preferredSide < 0 ? -1 : 1) : Math.Sign(difference);
        if (error < 1.48f) rearTurnSign = 0;
        float turnLoad = IsharmlaRules.Smooth((error - .50f) / 1.12f);
        float range = IsharmlaRules.Smooth((distance - 95f) / 520f);
        float settle = IsharmlaRules.Smooth((FanBurstLock - clock) / 42f);
        float target = (rearTurnSign != 0 ? rearTurnSign : Math.Sign(difference)) * turnLoad
            * MathHelper.Lerp(.003f, .025f, range) * settle;
        bankVelocity = MathHelper.Lerp(bankVelocity, target, .10f);
        return body + bankVelocity;
    }

    internal const float FanNeckLimit = .94f;
    internal static float FanTurn(float angle, float anchor, float requested, float distance, int clock, ref float angularVelocity)
    {
        float limit = MathHelper.Lerp(.0036f, .017f, IsharmlaRules.Smooth((distance - 140f) / 680f));
        limit *= MathHelper.Lerp(.45f, 1f, IsharmlaRules.Smooth((FanBurstLock - clock) / 60f));
        float relative = MathHelper.WrapAngle(requested - anchor);
        // Let the body commit to a bank first when the target is behind; the neck
        // then joins it smoothly, without changing sides across the +/-Pi seam.
        float desiredAngle = anchor + Math.Clamp(relative, -FanNeckLimit, FanNeckLimit);
        float engage = 1f - IsharmlaRules.Smooth((MathF.Abs(relative) - 2.35f) / .45f);
        float desired = Math.Clamp(MathHelper.WrapAngle(desiredAngle - angle) * .085f, -limit, limit) * engage;
        angularVelocity = MathHelper.Lerp(angularVelocity, desired, .11f);
        return anchor + Math.Clamp(MathHelper.WrapAngle(angle - anchor) + angularVelocity, -FanNeckLimit, FanNeckLimit);
    }


    internal static Vector2 PredictFanCenter(Vector2 center, Vector2 velocity, int frames)
    {
        for (int i = 0; i < frames; i++)
        {
            velocity = LimitToWorld(center, velocity);
            center += velocity;
        }
        return center;
    }

    internal static float FanAimAngle(Vector2 center, Vector2 target, float fallback, bool mirrored = false)
    {
        Vector2 relative = target - center;
        float distance = relative.Length();
        if (distance < 1f) return fallback;
        // In the rotated mouth coordinates, the target must share the scaled muzzle's lateral offset.
        // Inside the harmless muzzle pocket keep the rotation well-behaved.
        float sideCorrection = MathF.Asin(IsharmlaRules.DragonMuzzleOffset.Y / Math.Max(IsharmlaRules.DragonMuzzleOffset.X, distance));
        return relative.ToRotation() - (mirrored ? -sideCorrection : sideCorrection);
    }

    private void GatherFanEnergy(float power, int clock)
    {
        if (clock < FanBurstAim || (clock & 1) != 0) return;
        int count = 3 + (int)(power * 8f);
        Vector2 mouth = Muzzle;
        for (int i = 0; i < count; i++)
        {
            float a = Main.rand.NextFloat(MathHelper.TwoPi);
            Vector2 radial = a.ToRotationVector2();
            float radius = Main.rand.NextFloat(76f, 220f) * (.66f + power * .58f);
            Vector2 offset = new Vector2(radial.X, radial.Y * .69f) * radius;
            Vector2 inward = -offset / Main.rand.NextFloat(16f, 24f);
            Color lit = i % 4 == 0 ? IsharmlaVisuals.ShotIce : i % 4 == 1 ? IsharmlaVisuals.Gold : IsharmlaVisuals.ShotBlue;
            TidalParticles.Emit(i % 3 == 0 ? TideParticle.Prism : TideParticle.Lumen, mouth + offset,
                inward, new Vector2(5f + power * 10f, 4f + power * 8f), lit, 18, inward.ToRotation());
        }
    }
}
