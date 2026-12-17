
using System;
using System.Collections.Generic;
using InnoVault.Scenarios;
using ArknightsMod.Content.NPCs.Friendly;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.GameContent.Events;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Contracts;

public sealed class ContractRun : ModSystem
{
    private const int Range = 1350, Deadline = 60 * 170;
    private const string SourceName = "RhodesContractDefense";
    internal static bool Active { get; private set; }
    internal static int Owner { get; private set; }
    internal static int Encounter { get; private set; }
    internal static int Stage { get; private set; }
    internal static int Risk { get; private set; }
    internal static int Wave { get; private set; }
    internal static int BreakTicks { get; private set; }
    internal static int Planned { get; private set; }
    internal static int Spawned { get; private set; }
    internal static int Cleared { get; private set; }
    internal static int Kills { get; private set; }
    internal static Vector2 Beacon { get; private set; }
    internal static Vector2 Left { get; private set; }
    internal static Vector2 Right { get; private set; }
    private static int serial, tags, waveAge, step;

    private enum Transit { None, Entering, Returning }
    private static Transit transit;
    private static Guid homeWorld, arenaWorld;
    private static bool returnObserved;
    private static int completedWaves, returnRetryDelay;
    private static bool retryReturn;
    private static string homePlayer;
    private static Vector2 homePosition;
    private static float arrivalHealth;
    private static (int stage, int selection) pendingPlan;
    private static bool earnedReward;
    private static string outcome;
    internal static bool Pending => transit != Transit.None;

    internal static int Level(int group) => ContractRules.Level(tags, group);
    internal static int RemainingSeconds => !Active ? 0 :
        (Math.Max(0, BreakTicks > 0 ? BreakTicks : Deadline - waveAge) + 59) / 60;

    internal static bool TryStartEarly(Player p)
    {
        if (!Active || Pending || BreakTicks <= 60 || Main.netMode != NetmodeID.SinglePlayer ||
            p != Main.LocalPlayer || p.whoAmI != Owner || !p.active || p.dead || p.statLife <= 0)
            return false;
        // Only shorten this break. The normal world update owns all wave transitions.
        BreakTicks = 60;
        return true;
    }

    internal static string BlockReason(Player p, int selection)
    {
        if (Main.netMode != NetmodeID.SinglePlayer) return "SinglePlayer";
        if (Main.GameMode == GameModeID.Creative) return "Journey";
        if (p != Main.LocalPlayer || !p.active || p.dead || p.statLife <= 0) return "Dead";
        if (Active || Pending || DD2Event.Ongoing || Main.invasionType > 0 || Main.snowMoon || Main.pumpkinMoon) return "Busy";
        if (ContractRules.Score(selection) < 0) return "Invalid";
        if (ContractRules.Score(selection) > ContractProgression.Cap(p)) return "RankLocked";
        foreach (NPC npc in Main.ActiveNPCs) if (npc.boss) return "Busy";
        if (ContractPocketBridge.InOtherWorld()) return "PocketOutside";
        if (!ContractPocketBridge.Available) return "PocketFailed";
        return null;
    }

    internal static bool Begin(Player p, int selection)
    {
        string blocked = BlockReason(p, selection);
        if (blocked != null) { Notify(blocked); return false; }
        if (Main.ActiveWorldFileData == null || string.IsNullOrWhiteSpace(Main.ActivePlayerFileData?.Path)
            || !Finite(p.position)) { Notify("PocketFailed"); return false; }
        ClearTransit();
        homeWorld = Main.ActiveWorldFileData.UniqueId;
        homePosition = p.position;
        homePlayer = Main.ActivePlayerFileData.Path;
        pendingPlan = (ContractRules.Stage(), selection);
        transit = Transit.Entering;
        outcome = null;
        earnedReward = false;
        if (!ContractPocketBridge.Enter())
        {
            transit = Transit.None;
            Notify("PocketFailed");
            return false;
        }
        return true;
    }

    private static void StartEncounter(Player p)
    {
        Reset();
        Active = true;
        arenaWorld = Main.ActiveWorldFileData.UniqueId;
        Encounter = ++serial;
        Owner = p.whoAmI;
        Stage = pendingPlan.stage;
        tags = pendingPlan.selection;
        Risk = ContractRules.Score(tags);
        Beacon = new Vector2(Main.spawnTileX * 16 + 8, ContractPocket.Floor * 16);
        Left = Beacon - new Vector2(ContractPocket.PortalOffset * 16, 0);
        Right = Beacon + new Vector2(ContractPocket.PortalOffset * 16, 0);
        BreakTicks = ContractRules.PrepSeconds(Level(5)) * 60;
        var gate = ModContent.ProjectileType<CannotPortal>();
        var source = p.GetSource_Misc(SourceName);
        var origin = new Vector2(0, CannotPortal.PortalHeight * .5f);
        Projectile.NewProjectile(source, Left - origin, Vector2.Zero, gate, 0, 0f, Owner, 0f, -1f, Encounter);
        Projectile.NewProjectile(source, Right - origin, Vector2.Zero, gate, 0, 0f, Owner, 0f, -1f, Encounter);
        Notify("Started", ContractRules.Text("Stage" + Stage), ContractRules.Waves(Stage), Risk, ContractFieldOffice.Hotkey);
        SoundEngine.PlaySound(SoundID.DD2_EtherianPortalOpen, Beacon);
    }

    public override void Load() => ScenarioDirector.TravelEnded += TrackTravel;
    public override void OnWorldLoad() => Reset();
    public override void OnWorldUnload()
    {
        if (!ContractPocketBridge.Traveling) ClearTransit();
        Reset();
        ContractPanel.Close();
    }
    public override void Unload()
    {
        ScenarioDirector.TravelEnded -= TrackTravel;
        ClearTransit();
        Reset();
    }

    internal static void PocketExited(ScenarioTransition transition)
    {
        if (transition.Kind == ScenarioTransitionKind.SessionEnd)
        {
            ClearTransit();
            Reset();
            return;
        }
        if (transit != Transit.Returning && Active) PrepareReturn("Abandon", false);
        if (transit == Transit.Returning && transition.To is not RootScenario)
        {
            earnedReward = false;
            outcome ??= "Abandon";
            returnObserved = false;
            retryReturn = false;
        }
    }

    private static void TrackTravel(ScenarioTransition travel, bool completed)
    {
        if (travel.From is ContractPocket && transit == Transit.Returning)
        {
            returnObserved = completed && travel.To is RootScenario;
            if (!returnObserved)
            {
                earnedReward = false;
                outcome ??= "PocketFailed";
                retryReturn = !completed;
            }
        }
    }

    private static bool PlayerMatches(Player player) => player == Main.LocalPlayer
        && Main.ActivePlayerFileData?.Path == homePlayer;
    private static bool Finite(Vector2 v) => float.IsFinite(v.X) && float.IsFinite(v.Y);

    public override void PostUpdateWorld()
    {
        if (Main.netMode != NetmodeID.SinglePlayer)
        {
            if (Active || Pending) { if (Active) ClearActors(Encounter); ClearTransit(); Reset(); }
            return;
        }
        if (Main.gameMenu || ContractPocketBridge.Traveling) return;
        var p = Main.LocalPlayer;
        if (transit == Transit.Entering)
        {
            if (!ContractPocketBridge.InContract()) { ClearTransit(); Notify("PocketFailed"); return; }
            if (!p.active || p.dead || p.statLife <= 0 || !PlayerMatches(p)
                || Main.ActiveWorldFileData == null || Main.ActiveWorldFileData.UniqueId == homeWorld)
            {
                PrepareReturn("PocketFailed", false);
                RequestReturn();
                return;
            }
            transit = Transit.None;
            StartEncounter(p);
            return;
        }
        if (transit == Transit.Returning)
        {
            if (ContractPocketBridge.InContract())
            {
                if (retryReturn && --returnRetryDelay <= 0 && ContractPocketBridge.Available) RequestReturn();
                return;
            }
            if (!returnObserved || !ScenarioDirector.IsHome || Main.ActiveWorldFileData?.UniqueId != homeWorld
                || !PlayerMatches(p) || !p.active || p.dead || p.statLife <= 0)
            {
                ClearTransit();
                return;
            }
            bool pay = earnedReward;
            earnedReward = false; // consume once before any item/save hooks run
            transit = Transit.None;
            if (Finite(homePosition) && WorldGen.InWorld((int)(homePosition.X / 16), (int)(homePosition.Y / 16), 5)
                && !Collision.SolidCollision(homePosition, p.width, p.height))
            {
                p.Teleport(homePosition, TeleportationStyleID.RecallPotion);
                p.velocity = Vector2.Zero;
                p.fallStart = (int)(p.position.Y / 16);
            }
            p.statLife = Math.Clamp((int)MathF.Round(arrivalHealth * p.statLifeMax2), 1, Math.Max(1, p.statLifeMax2));
            if (outcome == "Death") p.statLife = 1;
            p.immune = true;
            p.immuneTime = Math.Max(120, p.immuneTime);
            if (pay) GiveReward(p);
            else if (outcome != null) Notify(outcome);
            ClearTransit();
            return;
        }

        if (!Active) return;
        if (!ContractPocketBridge.InContract()) { ClearTransit(); Reset(); return; }
        if (!PlayerMatches(p) || p.whoAmI != Owner || Main.ActiveWorldFileData?.UniqueId != arenaWorld)
        { Stop("PocketFailed"); return; }
        if (outcome == "Death" || !p.active || p.dead || p.statLife <= 0) { Stop("Death"); return; }
        if (!Finite(p.Center) || Vector2.DistanceSquared(p.Center, Beacon) > Range * Range)
        { Stop("Abandon"); return; }
        if (DD2Event.Ongoing || Main.invasionType > 0 || Main.snowMoon || Main.pumpkinMoon) { Stop("OtherEvent"); return; }
        Lighting.AddLight(Left + new Vector2(0,-30), .48f, .17f, .12f);
        Lighting.AddLight(Right + new Vector2(0,-30), .48f, .17f, .12f);

        if (BreakTicks > 0)
        {
            if (--BreakTicks == 0) StartWave();
            return;
        }

        int onField = 0;
        foreach (var npc in Main.ActiveNPCs)
        {
            if (npc.life <= 0) continue;
            var data = npc.GetGlobalNPC<ContractNpc>();
            if (data.Encounter != Encounter || !data.Primary) continue;
            onField++;
        }

        // Unobserved deactivation is not proof of defeat and never counts toward the reward.
        if (Planned <= 0 || Cleared != Kills || Cleared < 0 || Cleared > Spawned || Spawned > Planned
            || onField != Spawned - Cleared || Wave != completedWaves + 1)
        { Stop("Missing"); return; }
        if (++waveAge > Deadline) { Stop("Timeout"); return; }
        if (Spawned == Planned && Cleared == Planned && onField == 0)
        {
            completedWaves++;
            if (completedWaves == ContractRules.Waves(Stage)) { Complete(); return; }
            SoundEngine.PlaySound(SoundID.Item29 with { Volume = .63f }, Beacon);
            Notify("WaveCleared", Wave, Kills, Planned);
            ClearActors(Encounter);
            BreakTicks = ContractRules.PrepSeconds(Level(5)) * 60;
            Planned = Cleared = Spawned = Kills = 0;
            return;
        }

        if (waveAge == Deadline - 30 * 60) Notify("TimeWarning", Wave, Planned - Cleared);
        DeployPair(onField);
    }

    private static void DeployPair(int onField)
    {
        if (Spawned >= Planned) return;
        if (step > 0) { step--; return; }
        int surge = Level(2);
        int free = ContractRules.Concurrent(Stage, Wave, surge) - onField;
        if (free <= 0) return;

        // If only one lane fit last time, finish that pair before opening the next.
        int batch = Math.Min(free, Math.Min(2 - Spawned % 2, Planned - Spawned));
        for (int i = 0; i < batch; i++)
        {
            if (!SpawnUnit(Spawned)) break;
            Spawned++;
            step = ContractRules.DelayAfter(Stage, Wave, surge, Spawned);
        }
    }

    private static void StartWave()
    {
        Wave++;
        Planned = ContractRules.Count(Stage, Wave, Level(2));
        Cleared = Spawned = Kills = 0;
        waveAge = step = 0;
        Notify(Wave == ContractRules.Waves(Stage) ? "FinalWave" : "Wave", Wave, Planned);
        SoundEngine.PlaySound(SoundID.DD2_EtherianPortalOpen with { Volume = .65f }, Beacon);
    }

    private static bool SpawnUnit(int i)
    {
        var unit = ContractRules.Plan(Stage, Wave, Level(2), i);
        bool right = (i + Wave) % 2 == 0;
        Vector2 portal = right ? Right : Left;
        Vector2 feet = portal + new Vector2((right ? -1 : 1) * (i % 3) * 7, unit.Job == ContractRules.Flyer ? -65f : -2f);
        int slot = NPC.NewNPC(new EntitySource_Misc(SourceName), (int)feet.X, (int)feet.Y, unit.Type, Target: Owner);
        if ((uint)slot >= Main.maxNPCs) return false;
        NPC npc = Main.npc[slot];
        var mark = npc.GetGlobalNPC<ContractNpc>();
        mark.Encounter = Encounter;
        mark.Primary = true;
        mark.Job = unit.Job;
        mark.Right = right;
        npc.value = 0;
        npc.timeLeft = Math.Max(npc.timeLeft, 1200);
        var stats = ContractWaveRoster.Stats(Stage, Wave, unit.Job, npc.lifeMax, npc.defense);
        npc.lifeMax = npc.life = stats.Life;
        npc.defDefense = npc.defense = stats.Defense;
        npc.netUpdate = true;
        CreateSparks(feet + new Vector2(0,-17), new Color(209, 113, 64), 7, 2f);
        return true;
    }

    internal static float DamageScale(int raw) => ContractWaveRoster.DamageScale(Stage, Wave, raw, Level(1));
    internal static bool Owns(int encounter) => Active && Encounter == encounter;
    internal static void Killed(NPC npc, ContractNpc mark)
    {
        if (!Owns(mark.Encounter) || !mark.Primary || mark.Resolved) return;
        mark.Resolved = true;
        Cleared++; Kills++;
    }
    internal static void March(NPC npc, ContractNpc mark)
    {
        if (!Owns(mark.Encounter) || !mark.Primary || mark.Resolved || npc.life <= 0) return;
        var p = Main.player[Owner];
        Vector2 delta = p.Center - npc.Center;
        float stride = ContractRules.March(Level(3));
        float speed = (mark.Job == ContractRules.Runner ? 3.42f : mark.Job == ContractRules.Elite ? 2.52f : 2.69f) * stride;
        float distance = delta.Length();
        // Preserve each creature's attack AI inside its natural engagement
        // range. Outside it, nudge enemies toward the player, not a pedestal.
        bool acquire = distance > (mark.Job == ContractRules.Shooter ? 290f : mark.Job == ContractRules.Flyer ? 160f : 100f);
        bool floating = npc.noGravity || mark.Job == ContractRules.Flyer;
        if (acquire)
        {
            if (floating)
                npc.velocity = Vector2.Lerp(npc.velocity, delta.SafeNormalize(Vector2.UnitY) * speed, .10f);
            else
            {
                float desired = Math.Sign(delta.X) * speed;
                if (Math.Abs(delta.X) > 26f)
                    npc.velocity.X = MathHelper.Lerp(npc.velocity.X, desired, .15f);
                if (npc.collideX && npc.collideY)
                    npc.velocity.Y = -5.6f * stride;
            }
        }

        // If ground types have no path to a player hovering indefinitely,
        // let them launch an occasional catch-up jump, never turn them all
        // into flying clones. Flyers and ranged types keep their own AI.
        if (mark.BestDistance == 0 || mark.BestDistance - distance >= 16 || distance < 115)
        { mark.BestDistance = distance; mark.Stuck = 0; }
        else if (++mark.Stuck > 175)
        {
            mark.BestDistance = distance;
            mark.Stuck = 0;
            if (!floating && npc.collideY && delta.Y < -70f && Math.Abs(delta.X) < 240f)
                npc.velocity = new Vector2(Math.Clamp(delta.X / 40f, -7f, 7f), -Math.Min(11f + Stage, 14f));
        }
        npc.timeLeft = Math.Max(npc.timeLeft, 360);
    }

    internal static void DeferDeath() => outcome = "Death";

    private static void GiveReward(Player p)
    {
        int stage = pendingPlan.stage;
        int risk = ContractRules.Score(pendingPlan.selection);
        var account = p.GetModPlayer<ContractAccount>();
        int gold = ContractRules.CoinGold(stage, risk, arrivalHealth);
        int count = ContractRules.Relics(risk);
        var options = new List<ModItem>(ContractRules.Collectibles(stage));
        var names = new List<string>();
        var source = p.GetSource_Misc("ContractDefenseReward");
        for (int i = 0; i < count && options.Count > 0; i++)
        {
            var fresh = options.FindAll(item => !account.Seen.Contains(item.Name));
            var pool = fresh.Count > 0 ? fresh : options;
            var item = pool[Main.rand.Next(pool.Count)];
            options.Remove(item);
            account.Seen.Add(item.Name);
            p.QuickSpawnItem(source, item.Type);
            names.Add(Lang.GetItemNameValue(item.Type));
        }
        int platinum = gold / 100, goldCoins = gold % 100;
        if (platinum > 0) p.QuickSpawnItem(source, ItemID.PlatinumCoin, platinum);
        if (goldCoins > 0) p.QuickSpawnItem(source, ItemID.GoldCoin, goldCoins);
        account.DefenseBest[stage] = Math.Max(account.DefenseBest[stage], risk + 1);
        Notify("Reward", gold, string.Join(" / ", names));
        CreateSparks(p.Center, Color.Gold, 25, 5);
        SoundEngine.PlaySound(SoundID.Item29, p.Center);
    }

    private static void Complete()
    {
        if (!Active || completedWaves != ContractRules.Waves(Stage) || Spawned != Planned || Planned != Cleared)
            return;
        PrepareReturn(null, true);
        RequestReturn();
    }

    internal static void Stop(string reason)
    {
        if (!Active) return;
        PrepareReturn(reason ?? "Abandon", false);
        RequestReturn();
    }

    private static void RequestReturn()
    {
        returnRetryDelay = 90;
        if (!ContractPocketBridge.InContract() || !ContractPocketBridge.Available || !ContractPocketBridge.Exit())
        {
            if (!retryReturn) Notify("PocketFailed");
            earnedReward = false;
            outcome ??= "PocketFailed";
            retryReturn = ContractPocketBridge.InContract();
            return;
        }
        retryReturn = false;
    }

    private static void PrepareReturn(string reason, bool canPay)
    {
        var p = Main.LocalPlayer;
        arrivalHealth = Math.Clamp(p.statLife / (float)Math.Max(1, p.statLifeMax2), 0f, 1f);
        earnedReward = canPay;
        outcome = reason;
        returnObserved = false;
        retryReturn = false;
        transit = Transit.Returning;
        int id = Encounter;
        Active = false;
        if (id != 0) ClearActors(id);
        Reset();
    }

    private static void ClearTransit()
    {
        transit = Transit.None;
        earnedReward = returnObserved = retryReturn = false;
        returnRetryDelay = 0;
        outcome = null;
        homeWorld = arenaWorld = default;
        homePlayer = null;
        homePosition = default;
        arrivalHealth = 0;
        pendingPlan = default;
    }

    private static void ClearActors(int id)
    {
        foreach (NPC npc in Main.ActiveNPCs)
            if (npc.GetGlobalNPC<ContractNpc>().Encounter == id) npc.active = false;
        foreach (Projectile shot in Main.ActiveProjectiles)
            if (shot.GetGlobalProjectile<ContractProjectile>().Encounter == id) shot.active = false;
    }
    private static void Reset()
    {
        Active = false; Owner = -1;
        Encounter = Stage = Risk = Wave = BreakTicks = Planned = Spawned = Cleared = Kills = 0;
        tags = waveAge = step = completedWaves = 0;
    }

    private static void CreateSparks(Vector2 center, Color color, int count, float speed)
    {
        for (int i = 0; i < count; i++)
        {
            Vector2 velocity = Main.rand.NextVector2Circular(speed, speed) - Vector2.UnitY * .35f;
            Dust.NewDustPerfect(center, DustID.TintableDustLighted, velocity, 70, color, 1.14f).noGravity = true;
        }
    }
    private static void Notify(string key, params object[] args) => Main.NewText(ContractRules.Text(key,args), new Color(255,191,103));
}

public sealed class ContractNpc : GlobalNPC
{
    public override bool InstancePerEntity => true;
    internal int Encounter, Stuck;
    internal byte Job;
    internal bool Primary, Resolved, Right;
    internal float BestDistance;
    public override void SetDefaults(NPC npc)
    {
        Encounter = Stuck = 0; Job = 0; Primary = Resolved = Right = false; BestDistance = 0;
    }
    public override void OnSpawn(NPC npc, IEntitySource source)
    {
        if (!ContractRun.Active || source is not EntitySource_Parent parent) return;
        if (parent.Entity is NPC origin) Encounter = origin.GetGlobalNPC<ContractNpc>().Encounter;
        else if (parent.Entity is Projectile shot) Encounter = shot.GetGlobalProjectile<ContractProjectile>().Encounter;
        if (ContractRun.Owns(Encounter)) npc.value = 0;
    }
    public override void EditSpawnRate(Player player, ref int spawnRate, ref int maxSpawns)
    {
        if (ContractRun.Active) maxSpawns = 0;
    }
    public override bool CheckActive(NPC npc) => !ContractRun.Owns(Encounter);
    public override bool PreKill(NPC npc)
    {
        if (!ContractRun.Owns(Encounter)) return true;
        ContractRun.Killed(npc, this);
        return false; // suppress normal drops and defeat flags; only a successful extraction pays
    }
    public override void PostAI(NPC npc) => ContractRun.March(npc, this);
    public override void ModifyIncomingHit(NPC npc, ref NPC.HitModifiers modifiers)
    {
        if (ContractRun.Owns(Encounter)) modifiers.FinalDamage *= ContractRules.Resistance(ContractRun.Level(0));
    }
    public override void ModifyHitPlayer(NPC npc, Player target, ref Player.HurtModifiers modifiers)
    {
        if (ContractRun.Owns(Encounter) && target.whoAmI == ContractRun.Owner)
            modifiers.SourceDamage *= ContractRun.DamageScale(npc.damage);
    }
}

public sealed class ContractProjectile : GlobalProjectile
{
    public override bool InstancePerEntity => true;
    internal int Encounter;
    public override void SetDefaults(Projectile entity) => Encounter = 0;
    public override void OnSpawn(Projectile projectile, IEntitySource source)
    {
        if (!ContractRun.Active || source is not EntitySource_Parent parent) return;
        if (parent.Entity is NPC origin) Encounter = origin.GetGlobalNPC<ContractNpc>().Encounter;
        else if (parent.Entity is Projectile shot) Encounter = shot.GetGlobalProjectile<ContractProjectile>().Encounter;
    }
    public override void ModifyHitPlayer(Projectile projectile, Player target, ref Player.HurtModifiers modifiers)
    {
        if (ContractRun.Owns(Encounter) && target.whoAmI == ContractRun.Owner)
            modifiers.SourceDamage *= ContractRun.DamageScale(projectile.damage);
    }
}

