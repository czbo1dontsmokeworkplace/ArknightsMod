using System;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.NPCs.Enemy.Crazelyseon;

public sealed partial class Crazelyseon : ModNPC
{
    internal enum Move { Arrival, Crosscut, Slingshot, Collapse, Rebirth, Parallax, EventHorizon, Reversal, Score, Death, OrbitPass, RelayPass, Retreat, Convergence, Skyfall,
        Fracture, MirrorPass, InwardSpiral, Palindrome, Eclipse,
        CrescentDive, Shuttle, Orrery, Blossom, Trellis, Pollinate, Sundew, Corolla, Graft, Duet, StarfallLoom, BinaryRift, Redshift, Switchback, TidalLock, Prism }
    internal Move Attack => (Move)(int)NPC.ai[0];
    internal int Tick => (int)NPC.ai[1];
    // Include the unspent part of this authored beat for smooth client animation.
    internal float VisualTick => Math.Max(0, Tick - pending / (float)Frames);
    internal int Phase => 1 + (int)NPC.ai[2];
    internal bool SecondPhase => Phase > 1;
    internal int Epoch { get; private set; }
    internal float Curtain => Attack switch
    {
        Move.Arrival => Smooth((Tick - 6) / 58f) * Smooth((100 - Tick) / 22f),
        Move.Rebirth => Smooth(Tick / 35f) * Smooth((116 - Tick) / 30f),
        Move.Death => Smooth(Tick / 25f) * Smooth((FinaleLength - Tick) / 40f),
        _ => 0
    };
    internal bool Ready => serial != 0;
    internal bool PermitsHazards => Ready && deadTicks == 0;
    internal int Serial => serial;
    internal float Disk => Attack == Move.Rebirth && Phase == 2 ? Smooth((Tick - 20) / 67f) :
        Attack == Move.Death ? Smooth(Tick / 40f) * Smooth((FinaleLength - Tick) / 54f) : SecondPhase ? 1f : 0f;
    internal float ChargeGlow { get; private set; }
    internal float DashGlow { get; private set; }
    internal Vector2 Sight { get; private set; }
    internal float SightOpacity { get; private set; }
    internal float SightReach { get; private set; }
    private Vector2 aim, anchor;
    internal Vector2 ConvergenceAnchor => anchor;
    private int serial, deadTicks;
    private static int nextSerial;
    private int Cycle => (int)NPC.ai[3];
    private bool Authority => Main.netMode != NetmodeID.MultiplayerClient;
    public override void SetStaticDefaults() => NPCID.Sets.MPAllowedEnemies[Type] = true;
    public override void SetDefaults()
    {
        NPC.width = NPC.height = 80;
        NPC.damage = 100;
        NPC.dontTakeDamage = true;
        NPC.defense = 40;
        NPC.lifeMax = 215_000;
        NPC.boss = true;
        NPC.BossBar = ModContent.GetInstance<CrazelyseonBossBar>();
        NPC.noGravity = NPC.noTileCollide = true;
        NPC.knockBackResist = 0;
        NPC.value = Item.buyPrice(gold: 36);
        // The shell coalesces hits. The death sound belongs to the actual final break.
        NPC.HitSound = NPC.DeathSound = null;
        if (!Main.dedServ) Music = MusicID.Boss3;
    }
    public override void ApplyDifficultyAndPlayerScaling(int numPlayers, float balance, float bossAdjustment)
    {
        NPC.lifeMax = (int)(NPC.lifeMax * .8f * balance * bossAdjustment);
    }
    public override void SendExtraAI(BinaryWriter writer)
    {
        writer.Write(serial);
        writer.Write(CutNumber);
        writer.Write(CutCount);
        writer.Write(Epoch);
        writer.WriteVector2(aim);
        writer.WriteVector2(anchor);
        WriteShade(writer);
        writer.Write(pending);
        writer.WriteVector2(remainingMove);
        writer.WriteVector2(remainingShade);
        writer.WriteVector2(logicalVelocity);
        WriteField(writer);
    }
    public override void ReceiveExtraAI(BinaryReader reader)
    {
        serial = reader.ReadInt32();
        CutNumber = reader.ReadByte();
        CutCount = reader.ReadByte();
        Epoch = reader.ReadInt32();
        aim = reader.ReadVector2();
        anchor = reader.ReadVector2();
        ReadShade(reader);
        pending = reader.ReadByte();
        remainingMove = reader.ReadVector2();
        remainingShade = reader.ReadVector2();
        logicalVelocity = reader.ReadVector2();
        ReadField(reader);
    }
    // Two authored attack ticks span three game updates. Carry the unspent
    // part of each movement segment so bodies and contact hitboxes move every
    // frame, while discrete attacks, transitions and sounds run only once.
    internal const float DisengageRange = 5200f;
    internal const int Beats = 2, Frames = 3;
    // Convert 48 Hz warnings to twice their real duration at 40 Hz, rounding up.
    internal static int ArcWarning(int old) => (5 * old + 2) / 3;
    internal const int CageDelay = 107 - 64;
    private byte pending;
    private Vector2 remainingMove, remainingShade, logicalVelocity;

    public override void AI()
    {
        // Some removal tools zero life without invoking checkDead. Never let
        // RunFinale put that NPC back at 1 HP on the next simulation tick.
        if (Attack == Move.Death && NPC.life <= 0)
        {
            if (Authority) AbortEncounter();
            return;
        }
        Vector2 displayed = NPC.Center, shade = ShadeCenter;
        Vector2 start = displayed + remainingMove, shadeStartPoint = shade + remainingShade;
        if (pending >= Beats)
        {
            pending -= Beats;
            remainingMove = remainingShade = Vector2.Zero;
            NPC.velocity = start - displayed;
            ShadeCenter = shadeStartPoint;
        }
        else
        {
            NPC.Center = start;
            NPC.velocity = logicalVelocity;
            ShadeCenter = shadeStartPoint;
            AdvanceEncounter();
            if (!NPC.active) return;
            logicalVelocity = NPC.velocity;
            pending += Frames - Beats;
            // Fold portals and spawn placement must never sweep across the arena.
            if (Vector2.DistanceSquared(NPC.Center, start) > 96f * 96f)
                displayed = start = NPC.Center;
            if (shadeAge == 2 || Vector2.DistanceSquared(ShadeCenter, shadeStartPoint) > 96f * 96f)
                shade = shadeStartPoint = ShadeCenter;

            float leftover = pending / (float)Frames;
            remainingMove = (NPC.Center - start + logicalVelocity) * leftover;
            remainingShade = (ShadeCenter - shadeStartPoint) * leftover;
            NPC.velocity = NPC.Center - displayed + logicalVelocity - remainingMove;
            NPC.Center = displayed; // Terraria integrates velocity after AI.
            ShadeCenter -= remainingShade;
        }
        ShadeLast = shade;
        if (ShadePresent) ShadeSpin = MathHelper.WrapAngle(ShadeSpin + sawSpeed);
        if (!Ready || deadTicks != 0 || Attack == Move.Death) return;
        UpdateField();
        EmitSoot();
        if (!Main.dedServ && (Attack != Move.Arrival || Tick > 20))
            Lighting.AddLight(NPC.Center, .10f + ChargeGlow * .20f, .13f + ChargeGlow * .21f, .15f + ChargeGlow * .22f);
    }

    private void AdvanceEncounter()
    {
        NPC.damage = 0;
        DashGlow = ChargeGlow = SightOpacity = 0;
        NPC.TargetClosest(false);
        if (!NPC.HasValidTarget || Vector2.DistanceSquared(Main.player[NPC.target].Center, NPC.Center) > DisengageRange * DisengageRange)
        {
            NPC.dontTakeDamage = true;
            NPC.velocity = Vector2.Lerp(NPC.velocity, new Vector2(0, -11), .055f);
            ++deadTicks;
            // A wipe during the survival check must never turn into a delayed kill.
            if (Authority && (Attack == Move.Death || deadTicks >= 100))
                AbortEncounter();
            else if (deadTicks == 1 && Authority)
            {
                ResetShots();
                Epoch++;
                NPC.netUpdate = true;
            }
            return;
        }
        bool reengage = deadTicks > 0;
        deadTicks = 0;
        NPC.timeLeft = 750;
        Player player = Main.player[NPC.target];
        if (Attack == Move.Death)
        {
            NPC.dontTakeDamage = true;
            BeginShade();
            RunFinale(player);
            if (!NPC.active) return;
            UpdateShade(player);
            NPC.ai[1]++;
            return;
        }
        if (!Ready)
        {
            if (!Authority) return;
            if (!NPC.downedMoonlord || !player.ZoneOverworldHeight ||
                NPC.FindFirstNPC(Type) != NPC.whoAmI)
            {
                NPC.active = false;
                if (Main.netMode == NetmodeID.Server) NetMessage.SendData(MessageID.SyncNPC, number: NPC.whoAmI);
                return;
            }
            serial = ++nextSerial;
            anchor = player.Center;
            NPC.Center = anchor - new Vector2(0, 275);
            NPC.netUpdate = true;
            if (CrazelyseonWorld.RetryFinale)
            {
                NPC.ai[2] = 4;
                BeginFinale(player);
                return;
            }
            PlaceDevices(player.Center);
        }
        if (Authority && Phase == 5 && NPC.life <= 1)
        {
            BeginFinale(player);
            return;
        }
        // A player returning during the escape timer gets a fresh tell.
        if (Authority && reengage && Attack is not (Move.Arrival or Move.Rebirth))
        {
            if (IsBloomingFold) blinkClock = 48;
            Set(Attack, player);
            swapped = false;
        }
        if (Authority && Phase < 5 && Attack is not (Move.Arrival or Move.Rebirth or Move.Death) && NPC.life <= PhaseFloor)
        {
            ResetShots(keepSoil: true);
            NPC.ai[2]++;
            NPC.ai[3] = 0;
            Set(Move.Rebirth, player);
            swapped = false;
        }
        BeginShade();
        int t = Tick;
        if (CanStabilize) blinkClock--;
        switch (Attack)
        {
            case Move.StarfallLoom or Move.BinaryRift or Move.Redshift or Move.Switchback or Move.TidalLock or Move.Prism:
                RunBloomingFold(player);
                break;
            case Move.Duet:
                RunDuet(player);
                break;
            case Move.Fracture or Move.MirrorPass or Move.InwardSpiral or Move.Palindrome or Move.Eclipse:
                RunRitual(player);
                break;
            case Move.Arrival:
                Glide(player.Center - new Vector2(0, 290), 9, .09f);
                if (t == 42) Cue(EchoCue.Draw, NPC.Center);
                if (t == 72) Cue(EchoCue.Awaken, NPC.Center);
                FinishAt(100, player);
                break;
            case Move.Crosscut:
                ChargeSequence(player, 3, 104, 36, 31, 37f, false, false);
                break;
            case Move.Slingshot:
                ChargeSequence(player, 2, 127, 44, 36, 39f, true, true);
                break;
            case Move.Collapse:
                Cage(player, false);
                break;
            case Move.Rebirth:
                Glide(anchor - new Vector2(0, 230), 7, .07f);
                if (t == 51) Cue(EchoCue.Draw, NPC.Center);
                ChargeGlow = Smooth(t / 70f);
                if (t == 81) Cue(EchoCue.Rebirth, NPC.Center);
                FinishAt(116, player);
                break;
            case Move.Parallax:
                ChargeSequence(player, 4, 96, 31, 32, 42f, true, false);
                break;
            case Move.Convergence:
                RunConvergence(player);
                break;
            case Move.Skyfall:
                RunSkyfall(player);
                break;
            case Move.CrescentDive or Move.Shuttle or Move.Orrery:
                RunOrbit(player);
                break;
            case Move.Blossom or Move.Trellis or Move.Pollinate or Move.Sundew or Move.Corolla or Move.Graft:
                RunGarden(player);
                break;
            case Move.EventHorizon:
                Cage(player, true);
                break;
            case Move.Reversal:
                if (t == 0) Spawn(HazardKind.Knot, anchor + new Vector2(0, -310), Vector2.Zero, 0f);
                ChargeSequence(player, 3, 119, 38, 35, 41f, true, true);
                break;
            case Move.Score or Move.OrbitPass or Move.RelayPass or Move.Retreat:
                RunScore(player);
                break;
        }
        if (!swapped)
        {
            UpdateShade(player);
            if (!IsBloomingFold)
            {
                if (Attack != Move.Duet) ScoreLayers(player);
                RimVolley(player);
            }
        }
        NPC.rotation = BodyRotation(NPC.rotation, NPC.velocity.X, NPC.damage > 0);
        if (!swapped) NPC.ai[1]++;
        swapped = false;
    }

    private bool swapped;
    internal static float BodyRotation(float rotation, float horizontalVelocity, bool dashing)
    {
        float tilt = Math.Clamp(horizontalVelocity * (dashing ? .010f : .0045f), -.19f, .19f);
        return rotation.AngleLerp(tilt, dashing ? .21f : .11f);
    }
    private void FinishAt(int time, Player player)
    {
        if (!Authority || Tick < time) return;
        // Finish the full score before starting the next timed fold.
        if (!IsBloomingFold)
        {
            if (Attack is Move.Arrival or Move.Rebirth) blinkClock = 48;
            // The clock is decremented before RunBloomingFold samples the
            // destination at 36. Even an overlong score must hit that frame.
            blinkClock = Math.Max(37, blinkClock);
            Set(NextFold(), player);
            return;
        }
        if (ShadePresent && Phase >= 3 && duetPhase != Phase)
        {
            duetPhase = Phase;
            NPC.ai[3] = Phase - 3;
            Set(Move.Duet, player);
            return;
        }
        int index = repertoire.Draw(Phase, Main.rand.Next);
        NPC.ai[3] = index;
        Set(Scores[Phase - 1][index].Move, player);
    }
    private void Set(Move attack, Player player)
    {
        Epoch++;
        shadeLaunch = -1;
        ShadeWarning = 0;
        ShadeStrike = false;
        NPC.ai[0] = (float)attack;
        NPC.ai[1] = 0;
        aim = Vector2.Zero;
        anchor = IsRitual || IsGarden ? ArenaPoint(player.Center) : player.Center;
        NPC.damage = 0;
        swapped = true;
        NPC.netUpdate = true;
    }
    private void Glide(Vector2 to, float speed, float inertia)
    {
        Vector2 offset = to - NPC.Center;
        NPC.velocity = Vector2.Lerp(NPC.velocity, offset.SafeNormalize(Vector2.Zero) * Math.Min(speed, offset.Length() * .093f), inertia);
    }
    private void ChargeSequence(Player p, int passes, int period, int windup, int live, float speed, bool trail, bool cross)
    {
        int t = Tick;
        if (t >= passes * period)
        {
            Glide(p.Center - new Vector2(0, 215), 9f, .08f);
            FinishAt(passes * period + 32, p);
            return;
        }
        int pass = t / period, step = t % period;
        float side = (pass % 2 == 0 ? -1 : 1) * Hand;
        Vector2 setup = p.Center + new Vector2(side * (cross ? 515 : 620), pass % 3 == 1 ? 326 : -308);
        if (Attack == Move.Slingshot && step < 25)
            setup += new Vector2(0, -MathF.Sin(step / 25f * MathHelper.Pi) * 288);
        RunDash(p, step, setup, 25, windup, live, speed, cross ? side * 48 : 0);
        if (Attack == Move.Parallax && step == 25 + windup && pass % 2 == 0)
            Spawn(HazardKind.Echo, NPC.Center, aim * (speed * (live - .84f) / CrazelyseonHazard.EchoTravel), 43);
        if (step == 25 + windup && trail && (cross || pass % 2 == 1))
        {
            Vector2 normal = aim.RotatedBy(MathHelper.PiOver2);
            for (int sideShot = -1; sideShot <= 1; sideShot += 2)
            {
                Vector2 ray = normal * sideShot;
                Spawn(HazardKind.Shard, NPC.Center + ray * 45, ray * 6.7f, 25);
                Spawn(HazardKind.Crescent, NPC.Center + ray * 94, ray * 10.5f, 34, .4f * sideShot);
            }
        }
        if (step == 25 + windup + live + 6 && Attack == Move.Slingshot)
            Fan(aim.ToRotation() + MathHelper.Pi, 9, .19f, 8.5f, 24);
    }
    private void RunDash(Player player, int step, Vector2 setup, int approach, int wind, int run, float speed, float offset)
    {
        if (step < approach)
        {
            Glide(setup, 35f, .18f);
            return;
        }
        int local = step - approach;
        if (local < wind)
        {
            const int commit = 18;
            if (local == wind - 24 && ShadePresent && Authority)
            {
                Vector2 toPlayer = (player.Center - ShadeCenter).SafeNormalize(Vector2.UnitX);
                LockShade(player.Center + toPlayer * 495f + player.velocity * 4f, 24, run);
            }
            NPC.velocity *= .73f;
            if (local < wind - commit)
            {
                Vector2 lead = player.velocity * 7;
                if (lead.LengthSquared() > 90 * 90) lead = lead.SafeNormalize(Vector2.Zero) * 90;
                Vector2 to = player.Center + lead - NPC.Center;
                aim = (to + to.SafeNormalize(Vector2.UnitY).RotatedBy(MathHelper.PiOver2) * offset).SafeNormalize(Vector2.UnitY);
                if (Authority && (local == wind - commit - 1 || local % 12 == 0)) NPC.netUpdate = true;
            }
            ChargeGlow = Smooth(local / (float)wind);
            Sight = aim;
            // Six accelerated samples sum to 5.16 full-speed frames.
            SightReach = speed * (run - .84f) + NPC.width * .5f;
            SightOpacity = Smooth((local + 1f) / 11f) * (.72f + .28f * Smooth((wind - local) / 9f));
            if (local == wind - commit) Cue(EchoCue.Lock, NPC.Center);
        }
        else if (local < wind + run)
        {
            int dash = local - wind;
            NPC.damage = NPC.defDamage;
            NPC.velocity = aim * speed * MathHelper.Lerp(.72f, 1f, Smooth(dash / 5f));
            DashGlow = Smooth((wind + run - local) / 8f);
            if (dash == 0)
            {
                Cue(EchoCue.Dash, NPC.Center);
                if (Authority) NPC.netUpdate = true;
            }
        }
        else NPC.velocity *= .83f;
    }
    private void Cage(Player p, bool late)
    {
        int t = Tick, period = late ? 96 : 113, warmup = 66 + CageDelay, passes = late ? 3 : 2;
        if (t == 0) Spawn(HazardKind.Cage, anchor, Vector2.Zero, late ? 1 : 0, Hand);
        if (t == 36 + CageDelay || t == warmup + passes * period) Cue(EchoCue.Pressure, anchor);
        if (t < warmup)
        {
            Glide(anchor + new Vector2(-625, -320), 27, .1f);
            ChargeGlow = Smooth(t / (60f + CageDelay)) * .5f;
            return;
        }
        int elapsed = t - warmup;
        if (elapsed < passes * period)
        {
            int pass = elapsed / period, step = elapsed % period;
            float radius = Radius(t, late);
            Vector2 setup = anchor + new Vector2(pass % 2 == 0 ? -1 : 1, pass == 1 ? .33f : -.40f) * radius * .62f;
            RunDash(p, step, setup, 24, late ? 33 : 39, 32, late ? 45 : 42, 0);
            if (step == period - 10 && (late ? pass != 1 : pass == 0))
                Fan((p.Center - NPC.Center).ToRotation(), late ? 9 : 7, .24f, 9.8f, 24);
            return;
        }
        Glide(p.Center - new Vector2(0, 240), 9, .07f);
        FinishAt(warmup + passes * period + 60, p);
    }
    internal static float Radius(float age, bool late) => MathHelper.Lerp(late ? 1360 : 1440, late ? 720 : 800, Smooth((age - 65 - CageDelay) / (late ? 288f : 226f)));
    internal static float Smooth(float x) { x = MathHelper.Clamp(x, 0, 1); return x * x * (3 - 2 * x); }
    private void Fan(float angle, int count, float separation, float speed, int warning)
    {
        for (int i = 0; i < count; i++)
            Spawn(HazardKind.Shard, NPC.Center, (angle + (i - (count - 1) * .5f) * separation).ToRotationVector2() * speed, warning);
    }
    // Before the hostile-projectile multiplier. Nursery exposure still doubles
    // the final hit, so reserve the top band for attacks with distinct tells.
    internal static int ShotDamage(HazardKind kind, int phase)
    {
        int growth = (phase - 1) * 3;
        return kind switch
        {
            HazardKind.Nursery => 0,
            HazardKind.FinaleCut => 70 + growth,
            HazardKind.Perimeter or HazardKind.Breach => (42 + growth) * 2 / 3,
            HazardKind.Shard or HazardKind.Wavelet or HazardKind.Seed => 36 + growth,
            HazardKind.BlackSun or HazardKind.Mine or HazardKind.Seam or HazardKind.ConvergenceKnot or
                HazardKind.SkyfallKnot or HazardKind.FinaleInfall or HazardKind.FinaleClock => 48 + growth,
            _ => 42 + growth
        };
    }

    internal void Spawn(HazardKind kind, Vector2 center, Vector2 velocity, float parameter, float turn = 0f)
    {
        if (!Authority) return;
        int damage = ShotDamage(kind, Phase);
        bool rim = kind is HazardKind.Perimeter or HazardKind.Breach;
        int active = 0, occupied = 0;
        foreach (Projectile p in Main.ActiveProjectiles)
        {
            if (rim && ++occupied >= Main.maxProjectiles - 192) return;
            if (p.ModProjectile is not CrazelyseonHazard h || h.BossSerial != serial) continue;
            if (rim ? h.Kind != kind : h.Kind is HazardKind.Perimeter or HazardKind.Breach) continue;
            if (++active >= (rim ? 2 : 192)) return;
        }
        int index = Projectile.NewProjectile(NPC.GetSource_FromAI(), center, velocity, ModContent.ProjectileType<CrazelyseonHazard>(),
            damage, 0, Main.myPlayer, (float)kind, NPC.whoAmI, parameter);
        if (Main.projectile.IndexInRange(index) && Main.projectile[index].ModProjectile is CrazelyseonHazard hazard)
        {
            hazard.BossSerial = serial;
            hazard.Epoch = Epoch;
            hazard.Turn = turn;
            hazard.Projectile.netUpdate = true;
        }
    }
    private void ResetShots(bool keepSoil = false)
    {
        ResetField(keepSoil);
        foreach (Projectile projectile in Main.ActiveProjectiles)
            if (projectile.ModProjectile is CrazelyseonHazard h && h.BossSerial == serial) projectile.Kill();
    }

    // An interrupted encounter has no loot, victory or retry side effects.
    // Invalidate the owner first, including for hits processed in this frame.
    private void AbortEncounter()
    {
        if (!NPC.active || NPC.ModNPC != this) return;
        NPC.active = false;
        if (Ready) ResetShots();
        CrazelyseonWorld.SyncRemoval(NPC.whoAmI);
    }

    private int PhaseFloor => (int)MathF.Ceiling(NPC.lifeMax * (Phase switch { 1 => .81f, 2 => .61f, 3 => .40f, 4 => .20f, _ => 0f }));
    public override void ModifyHitByProjectile(Projectile projectile, ref NPC.HitModifiers modifiers)
    {
        if (projectile.type == ProjectileID.FinalFractal) modifiers.FinalDamage *= .5f;
    }
    public override void ModifyIncomingHit(ref NPC.HitModifiers modifiers)
    {
        if (Shielded) modifiers.FinalDamage *= .5f;
        if (Phase < 5) modifiers.SetMaxDamage(Math.Max(1, NPC.life - PhaseFloor));
    }
    public override void UpdateLifeRegen(ref int damage)
    {
        if (!Shielded || NPC.lifeRegen >= 0) return;
        NPC.lifeRegen /= 2;
        damage = (damage + 1) / 2;
    }
    public override bool CheckDead()
    {
        if (!Authority) return false;
        if (Attack == Move.Death)
        {
            if (resolvingFinale && Tick >= FinaleLength) return true;
            // Cheat Sheet's butcher goes through StrikeNPC/CheckDead even
            // with dontTakeDamage. Cancel the kill and despawn without loot.
            if (NPC.life <= 0) AbortEncounter();
            return false;
        }
        NPC.life = Math.Max(1, PhaseFloor);
        if (Phase == 5)
            BeginFinale(Main.player[Math.Clamp(NPC.target, 0, Main.maxPlayers - 1)]);
        return false;
    }
    private void EmitSoot()
    {
        if (Main.dedServ) return;
        int cadence = Attack == Move.Death ? 2 : DashGlow > .15f ? 3 : 10;
        if (Tick % cadence != 0) return;
        int count = Attack == Move.Death ? 5 : 2;
        for (int i = 0; i < count; i++)
        {
            Vector2 v = Main.rand.NextFloat(0, MathHelper.TwoPi).ToRotationVector2();
            int d = Dust.NewDust(NPC.Center + v * 33f, 2, 2, DustID.Smoke, v.X * 2, v.Y * 2, 104,
                new Color(11, 14, 20), Main.rand.NextFloat(.62f, 1.18f));
            Main.dust[d].noGravity = true;
            Main.dust[d].velocity += NPC.velocity * -.10f;
        }
    }
    public override bool CanHitPlayer(Player target, ref int cooldownSlot)
    {
        cooldownSlot = ImmunityCooldownID.Bosses;
        return NPC.damage > 0;
    }
    public override bool? CanFallThroughPlatforms() => true;
    public override void OnKill()
    {
        // An external kill callback is not proof that the player survived.
        if (NPC.ModNPC != this) return;
        if (Authority && Attack == Move.Death && !resolvingFinale)
        {
            AbortEncounter();
            return;
        }
        ResetShots();
        if (resolvingFinale && Attack == Move.Death && Tick >= FinaleLength)
            CrazelyseonWorld.MarkDowned();
    }
    public override void BossLoot(ref string name, ref int potionType) => potionType = ItemID.SuperHealingPotion;
    public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor) => false;
}
