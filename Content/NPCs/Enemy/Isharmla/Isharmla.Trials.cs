using System;
using Microsoft.Xna.Framework;
using Terraria;
namespace ArknightsMod.Content.NPCs.Enemy.Isharmla;

public sealed partial class Isharmla
{
    internal void ClearShotsForTell()
    {
        if (!Authority) return;
        // Soul salvos finish their flight across the screen when the head
        // starts a new tell. Stage and encounter cleanup still own them.
        foreach (Projectile shot in Main.ActiveProjectiles)
        {
            if (shot.ModProjectile is IsharmlaBlueSouls) continue;
            if ((shot.ModProjectile is IsharmlaHazard hazard && hazard.OwnerIndex == NPC.whoAmI
                && hazard.Encounter == Encounter) || OwnsBorrowedAttack(shot) || OwnsDragonPresentationShot(shot))
                shot.Kill();
        }
        foreach (NPC npc in Main.ActiveNPCs)
            if (npc.ModNPC is IsharmlaDrifter drift && drift.OwnerIndex == NPC.whoAmI
                && drift.Encounter == Encounter)
                IsharmlaWorld.Deactivate(npc);
    }

    internal bool OwnsDragonPresentationShot(Projectile shot) => shot.ModProjectile switch
    {
        IsharmlaShadow shadow => shadow.OwnedBy(this),
        IsharmlaFanPulse pulse => pulse.OwnedBy(this),
        IsharmlaBoomerang rotor => rotor.OwnedBy(this),
        IsharmlaFinalBreathRay => Dragon is { } dragon && (int)shot.ai[0] == dragon.NPC.whoAmI &&
            (int)shot.ai[1] == dragon.Serial,
        _ => false
    };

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
                fierce ? TideDamage.Volley : TideDamage.Spray, delay, width: 84, duration: duration, style: IsharmlaHazard.VoiceCurtainStyle);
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
            fierce ? TideDamage.Shot : TideDamage.Volley, 34, duration: 98, style: player.whoAmI);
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
                            fierce ? TideDamage.Shot : TideDamage.Volley, 30, width: 70, duration: 175);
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
