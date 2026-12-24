using System;
using Microsoft.Xna.Framework;
using Terraria;

namespace ArknightsMod.Content.NPCs.Enemy.Isharmla;

public sealed partial class IsharmlaDragon
{
    internal const int CloakDuration = 446;
    private const int CloakLock = 51, CloakLaunch = 89, CloakBrake = 124, CloakRelease = 146, CloakWaves = 24;
    private const int MaximumRotors = CloakWaves, RotorSectionCooldown = 13, RotorSectionCap = 5;
    private int cloakRotorSerial = -1, cloakRotorTotal;
    private readonly int[] cloakSectionLast = new int[IsharmlaRules.DragonSegments];
    private readonly int[] cloakSectionUses = new int[IsharmlaRules.DragonSegments];
    private readonly Vector2[] cloakRotorStops = new Vector2[MaximumRotors];
    private readonly int[] cloakRotorTimes = new int[MaximumRotors];

    internal float CloakVisibility => Pattern != 8 || Dying > 0 || Boss is not { Transition: 0 }
        ? 1f : 1f - .85f * IsharmlaRules.Smooth((LocalTimer - 16) / 62f)
                      * (1f - IsharmlaRules.Smooth((LocalTimer - 130) / 53f));

    internal float CloakSegmentCharge(int order)
    {
        if (Pattern != 8 || order % 2 != 0 || LocalTimer < 92 || LocalTimer > 186) return 0;
        // A moving crest passes from the shoulders down the body, separate from damage.
        float sweep = (LocalTimer - 89) * .21f;
        return IsharmlaRules.Envelope(LocalTimer, 92, 187, 18) *
            Math.Max(.15f, 1 - Math.Abs(order - sweep) / 4f);
    }

    private void CloakAssault(Isharmla boss, Player player, bool final)
    {
        int t = LocalTimer;
        ContactActive = false;
        NPC.damage = 0;
        if (Authority && cloakRotorSerial != Serial)
        {
            cloakRotorSerial = Serial;
            cloakRotorTotal = 0;
            Array.Clear(cloakSectionUses);
        }

        if (t < CloakLock)
        {
            float ease = IsharmlaRules.Smooth(t / 75f);
            Vector2 station = Aim + new Vector2(AttackSide * MathHelper.Lerp(970, 270, ease),
                MathHelper.Lerp(-315, -60, ease));
            Navigate(station, MathHelper.Lerp(34, 26, ease), .047f);
        }
        else if (t < CloakBrake)
        {
            if (t == CloakLock && Authority)
            {
                Aim = IsharmlaRules.BoundedAim(player.Center + Vector2.Clamp(player.velocity * 10f, new(-190), new(190)));
                SweepDirection = OceanHeading((Aim - NPC.Center).SafeNormalize(Direction));
                LockChargeLane(CloakLaunch - CloakLock, 1.48f);
                NPC.netUpdate = true;
            }
            Vector2 heading = SweepDirection.SafeNormalize(NPC.velocity.SafeNormalize(Direction));
            if (t < CloakLaunch) NPC.velocity = IsharmlaMotion.WindUp(NPC.velocity, Direction, heading);
            else NPC.velocity = IsharmlaMotion.PowerPass(NPC.velocity, heading, t - CloakLaunch, final ? 42f : 38f);
        }
        else if (t < CloakRelease + (CloakWaves - 1) * (final ? 6 : 7))
        {
            // Slow before the first rotor leaves, then coast while the remaining scales shed.
            if (NPC.velocity.LengthSquared() > 9f)
                NPC.velocity = IsharmlaMotion.Brake(NPC.velocity, .083f, 1.85f);
        }
        else
            Navigate(IsharmlaRules.BoundedAim(player.Center) + new Vector2(-AttackSide * 910f, -415f), 25, .039f);

        if (!Main.dedServ)
        {
            if (t == 37) IsharmlaPresentation.Cue(5, NPC.Center);
            if (t == CloakRelease) IsharmlaPresentation.Cue(2, NPC.Center);
        }

        int release = t - CloakRelease;
        int cadence = final ? 6 : 7;
        if (!Authority || release < 0 || release % cadence != 0 || release / cadence >= CloakWaves) return;
        int number = release / cadence;
        int side = number % 2 == 0 ? 1 : -1;
        if (!ReleaseScaleRotor(boss, player, final, number, side, false))
            ReleaseScaleRotor(boss, player, final, number, -side, true);
    }

    private void DrawCloakPassGuide()
    {
        if (SweepDirection.LengthSquared() < .5f || LocalTimer < CloakLock || LocalTimer >= CloakLaunch) return;
        DrawDashGuide(Start, PassDirection, 2200f, 39f, LocalTimer - CloakLock, CloakLaunch - CloakLock);
    }

    private bool ReleaseScaleRotor(Isharmla boss, Player player, bool final, int number, int side, bool relaxed)
    {
        IsharmlaSegment chosen = null;
        float score = float.MaxValue;
        Vector2 chosenOrigin = Vector2.Zero, chosenStop = Vector2.Zero, chosenVelocity = Vector2.Zero;
        float maxX = Main.maxTilesX * 16 - 190f, maxY = Main.maxTilesY * 16 - 290f;
        int hand = number % 2 == 0 ? -1 : 1;
        foreach (NPC npc in Main.ActiveNPCs)
        {
            if (npc.ModNPC is not IsharmlaSegment part || part.HeadIndex != NPC.whoAmI ||
                part.Encounter != Encounter || (uint)part.Order >= IsharmlaRules.DragonSegments)
                continue;
            int order = part.Order;
            if (cloakSectionUses[order] >= RotorSectionCap + (relaxed ? 1 : 0) ||
                cloakSectionUses[order] > 0 && LocalTimer - cloakSectionLast[order] < (relaxed ? 7 : RotorSectionCooldown))
                continue;
            Vector2 point = part.NPC.Center;
            if (point.X < 190 || point.Y < 240 || point.X > maxX || point.Y > maxY) continue;
            float distance = Vector2.Distance(player.Center, point);
            if (distance < (relaxed ? 300 : 400) || distance > (relaxed ? 1760 : 1200)) continue;
            Vector2 axis = Spine.Sample(IsharmlaRules.SegmentDistance(order)).Forward.SafeNormalize(Direction);
            Vector2 normal = axis.RotatedBy(MathHelper.PiOver2);
            if (normal.Y * side < 0) normal = -normal;
            Vector2 origin = point + normal * 22f;
            if (origin.X < 180 || origin.Y < 232 || origin.X > maxX || origin.Y > maxY) continue;

            float drift = side * (.28f + 1.28f * Math.Abs(MathF.Sin(number * 2.4f + order * .63f)));
            Vector2 axisToStop = (player.Center - origin).SafeNormalize(normal).RotatedBy(drift);
            Vector2 stop = origin + axisToStop * IsharmlaBoomerang.Travel;
            if (stop.X < 180 || stop.Y < 220 || stop.X > maxX || stop.Y > maxY ||
                Vector2.DistanceSquared(stop, player.Center) < 220f * 220f) continue;
            Vector2 velocity = IsharmlaBoomerang.LaunchTo(origin, stop, hand);
            bool crowded = false;
            float spacing = relaxed ? 39f : 56f;
            for (int j = cloakRotorTotal - 1; j >= 0 && LocalTimer - cloakRotorTimes[j] < 30; j--)
            {
                if (Vector2.DistanceSquared(cloakRotorStops[j], stop) >= spacing * spacing) continue;
                crowded = true;
                break;
            }
            if (crowded) continue;

            float cost = Math.Abs(distance - (side < 0 ? 710 : 895))
                + 17f * Math.Abs(order - (number % 18)) + cloakSectionUses[order] * 88f;
            if (cost >= score) continue;
            chosen = part;
            score = cost;
            chosenOrigin = origin;
            chosenStop = stop;
            chosenVelocity = velocity;
        }
        if (chosen == null || !IsharmlaBoomerang.Spawn(this, boss, chosenOrigin, chosenVelocity, hand, number / 10, number % 10, final ? TideDamage.Shot : TideDamage.Volley))
            return false;
        cloakSectionLast[chosen.Order] = LocalTimer;
        cloakSectionUses[chosen.Order]++;
        cloakRotorStops[cloakRotorTotal] = chosenStop;
        cloakRotorTimes[cloakRotorTotal] = LocalTimer;
        cloakRotorTotal++;
        return true;
    }
}