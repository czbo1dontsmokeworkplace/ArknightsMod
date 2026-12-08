using System;
using Microsoft.Xna.Framework;
using Terraria;
namespace ArknightsMod.Content.NPCs.Enemy.Isharmla;

public sealed partial class Isharmla
{
    internal void ClearShotsForTell()
    {
        if (!Authority) return;
        // Retire the previous attack, never unrelated effects or actors.
        foreach (Projectile shot in Main.ActiveProjectiles)
            if ((shot.ModProjectile is IsharmlaHazard hazard && hazard.OwnerIndex == NPC.whoAmI
                && hazard.Encounter == Encounter) || OwnsBorrowedAttack(shot))
                shot.Kill();
        foreach (NPC npc in Main.ActiveNPCs)
            if (npc.ModNPC is IsharmlaDrifter drift && drift.OwnerIndex == NPC.whoAmI
                && drift.Encounter == Encounter)
                IsharmlaWorld.Deactivate(npc);
    }

    internal bool OwnsBorrowedAttack(Projectile shot) => shot.ModProjectile is IsharmlaNetherBlade blade
        ? blade.OwnedBy(this)
        : shot.ModProjectile is IsharmlaDepthCells or IsharmlaBlueSouls or IsharmlaUnholyWave or IsharmlaTorpedoFish or IsharmlaRiptideBottle or IsharmlaRisingAbyss or IsharmlaWaterSlug &&
            (int)shot.ai[0] == NPC.whoAmI && (int)shot.ai[1] == Encounter;

    // Motion/trigger references: local Homeward Journey Trial_Forest phase 2
    // (sliding columns), Trial_Snow phase 2 (travelling safe channel), phase 3
    // (brake, suspend, relaunch), Trial_Hallow phase 1 (linked clusters).
    // No reference art, forced arena, survival-only health or collision is copied.
    private const float CurtainSpacing = 125f;
    private const float CurtainGap = 164f;

    private void LockedCurtain(Vector2 anchor, bool vertical, int travel, int row, bool fierce, TideShot shot, int remaining)
    {
        int lanes = vertical ? 7 : 6;
        anchor.X = MathHelper.Clamp(anchor.X, 1110, Main.maxTilesX * 16 - 1110);
        anchor.Y = MathHelper.Clamp(anchor.Y, 1030, Main.maxTilesY * 16 - 1030);
        Vector2 axis = (vertical ? Vector2.UnitY : Vector2.UnitX) * travel;
        Vector2 laneAxis = vertical ? Vector2.UnitX : Vector2.UnitY;
        float spacing = CurtainSpacing;
        // Entire phrase shares one hole. Stagger the teeth, never the hole itself.
        float latticeOffset = row % 2 == 0 ? 0 : spacing * .5f;
        float gap = vertical ? 0 : -96;
        float speed = vertical ? fierce ? 9.4f : 8f : fierce ? 12f : 10f;
        float lead = vertical ? 720 : 940;
        int delay = vertical ? 36 : 42;
        int duration = Math.Min(vertical ? 202 : 210, remaining - delay - 3);
        // Cross the arena and fade before the next phrase can introduce a new corridor.
        if (duration < lead / speed + 30) return;
        for (int i = -lanes; i <= lanes; i++)
        {
            float offset = i * spacing + latticeOffset;
            if (Math.Abs(offset - gap) < CurtainGap) continue;
            SpawnShot(shot, anchor - axis * lead + laneAxis * offset, axis * speed,
                fierce ? 114 : 97, delay, width: 84, duration: duration, style: IsharmlaHazard.VoiceCurtainStyle);
        }
    }

    internal void SendHomingRay(Vector2 at, Player player, bool fierce)
    {
        if (!Authority || !player.active || player.dead) return;
        foreach (Projectile p in Main.ActiveProjectiles)
            if (p.ModProjectile is IsharmlaHazard h && h.Kind == TideShot.HomingRay && h.Encounter == Encounter)
                return;
        Vector2 lead = IsharmlaRules.BoundedAim(player.Center + player.velocity * 5);
        if (Vector2.DistanceSquared(at, lead) < 360 * 360) return;
        SpawnShot(TideShot.HomingRay, at, (lead - at).SafeNormalize(Vector2.UnitY) * 7.4f,
            fierce ? 120 : 100, 34, duration: 98, style: player.whoAmI);
    }

    private void RunTrialScore(Player player, int time, int phrase, bool fierce, Vector2 anchor, Vector2 emitter)
    {
        if (!Authority || time < 48 || time > 340) return;
        int remaining = (Stage == TideStage.Finale ? 408 : IsharmlaRules.HumanPhraseLength(fierce)) - time;
        switch (phrase % 4)
        {
            case 0:
                if (time % 29 == 0)
                    LockedCurtain(anchor, true, 1, time / 29, fierce, TideShot.Canticle, remaining);
                if (time == 100 && Stage is TideStage.Cantor or TideStage.LastSong)
                    SendHomingRay(IsharmlaRules.BoundedAim(anchor + new Vector2(-PhraseSide * 800, -340)), player, fierce);
                break;
            case 1:
                if (time % 37 == 0)
                    LockedCurtain(anchor, true, -1, time / 37, fierce, TideShot.Canticle, remaining);
                if (time is 100 or 262)
                {
                    int side = time == 100 ? -1 : 1;
                    Vector2 at = IsharmlaRules.BoundedAim(anchor + new Vector2(side * 800, -340));
                    SendHomingRay(at, player, fierce);
                }
                break;
            case 2:
                // Normally occupied by the pincer. If used for a reprise, these crests
                // resume their original spokes instead of all snapping toward the player.
                if (time % 88 == 0)
                {
                    int count = fierce ? 12 : 9;
                    for (int i = 0; i < count; i++)
                        SpawnShot(TideShot.ChorusWave, emitter,
                            (i * MathHelper.TwoPi / count + time * .007f).ToRotationVector2() * 4.8f,
                            fierce ? 120 : 100, 30, width: 70, duration: 175);
                    IsharmlaPresentation.Cue(5, emitter);
                }
                break;
            case 3:
                if (time % 46 == 0)
                    LockedCurtain(anchor, false, time / 46 % 2 == 0 ? 1 : -1, time / 46, fierce, TideShot.ChorusWave, remaining);
                break;
        }
    }
}

public sealed partial class IsharmlaDragon
{
    internal const int FinalLaserNetLead = 180;
    internal static int LaserNetStart(bool final) => final ? 46 + FinalLaserNetLead : 52;
    internal static int LaserNetDuration(bool final) => final ? 480 + FinalLaserNetLead : 480;
    internal static Vector2 LaserNetHalfReach(bool final) => final ? new(2240f, 1860f) : new(1470f, 1160f);
    internal static float LaserWallVisibility(int timer) => LaserWallVisibilityByPhase(timer, false);
    internal static float LaserWallVisibilityByPhase(int timer, bool final) =>
        1f - .96f * IsharmlaRules.Envelope(timer, final ? 117 : 16, LaserNetDuration(final) - 1, 43);

    internal static bool LaserWallGap(int lane, int gap) => Math.Abs(lane - gap) <= 1;

    internal static int LaserNetWaveCount(bool final) => final ? 9 : 7;
    internal static int LaserNetLaneRadius(bool final) => final ? 12 : 7;
    internal static float LaserNetSpacing(bool final) => final ? 96f : 121f;
    internal static bool LaserNetCrossed(bool final, int wave) => final ? wave is not (0 or 4) : wave is 2 or 5;

    private void LaserWallAssault(Isharmla boss, Player player)
    {
        ContactActive = false; NPC.damage = 0; NPC.dontTakeDamage = true;
        bool final = boss.Stage == TideStage.LastTide;
        int start = LaserNetStart(final), step = final ? 43 : 52, waves = LaserNetWaveCount(final);
        Navigate(Aim + new Vector2(AttackSide * 1300, 850), 28, .038f);
        Charge = IsharmlaRules.Envelope(LocalTimer, final ? 117 : 1, start + 9, 20);
        if (final && LocalTimer == start - 94) IsharmlaPresentation.Cue(5, NPC.Center);
        if (final && LocalTimer == start && Authority)
        {
            // The prelude gives time to react, not a head start against an obsolete position.
            Aim = IsharmlaRules.BoundedAim(player.Center + Vector2.Clamp(player.velocity * 8f, new(-144), new(144)));
            NPC.netUpdate = true;
        }
        int tell = final ? 32 : 42, arm = tell + 6;
        int waveTime = LocalTimer - start;
        int impactTime = waveTime - arm;
        if (impactTime >= 0 && impactTime < waves * step && impactTime % step == 0)
        {
            IsharmlaPresentation.Cue(3, Aim);
            if (!Main.dedServ)
            {
                IsharmlaVisuals.Shake(final ? 7.4f : 4.3f);
                if (final) IsharmlaPresentation.Impact(Aim, 1.85f);
            }
        }
        if (final && !Main.dedServ && impactTime >= 6 && impactTime < waves * step &&
            impactTime % step == 6 && LaserNetCrossed(true, impactTime / step))
            IsharmlaVisuals.Shake(4.4f);
        if (!Authority || waveTime < 0 || waveTime >= waves * step || waveTime % step != 0) return;
        int wave = waveTime / step;
        bool vertical = wave % 2 == 0;
        Vector2 anchor = IsharmlaAbyss.ScoreCenter(Aim);
        int gapX = (wave % 3 - 1) * AttackSide, gapY = (1 - (wave + 1) % 3) * AttackSide;
        EmitGrid(vertical, vertical ? gapX : gapY, 0);
        // The crossed axes always share a rectangular shelter. The shorter final-phase
        // warning never removes the warning, or arms the second axis immediately.
        if (LaserNetCrossed(final, wave)) EmitGrid(!vertical, !vertical ? gapX : gapY, final ? 6 : 7);

        void EmitGrid(bool columns, int gap, int offsetTime)
        {
            int banks = LaserNetLaneRadius(final);
            for (int lane = -banks; lane <= banks; lane++)
            {
                if (LaserWallGap(lane, gap)) continue;
                float offset = lane * LaserNetSpacing(final);
                Vector2 reach = LaserNetHalfReach(final);
                Vector2 at = anchor + (columns ? new Vector2(offset, -reach.Y) : new Vector2(-reach.X, offset));
                Vector2 axis = columns ? Vector2.UnitY : Vector2.UnitX;
                Vector2 end = at + axis * (2f * (columns ? reach.Y : reach.X));
                at = Vector2.Max(at, new Vector2(32));
                end = Vector2.Min(end, new Vector2(Main.maxTilesX * 16f - 32f, Main.maxTilesY * 16f - 32f));
                if (columns && Math.Abs(at.X - end.X) > 1f || !columns && Math.Abs(at.Y - end.Y) > 1f) continue;
                float length = Vector2.Dot(end - at, axis);
                if (length < 160f) continue;
                boss.SpawnShot(TideShot.Lattice, at, axis, final ? 158 : 145, tell + offsetTime,
                    length, final ? 29 : 25, final ? 37 : 35, style: wave);
                // Dim silhouettes on the outer lane: readable motion, no hit volume.
                for (int i = 0; i < (offsetTime == 0 ? 3 : 1); i++)
                    if (90 + i * 245 < length)
                        boss.SpawnShot(TideShot.Harpoon, at + axis * (90 + i * 245), axis * (7 + i * 1.9f),
                            0, 29 + i * 7 + offsetTime, duration: IsharmlaHazard.LaserNetFillerLife, style: i);
            }
        }
        IsharmlaPresentation.Cue(5, anchor);
    }
}
