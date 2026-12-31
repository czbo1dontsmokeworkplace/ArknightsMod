using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.NPCs.Enemy.Isharmla;

public sealed partial class Isharmla
{
    // The finale emits whole curtains in one AI update. Recount once per
    // volley and charge only successful spawns against the remaining budget.
    private int finaleShotTick = -1, finaleShotCount;

    private int ActiveShotCount()
    {
        if (Stage == TideStage.Finale && finaleShotTick == Timer) return finaleShotCount;
        int count = 0;
        foreach (Projectile p in Main.ActiveProjectiles)
            if (p.ModProjectile is IsharmlaHazard h && h.OwnerIndex == NPC.whoAmI && h.Encounter == Encounter) count++;
        if (Stage == TideStage.Finale)
        {
            finaleShotTick = Timer;
            finaleShotCount = count;
        }
        return count;
    }

    internal IsharmlaHazard SpawnShot(TideShot kind, Vector2 position, Vector2 velocity, int damage = TideDamage.Spray, int delay = 24,
        float length = 900, float width = 36, int duration = 60, int style = 0, Vector2 target = default)
    {
        if (!Authority || Cleaning) return null;
        int budget = kind == TideShot.Harpoon && duration == IsharmlaBoomerang.ShardDuration
            ? Math.Max(IsharmlaRules.HazardBudget, 560) : IsharmlaRules.HazardBudget;
        if (ActiveShotCount() >= budget) return null;
        bool line = IsharmlaRules.IsLineShot(kind);
        // Signature attacks must not disappear because of a historical projectile ratio.
        if (kind == TideShot.Breath)
            foreach (Projectile p in Main.ActiveProjectiles)
                if (p.ModProjectile is IsharmlaHazard h && h.OwnerIndex == NPC.whoAmI && h.Encounter == Encounter && h.Kind == TideShot.Breath) return null;
        int i = Projectile.NewProjectile(NPC.GetSource_FromAI(), position, velocity, ModContent.ProjectileType<IsharmlaHazard>(), damage, 0, Main.myPlayer);
        if (i >= Main.maxProjectiles) return null;
        if (Stage == TideStage.Finale) finaleShotCount++;
        SpawnedShots++; if (line) SpawnedLines++;
        var shot = (IsharmlaHazard)Main.projectile[i].ModProjectile;
        shot.Bind(this, kind, velocity, delay, length, width, duration);
        shot.Style = style; shot.Target = target; Main.projectile[i].netUpdate = true;
        return shot;
    }
    internal void Fan(Vector2 origin, Vector2 aim, int count, float spread, float speed, bool seekers = false)
        => Score(origin, (aim - origin).SafeNormalize(Vector2.UnitY), count, spread, speed, seekers ? 1 : 0);
    internal void Chord(Vector2 origin, Vector2 aim, int count, float spread, float speed, bool charm = false)
        => Score(origin, (aim - origin).SafeNormalize(Vector2.UnitY), count, spread, speed, charm ? 1 : 0);
    internal void Score(Vector2 origin, Vector2 direction, int count, float spread, float speed, int style = 0, int delay = 12)
    {
        if (!Authority) return;
        for (int i = 0; i < count; i++)
        {
            float angle = count == 1 ? 0 : MathHelper.Lerp(-spread * .5f, spread * .5f, i / (float)(count - 1));
            TideShot shot = style == 1 && i == count / 2 ? TideShot.TideRay : TideShot.Harpoon;
            SpawnShot(shot, origin, direction.RotatedBy(angle) * speed, TideDamage.Volley, Math.Max(18, delay), duration: 180, style: style);
        }
    }
    internal void SingVolley(Vector2 origin, Vector2 axis, int count, float spread, float speed, int delay)
    {
        if (!Authority) return;
        for (int i = 0; i < count; i++)
        {
            float angle = count == 1 ? 0 : MathHelper.Lerp(-spread * .5f, spread * .5f, i / (float)(count - 1));
            SpawnShot(TideShot.Canticle, origin, axis.RotatedBy(angle) * speed, TideDamage.Volley, Math.Max(18, delay), duration: 150);
        }
    }
    internal void BubbleRing(Vector2 origin, int count, float speed, float rotation)
    {
        for (int i = 0; i < count; i++)
            SpawnShot(TideShot.FoamArc, origin, (rotation + i * MathHelper.TwoPi / count).ToRotationVector2() * speed,
                TideDamage.Spray, 22, duration: 190, style: i % 2);
    }
    private int SeabornCount()
    {
        int count = 0;
        foreach (NPC n in Main.ActiveNPCs)
            if (n.ModNPC is IsharmlaSeaborn s && s is not IsharmlaReefBrood &&
                s.OwnerIndex == NPC.whoAmI && s.Encounter == Encounter) count++;
        return count;
    }

    internal void SpawnSeaborn(int kind, Vector2 origin, Vector2 velocity)
    {
        if (!Authority || SeabornCount() >= 12) return;
        int type = kind switch
        {
            0 => ModContent.NPCType<IsharmlaReefDiver>(),
            1 => ModContent.NPCType<IsharmlaReefTurret>(),
            _ => ModContent.NPCType<IsharmlaSeaborn>()
        };
        int slot = Terraria.NPC.NewNPC(NPC.GetSource_FromAI(), (int)origin.X, (int)origin.Y, type);
        if (slot >= Main.maxNPCs) return;
        ((IsharmlaSeaborn)Main.npc[slot].ModNPC).Bind(this, kind, origin, velocity); Main.npc[slot].netUpdate = true;
    }
    private void BeginPhrase(Player p, int cycle)
    {
        if (!Authority || PhraseSerial == cycle) return;
        PhraseSerial = cycle;
        // Start with the established procession, then show a new solo dodge before the phase can end.
        int phrase = cycle % IsharmlaAbyss.HumanPhrases;
        NPC.ai[2] = phrase switch { 1 => 4, 2 => 1, 3 => 5, 4 => 2, 5 => 3, 6 => 6, 7 => 7, _ => 0 };
        if (Attack >= 4) ClearShotsForTell();
        PhraseAnchor = Aim = IsharmlaRules.BoundedAim(p.Center + p.velocity * 12);
        PhraseSide = NPC.Center.X > p.Center.X ? 1 : -1;
        DashDirection = Vector2.Zero; NPC.netUpdate = true;
    }
    private void CastSpells(Player p, bool fierce)
    {
        int duration = IsharmlaRules.HumanPhraseLength(fierce);
        Cast = Math.Max(0, Timer) % duration;
        BeginPhrase(p, Math.Max(0, Timer) / duration);
        Gesture = IsharmlaRules.Envelope(Cast, 24, fierce ? 260 : 330);
        // Each solo beat keeps its own dodge pattern: curtains, pincer, or fixed water pockets.
        if (Attack is 0 or 3)
            RunTrialScore(p, Cast, Attack, fierce, PhraseAnchor, NPC.Center);
        else if (Attack == 1)
            LayStillwater(Cast, fierce);
        switch (Attack)
        {
            case 0: ProcessionalSong(p, fierce); break;
            case 1: EchoChoir(p, fierce); break;
            case 2: ShadowPincer(p, fierce); break;
            case 3: ConductTide(p, fierce); break;
            case 4: ResonantSteps(p, fierce); break;
            case 5: TurnoverAria(p, fierce); break;
            case 6: UnholyScore(p, fierce); break;
            case 7: BottleScore(p, fierce); break;
        }
        SmoothSoloPosture(p);
    }

    private Vector2 Intercept(Player p, float lead = 14)
        => IsharmlaRules.BoundedAim(p.Center + Vector2.Clamp(p.velocity * lead, new Vector2(-340), new Vector2(340)));
    private void ProcessionalSong(Player p,bool fierce)
    {
        float phase=Cast/(float)IsharmlaRules.HumanPhraseLength(fierce);
        Hover(Intercept(p,8)+new Vector2(PhraseSide*(620-phase*1000),-260+MathF.Sin(phase*MathHelper.TwoPi)*180),.16f,fierce?29:25);
        if(Cast==24)IsharmlaPresentation.Cue(0,NPC.Center);
    }
    private void EchoChoir(Player p,bool fierce)
    {
        float angle=Cast*.018f*PhraseSide;
        Hover(Intercept(p,7)+new Vector2(MathF.Cos(angle)*660,MathF.Sin(angle)*290-200),.15f,28);
        if(Cast is 48 or 172)IsharmlaPresentation.Cue(1,NPC.Center);
    }
    private void ConductTide(Player p,bool fierce)
    {
        Hover(Intercept(p,8)+new Vector2(MathF.Sin(Cast*.023f)*620,-420),.15f,27);
        if(Cast is 54 or 210)IsharmlaPresentation.Cue(1,NPC.Center);
    }
    private void CastTogether(Player p, IsharmlaDragon dragon)
    {
        int t = dragon.LocalTimer;
        Cast = t; NPC.ai[2] = dragon.Pattern;
        Gesture = 0;
        if (dragon.Pattern is 6 or 8 or (int)TideMotion.BreachDash || dragon.PortalVisibility < .7f) return;
        if (dragon.FanPattern) { Gesture = IsharmlaRules.Envelope(t, 75, 176, 29); return; }
        if (dragon.Pattern >= (int)TideMotion.ReefTurn)
        {
            ConductAbyssalScore(dragon, t);
            return;
        }
        if (dragon.Pattern == (int)TideMotion.Tempest)
        {
            Gesture = Math.Max(IsharmlaRules.Envelope(t, 22, 113, 19),
                IsharmlaRules.Envelope(t, 271, 407, 25));
            return;
        }
        if (dragon.Pattern == 1)
        {
            // The command, the answering echo and the dragon use one staged clock.
            Gesture = IsharmlaRules.Envelope(dragon.PassBeat, IsharmlaDragon.PassLock,
                IsharmlaDragon.PassLaunch + 11, 13);
            return; // No independent barrages over the warned lanes.
        }
        if (dragon.Pattern == 3 && dragon.PortalCrossed)
        {
            int exitAge = t - dragon.PortalExitTimer;
            Gesture = IsharmlaRules.Envelope(exitAge, 35, 112, 20);
            if (exitAge == 58) CastPortalAnswer(dragon);
        }
        else if (dragon.Pattern == 2)
        {
            // Sing the opening of the coil, then get out of the dragon's way for the breakaway rush.
            Gesture = IsharmlaRules.Envelope(t, 32, 93, 18);
            if (t == 57)
            {
                Vector2 at = dragon.Aim - new Vector2(0, 440);
                SingVolley(at, Vector2.UnitY, 5, .72f, 7f, 32);
                IsharmlaPresentation.Cue(1, NPC.Center);
            }
        }
        else if (dragon.Pattern == 5)
        {
            // The breath is the primary danger; the rider visibly channels, without firing over it.
            Gesture = IsharmlaRules.Envelope(t, 42, 214, 40);
        }
    }

    internal void PrepareMountedPass(IsharmlaDragon dragon)
    {
        if (!Mounted || Transition != 0 || !Authority) return;
        Vector2 axis = dragon.PassDirection;
        Vector2 closedSide = -dragon.PassOpenSide(axis);
        Vector2 from = IsharmlaRules.BoundedAim(dragon.NPC.Center + axis * 1190 + closedSide * 215);
        Vector2 to = IsharmlaRules.BoundedAim(dragon.NPC.Center - axis * 220 + closedSide * 215);
        if (Vector2.Dot(from - to, axis) > 520)
            IsharmlaShadow.Spawn(this, from, to, 32, Stage == TideStage.LastTide ? TideDamage.Volley : TideDamage.Spray);
    }

    private void CastPortalAnswer(IsharmlaDragon dragon)
    {
        if (!Authority) return;
        Vector2 axis = dragon.PortalOutgoing.SafeNormalize(Vector2.UnitX);
        Vector2 open = dragon.PassOpenSide(axis);
        // Parallel exits on the closed side: the opposite side remains a readable route out.
        Vector2 leading = dragon.PortalExit + axis * 720;
        for (int i = 0; i < 3; i++)
        {
            Vector2 exit = IsharmlaRules.BoundedAim(leading - open * (245 + i * 165));
            Vector2 entrance = IsharmlaRules.BoundedAim(dragon.PortalExit - open * (150 + i * 110) - axis * 180);
            if (i < 2 && Vector2.DistanceSquared(entrance, exit) >= 480 * 480)
                SpawnShot(TideShot.PortalLance, entrance, axis * 13, TideDamage.Volley, delay: 52 + i * 7, duration: 98, target: exit);
            else if (i == 2)
                SpawnShot(TideShot.ChorusWave, exit, axis * 10, TideDamage.Volley, delay: 73, width: 82, duration: 112);
        }
    }

    private void RunFinale(Player p)
    {
        NPC.damage = 0;
        int endBeat = Timer - IsharmlaFinale.Coda;
        Cast = Timer;
        Gesture = IsharmlaRules.Envelope(Timer, 0, IsharmlaFinale.DragonExitAt, 60);
        if (Dragon is { } dragon && Timer < IsharmlaFinale.Dismount) Ride(dragon);
        else Hover(Aim + new Vector2(0, -180), .08f, 14);
        if (endBeat < 0)
        {
            if (Timer >= IsharmlaFinale.Opening) RunFinaleScore(p);
            return;
        }
        if (endBeat == 0 && Authority)
        {
            Aim = IsharmlaRules.BoundedAim(p.Center);
            NPC.netUpdate = true;
        }
        if (endBeat is 90 or 210 or 330)
        {
            float rotation = (endBeat - 210) * .0058f;
            for (int side = -1; side <= 1; side += 2)
                for (int lane = -4; lane <= 4; lane++)
                    if (Math.Abs(lane) > 1) SpawnShot(TideShot.Canticle,
                        Aim + new Vector2(side * 850, lane * 105).RotatedBy(rotation),
                        new Vector2(-side * 8, lane * .32f).RotatedBy(rotation), TideDamage.Spray, 60,
                        duration: 215, style: side > 0 ? 1 : 0);
            IsharmlaPresentation.Cue(1, NPC.Center);
        }
        if (Timer >= IsharmlaFinale.ClosingTrial && endBeat < 780) RunTrialScore(p, endBeat - 372, 1, true, Aim, NPC.Center);
        if (endBeat == 820 && Authority) Cleanup(false);
        if (endBeat == 860) IsharmlaPresentation.Cue(3, NPC.Center);
    }
}
