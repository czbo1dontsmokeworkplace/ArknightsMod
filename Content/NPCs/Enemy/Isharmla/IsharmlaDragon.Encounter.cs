using System;
using Microsoft.Xna.Framework;
using Terraria;

namespace ArknightsMod.Content.NPCs.Enemy.Isharmla;

public sealed partial class IsharmlaDragon
{
    private void EncounterAI()
    {
        Isharmla boss = Boss;
        if (boss == null) { if (Authority) IsharmlaWorld.Deactivate(NPC); return; }
        UpdateSpine(); NPC.target = boss.NPC.target; NPC.timeLeft = 1800;
        // Last-resort containment; regular swimming and charges bend away before reaching this boundary.
        float worldRight = Main.maxTilesX * 16 - 160;
        if (NPC.Center.X < 160 || NPC.Center.X > worldRight)
        {
            NPC.Center = new Vector2(MathHelper.Clamp(NPC.Center.X, 160, worldRight), NPC.Center.Y);
            NPC.velocity.X = 0;
        }
        if ((uint)NPC.target >= Main.maxPlayers || !Isharmla.IsCombatTarget(Main.player[NPC.target]))
        {
            ContactActive = false; NPC.damage = 0; NPC.velocity *= .94f;
            return;
        }
        Player p = Main.player[NPC.target];
        if (PortalOpen && PortalCrossed && Spine.Travel - PortalCrossTravel > IsharmlaRules.SegmentDistance(IsharmlaRules.TailTipIndex) + IsharmlaRules.GateClearance)
        { PortalOpen = false; if (Authority) NPC.netUpdate = true; }
        if (previousStage != boss.Stage)
        {
            previousStage = boss.Stage; LocalTimer = 0; ContactActive = false;
            if (!PortalCrossed) PortalOpen = false;
            if (boss.Stage == TideStage.Finale)
            {
                PortalOpen = PortalCrossed = false;
                Pattern = (int)TideMotion.AtomicBreath;
                Aim = boss.Aim;
                AttackSide = NPC.Center.X > Aim.X ? 1 : -1;
                if (Authority) { Serial++; NPC.netUpdate = true; }
            }
            if (Authority && boss.Stage is TideStage.Leviathan or TideStage.LastTide) SelectPattern(boss.Stage == TideStage.LastTide, true);
        }
        if (boss.CovenantNetActive)
        {
            ContactActive = false;
            NPC.damage = 0;
            NPC.dontTakeDamage = true;
            NPC.velocity = Vector2.Zero;
            PortalOpen = false;
            Charge = 0;
            return;
        }
        if (Dying > 0 || boss.Stage == TideStage.Finale)
        { FinaleMovement(boss); return; }
        int floor = IsharmlaRules.DragonFloor(NPC.lifeMax, boss.Stage);
        NPC.life = Math.Max(Math.Max(1, floor), NPC.life);
        NPC.dontTakeDamage = boss.Transition > 0 || !IsharmlaRules.DragonVulnerable(boss.Stage) ||
            floor > 0 && NPC.life <= floor || Visibility < .65f;
        ContactActive = false; Charge = 0;
        if (boss.Stage == TideStage.LastTide && NPC.life <= 1)
        {
            NPC.dontTakeDamage = true;
            if (Authority) CheckDead();
            return;
        }
        if (boss.Transition > 0)
        {
            NPC.damage = 0; NPC.velocity *= .96f;
            if (boss.Stage == TideStage.Leviathan)
            { Navigate(boss.Portal + new Vector2(MathF.Sin(boss.Transition * .025f) * 450, 580), 16, .055f); }
            else Navigate(boss.Aim + new Vector2(AttackSide * 850, -430), 17, .05f);
            ContainMovement(); Face(); return;
        }
        if (boss.Stage == TideStage.LastSong)
        {
            LocalTimer++;
            Navigate(p.Center + new Vector2(MathF.Sin(LocalTimer * .004f) * 1200, 500), 16, .027f);
            ContainMovement(); Face(); NPC.damage = 0; Jaw = MathHelper.Lerp(Jaw, 0, .08f); return;
        }
        LocalTimer++;
        bool final = boss.Stage == TideStage.LastTide;
        int duration = IsharmlaRules.MotionLength(Pattern, final);
        // Finish a live portal traversal before selecting a new movement.
        bool busyPortal = Pattern == 3 && PortalOpen && (!PortalCrossed || Spine.Travel - PortalCrossTravel < IsharmlaRules.SegmentDistance(IsharmlaRules.TailTipIndex) + IsharmlaRules.GateClearance);
        if (LocalTimer >= duration && !busyPortal && Authority) SelectPattern(final);
        if (busyPortal && LocalTimer > 840 && Authority)
        { PortalOpen = false; SelectPattern(final); }
        if (IsPureBarrage(final))
            BarrageFrame(LocalTimer, IsharmlaRules.MotionLength(Pattern, final));
        switch ((TideMotion)Pattern)
        {
            case TideMotion.Breach:
                if (final) TidalPass(boss, p, true, false);
                else SurfaceDuet(boss, p);
                break;
            case TideMotion.Broadside: TidalPass(boss, p, final, false); break;
            case TideMotion.Spiral: CoilAssault(boss, p, final); break;
            case TideMotion.Gate: GateAssault(boss, p, final); break;
            case TideMotion.Undertow: TidalPass(boss, p, final, true); break;
            case TideMotion.AtomicBreath: FinalBreathAssault(boss, p); break;
            case TideMotion.BreachDash: BreachDash(boss); break;
            case TideMotion.TideScissors or >= TideMotion.Ripples and <= TideMotion.Crown: OceanAssault(boss, p, final); break;
            case TideMotion.Tempest: TempestAssault(boss, p, final); break;
            case TideMotion.CloakedBarrage: CloakAssault(boss, p, final); break;
            case TideMotion.FanBurst or TideMotion.SoulFanBurst: FanBurstAssault(boss, p, final); break;
            case TideMotion.NetherCurrent or TideMotion.PelagicHunt or TideMotion.AbyssalRise: BorrowedAssault(boss, p, final); break;
            case TideMotion.ReefTurn or TideMotion.RiftRelay or TideMotion.Counterflow or TideMotion.PearlCarillon:
                AbyssalAssault(boss, final); break;
        }
        if (barrage || CoilVolley) AddDragonPressure(boss, p, final);
        // Both endpoints and the apex are already inside the world. Braking
        // early here would pull the landing off the published arc near shore.
        if (Pattern != (int)TideMotion.BreachDash || LocalTimer < DashLaunch || LocalTimer >= DashLanding)
            ContainMovement();
        if (ContactActive && Pattern is >= 0 and <= 4)
        {
            // World-edge braking can change velocity after a charge locks. Never leave
            // collision active if next movement departs from the announced path.
            Vector2 axis = Pattern == 3 ? PortalOutgoing : PassDirection;
            Vector2 laneStart = Pattern == 3 ? PortalExit : Start;
            Vector2 next = NPC.Center + NPC.velocity - laneStart;
            Vector2 heading = NPC.velocity.SafeNormalize(axis);
            float along = Vector2.Dot(next, axis);
            float widthError = Math.Abs(next.X * axis.Y - next.Y * axis.X);
            float advertisedLength = Pattern == 2 ? 2550 : Pattern == 3 ? 2350 : 2200;
            ContactActive = widthError < CourseDrift && along >= 0 && along <= advertisedLength
                && Vector2.Dot(heading, axis) > .96f;
        }
        Face(); WaterEvents(boss);
        if (!PassPattern) PassPressure(p);
        if (!Main.dedServ)
        {
            IsharmlaPresentation.DragonParticles(this);
        }
        if (Authority && LocalTimer % 60 == 0) NPC.netUpdate = true;
    }

    private void SelectPattern(bool final, bool reset = false)
    {
        if (reset) { bagPosition = patternBag.Length; motionSequence = 0; }
        int count = final ? patternBag.Length : patternBag.Length - 1;
        if (bagPosition >= count || bagSize != count)
        {
            for (int i = 0; i < count; i++) patternBag[i] = !final && i >= 5 ? i + 1 : i;
            for (int i = count - 1; i > 0; i--)
            { int j = Main.rand.Next(i + 1); (patternBag[i], patternBag[j]) = (patternBag[j], patternBag[i]); }
            if (patternBag[0] == previousPattern) (patternBag[0], patternBag[1]) = (patternBag[1], patternBag[0]);
            bagPosition = 0; bagSize = count;
        }
        // Put the prescribed opener into the bag rather than skipping its randomly selected entry.
        if (reset)
        {
            int opener = final ? 5 : Boss.Stage == TideStage.Leviathan ? 0 : 1;
            int followUp = final ? (int)TideMotion.Tempest : Boss.Stage == TideStage.Leviathan ? 8 : 9;
            int index = Array.IndexOf(patternBag, opener, 0, count);
            (patternBag[0], patternBag[index]) = (patternBag[index], patternBag[0]);
            int followIndex = Array.IndexOf(patternBag, followUp, 1, count - 1);
            (patternBag[1], patternBag[followIndex]) = (patternBag[followIndex], patternBag[1]);
            // Give each phase an authored third phrase without dropping anything from the bag.
            int newcomer = final ? (int)TideMotion.PearlCarillon : Boss.Stage == TideStage.Leviathan
                ? (int)TideMotion.ReefTurn : (int)TideMotion.RiftRelay;
            int newIndex = Array.IndexOf(patternBag, newcomer, 2, count - 2);
            (patternBag[2], patternBag[newIndex]) = (patternBag[newIndex], patternBag[2]);
        }
        // Insert the dash between complete attacks. Keep all entries and the order
        // of the three authored attacks at the start of each phase.
        if (reset) attacksBeforeDash = final ? 2 : 1;
        Vector2 target = IsharmlaRules.BoundedAim(Main.player[NPC.target].Center + Main.player[NPC.target].velocity * 12);
        if (attacksBeforeDash == 0)
        {
            // Keep the balance of pass and barrage attacks even if the player
            // is too far above the sea for a water breach to reach them.
            Pattern = (int)(CanBreachDash(Boss, target) ? TideMotion.BreachDash :
                previousPattern == (int)TideMotion.Undertow ? TideMotion.Broadside : TideMotion.Undertow);
            attacksBeforeDash = Main.rand.Next(3, 5);
        }
        else
        {
            Pattern = patternBag[bagPosition++];
            previousPattern = Pattern;
            if (attacksBeforeDash > 0) attacksBeforeDash--;
        }
        bool keepShots = Pattern == (int)TideMotion.Spiral || !final && Pattern == (int)TideMotion.Breach;
        if (!keepShots && Boss is { } conductor)
            conductor.ClearShotsForTell();
        motionSequence++; LocalTimer = 0; Serial++;
        Aim = target;
        Start = NPC.Center; AttackSide = NPC.Center.X > Aim.X ? 1 : -1;
        SweepDirection = Vector2.Zero; Charge = 0; ContactActive = false; NPC.netUpdate = true;
        if (Pattern == (int)TideMotion.BreachDash) LockBreachDash(Boss);
    }

    // The coil still fires before the warned pass, but the entire move keeps its normal colors.
    private bool CoilVolley => Pattern == (int)TideMotion.Spiral && LocalTimer < 242;

    private void Navigate(Vector2 destination, float speed, float turn)
    {
        if (barrage || CoilVolley)
        {
            speed = Math.Min(speed, 9f);
            turn = Math.Min(turn, .013f);
        }
        destination = new Vector2(MathHelper.Clamp(destination.X, 200, Main.maxTilesX * 16 - 200),
            MathHelper.Clamp(destination.Y, 250, Main.maxTilesY * 16 - 300));
        Vector2 toGoal = destination - NPC.Center;
        if (NPC.velocity.LengthSquared() > 4)
        {
            // Anticipate the shoreline while there is still room to bank. Never reflect the heading.
            Vector2 heading = NPC.velocity.SafeNormalize(Direction);
            float room = heading.X < 0 ? NPC.Center.X - 180 : Main.maxTilesX * 16 - 180 - NPC.Center.X;
            float brink = IsharmlaRules.Smooth((980 - room) / 760f) * IsharmlaRules.Smooth(Math.Abs(heading.X) / .65f);
            if (brink > 0)
            {
                float vertical = NPC.Center.Y < 850 ? 1 : NPC.Center.Y > Main.maxTilesY * 16 - 850 ? -1
                    : Math.Abs(heading.Y) > .12f ? Math.Sign(heading.Y) : toGoal.Y >= 0 ? 1 : -1;
                Vector2 alongShore = new(-Math.Sign(heading.X) * .30f, vertical);
                toGoal = Vector2.Lerp(toGoal.SafeNormalize(heading), alongShore, brink);
            }
        }
        NPC.velocity = IsharmlaMotion.Swim(NPC.velocity, Direction, toGoal, speed, turn);
    }
    private Vector2 OceanHeading(Vector2 direction)
    {
        direction = direction.SafeNormalize(Direction);
        float room = direction.X < 0 ? NPC.Center.X - 180 : Main.maxTilesX * 16 - 180 - NPC.Center.X;
        if (Math.Abs(direction.X) > .05f && room < 1000)
        {
            float bend = 1 - IsharmlaRules.Smooth(Math.Max(0, room) / 1000f);
            Vector2 inward = new(-Math.Sign(direction.X) * .65f, direction.Y > .15f ? 1 : -1);
            direction = Vector2.Lerp(direction, inward.SafeNormalize(-Vector2.UnitY), bend).SafeNormalize(Direction);
        }
        return direction;
    }
    private void ContainMovement() => NPC.velocity = LimitToWorld(NPC.Center, NPC.velocity);
    private static Vector2 LimitToWorld(Vector2 at, Vector2 velocity)
    {
        // Brake the wall-facing component only. Never reflect travel or a published lane.
        float left = Math.Max(0, at.X - 180), right = Math.Max(0, Main.maxTilesX * 16 - 180 - at.X);
        float ceiling = Math.Max(0, at.Y - 240), floor = Math.Max(0, Main.maxTilesY * 16 - 280 - at.Y);
        float x = MathF.Sqrt(2 * 1.25f * (velocity.X < 0 ? left : right));
        float y = MathF.Sqrt(2 * 1.25f * (velocity.Y < 0 ? ceiling : floor));
        return new Vector2(MathHelper.Clamp(velocity.X, -x, x), MathHelper.Clamp(velocity.Y, -y, y));
    }
    private void Face()
    {
        bool breathing = FinalBreathControlsFacing || FanBurstFacing;
        if (NPC.velocity.LengthSquared() > 1 && !breathing)
        {
            float turn = Pattern == (int)TideMotion.BreachDash ? (LocalTimer < DashLaunch ? .17f : .105f) : .058f;
            Direction = FacingAngle.AngleTowards(NPC.velocity.ToRotation(), turn).ToRotationVector2();
        }
        MirrorHead = FinalBreathControlsFacing && LocalTimer >= FinalBreathStart ? breathMirror : IsharmlaRules.MirrorDragon(Direction, MirrorHead);
        NPC.rotation = IsharmlaRules.DragonArtTurn(FacingAngle, IsharmlaRules.HeadArtAngle, MirrorHead);
    }

    private void Lock(Player p)
    { if (Authority) { Aim = IsharmlaRules.BoundedAim(p.Center + p.velocity * 10); NPC.netUpdate = true; } }

    public float SegmentCharge(int order)
    {
        if (Dying > 0 || Boss is not { Transition: 0 }) return 0;
        if (Pattern == 1 && order < 16 && order % 3 == 1)
        {
            int shot = 65 + order * 4;
            return Math.Max(IsharmlaRules.Envelope(LocalTimer, shot - 34, shot + 8, 20),
                IsharmlaRules.Envelope(LocalTimer, shot + 126, shot + 168, 20));
        }
        return Pattern switch
        {
            (int)TideMotion.AtomicBreath => FinalBreathSegmentCharge(order),
            (int)TideMotion.CloakedBarrage => CloakSegmentCharge(order),
            _ => 0
        };
    }
    private void WaterEvents(Isharmla boss)
    {
        bool above = NPC.Center.Y < boss.Anchor.Y;
        if (waterCooldown > 0) waterCooldown--;
        bool dashing = Pattern == (int)TideMotion.BreachDash && LocalTimer is >= DashLaunch and <= DashLanding;
        if (above != wasAbove && (dashing || waterCooldown == 0))
        {
            waterCooldown = 75;
            Vector2 point = new(NPC.Center.X, boss.Anchor.Y);
            if (!Main.dedServ)
            {
                TidalParticles.Splash(point, !above, dashing ? 2f : 1.5f);
                IsharmlaPresentation.Impact(point, dashing ? 1.9f : 1.1f);
            }
            if (boss.Stage == TideStage.LastTide && Pattern == 0 && LocalTimer > 90 && LocalTimer < 230)
                for (int i = -6; i <= 6; i++)
                    if (i != 0) boss.SpawnShot(TideShot.FoamArc, point, new Vector2(i * 1.5f, -8 - Math.Abs(i) * .4f),
                        TideDamage.Spray, 38, duration: 170, style: 2);
        }
        wasAbove = above;
    }
    private int nextBurstSection = IsharmlaRules.TailTipIndex;
    private bool burstHead;

    private void ProcessFinaleBursts()
    {
        if (Main.dedServ) return;
        while (nextBurstSection >= 0 && Dying >= IsharmlaSegment.BurstAt(nextBurstSection))
        {
            int i = nextBurstSection--;
            // The spine provides the same location even when a section uses the
            // visual-only fallback because the world's NPC slots are full.
            var pose = IsharmlaSegment.PoseAt(this, i, ref visualMirrors[i]);
            if (pose.Visibility <= .001f) continue;
            if (Vector2.DistanceSquared(pose.Center, Main.LocalPlayer.Center) < 2350f * 2350f)
                IsharmlaPresentation.Impact(pose.Center, .86f);
        }
        if (!burstHead && Dying >= IsharmlaPresentation.HeadBurstAt)
        {
            burstHead = true;
            IsharmlaPresentation.Impact(NPC.Center, 1.9f);
        }
    }

    private void FinaleMovement(Isharmla boss)
    {
        if (Authority && NPC.life <= 0 && boss.Timer < IsharmlaFinale.DragonExitAt)
        {
            IsharmlaWorld.Deactivate(NPC);
            return;
        }
        NPC.life = 1; NPC.damage = 0; NPC.dontTakeDamage = true; ContactActive = false; Charge = 0;
        if (boss.Transition > 0)
        {
            NPC.velocity *= .92f;
            return;
        }

        LocalTimer = boss.Timer;
        int t = LocalTimer - IsharmlaFinale.Coda;
        if (LocalTimer >= IsharmlaFinale.Dismount)
        {
            // Keep the original dismount, scale bursts and departure on the
            // conductor's clock. The disintegrating dragon is always harmless.
            Dying = t + 1;
            if (t < 570) Navigate(boss.Aim + new Vector2(650, -900), 18, .032f);
            else { NPC.velocity *= .97f; NPC.velocity.Y -= .025f; }
            ContainMovement(); Face(); Jaw = MathHelper.Lerp(Jaw, 0, .04f);
            ProcessFinaleBursts();
            if (LocalTimer == IsharmlaFinale.Dismount) IsharmlaPresentation.Impact(NPC.Center, 1.8f);
            if (LocalTimer >= IsharmlaFinale.DragonExitAt && Authority)
            { NPC.life = 0; NPC.checkDead(); NPC.netUpdate = true; }
            return;
        }

        if (LocalTimer < IsharmlaFinale.Opening)
        {
            // The opening breath is harmless to touch. Later cues still use
            // the barrage rules even though Pattern stays AtomicBreath.
            BeginFinaleCue(0);
            FinalBreathAssault(boss, Main.player[NPC.target]);
            int age = LocalTimer - FinalBreathStart;
            if (Authority && age == FanBurstLock - FanBurstFire)
            {
                NPC.netUpdate = true;
                IsharmlaFanPulse.Spawn(this, Muzzle, Direction, TideDamage.Blast);
            }
            if (Authority && IsSoulSalvo(age)) EmitSoulSalvo(boss, age / SoulSalvoInterval, true);
        }
        else if (t < 0)
        {
            var (move, tick, variant, length) = Isharmla.FinaleCue(LocalTimer);
            bool rush = move == Isharmla.FinaleMove.Rush;
            int start = LocalTimer - tick;
            BeginFinaleCue(start);
            if (finaleCueStart != start) { NPC.velocity *= .94f; return; }
            if (Authority && tick == 0) Aim = boss.Aim;
            if (rush) FinaleRush(tick, variant);
            else
            {
                BarrageFrame(tick, length);
                float angle = (LocalTimer - IsharmlaFinale.Opening) * MathHelper.TwoPi / (2 * IsharmlaFinale.Phrase);
                Vector2 orbit = new(MathF.Cos(angle) * 810, MathF.Sin(angle * 2) * 275 - 210);
                Navigate(IsharmlaRules.BoundedAim(Aim + orbit), 21, .043f);
            }
            Jaw = MathHelper.Lerp(Jaw, 0, .06f);
        }
        else
        {
            int start = LocalTimer < IsharmlaFinale.ClosingTrial ? IsharmlaFinale.Coda : IsharmlaFinale.ClosingTrial;
            int end = start == IsharmlaFinale.Coda ? IsharmlaFinale.ClosingTrial : IsharmlaFinale.Dismount;
            BeginFinaleCue(start);
            if (finaleCueStart == start) BarrageFrame(LocalTimer - start, end - start);
            if (Authority && LocalTimer == start) Aim = boss.Aim;
            if (t < 360) Navigate(Aim + new Vector2(MathF.Sin(t * .011f) * 800, -240 + MathF.Cos(t * .011f) * 340), 22, .04f);
            else Navigate(Aim + new Vector2(650, -900), 18, .032f);
            Jaw = MathHelper.Lerp(Jaw, 0, .04f);
        }
        ContainMovement(); Face();
        if (Authority && LocalTimer % 60 == 0) NPC.netUpdate = true;
    }
}
