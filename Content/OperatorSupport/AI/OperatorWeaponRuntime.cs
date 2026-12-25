using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Microsoft.Xna.Framework;
using ArknightsMod.Content.Items.Weapons;
using ArknightsMod.Content.Items.Weapons.Medic;
using ArknightsMod.Content.Items.Weapons.Charged;
using ArknightsMod.Content.Items.Weapons.Sniper.Archers;
using ArknightsMod.Content.Items.Weapons.Sniper.Exusiai;
using ArknightsMod.Content.Items.Weapons.Sniper.Fiammetta;
using ArknightsMod.Content.Projectiles.Sniper.Fiammetta;
using ArknightsMod.Content.Projectiles.Charged;
using ArknightsMod.Content.Projectiles.Sniper.Typhon;
using ArknightsMod.Content.Items.Weapons.Specialist.Rope;
using ArknightsMod.Content.Projectiles.Sniper.Exusiai;
using ArknightsMod.Content.Projectiles.Sniper.Crossbows;
using ArknightsMod.Content.Projectiles.Vanguard.StandardBearers;
using ArknightsMod.Content.Items.Weapons.Guard.Blaze;
using ArknightsMod.Content.Items.Weapons.Guard.Chen;
using ArknightsMod.Content.Items.Weapons.Guard.Entelechia;
using ArknightsMod.Content.Items.Weapons.Guard.Oblivionis;
using ArknightsMod.Content.Items.Weapons.Sniper.Wisadel;
using ArknightsMod.Content.Projectiles.Sniper.Wisadel;
using ArknightsMod.Content.Items.Weapons.Supporter.Deepcolor;
using ArknightsMod.Content.Items.Weapons.Supporter.Magallan;
using ArknightsMod.Content.Projectiles.Defender;
using ArknightsMod.Content.Projectiles.Supporter.Deepcolor;
using ArknightsMod.Content.Projectiles.Supporter.Magallan;
using ArknightsMod.Content.Projectiles.Vanguard.Spears;
using ArknightsMod.Players;
using ArknightsMod.Systems.Gameplay.Skill;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.GameInput;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.OperatorSupport;

/// <summary>
/// Uses MoreAIPlayer's virtual-input approach: each deployed operator uses the real registered
/// weapon in its own Player state. ItemCheck and the native projectile update run in a local,
/// exception-safe input scope. No synthetic Player identities are sent over the network.
/// </summary>
internal sealed partial class OperatorWeaponRuntime : IDisposable
{
    private static readonly Dictionary<int, OperatorWeaponRuntime> BySlot = new();
    private static readonly Dictionary<int, int> AmmoTypes = new();
    private Player fighter, original;
    private readonly Item defaultAmmo = new();
    private int ammoProfileId;
    private int actorOwner = -1, actorIndex = -1, actorIdentity, itemType;
    private Vector2 aim;
    private NPC aimTarget;
    private Vector2 aimSample;
    private int aimType;
    private bool aimReady;
    private bool offenseAllowed;
    private readonly OperatorAim tracking = new();
    private readonly OperatorAimFeedback feedback = new();

    internal static OperatorAimFeedback.Round RegisterStraightRound(Projectile shot) =>
        TryResolve(shot.owner, out var runtime) && runtime.aimReady &&
        OperatorAimFeedback.IsFastDirect(runtime.fighter.HeldItem) && !runtime.chargeEnabled
        ? runtime.feedback.Register(shot, runtime.aimTarget) : null;

    internal static bool AllowsAutonomousAttack(int slot) =>
        !TryResolve(slot, out var runtime) || runtime.offenseAllowed;

    internal static NPC TargetAtLaunch(int slot) =>
        TryResolve(slot, out var runtime) && runtime.aimReady && runtime.aimTarget is { } npc && FieldOperator.IsHostile(npc)
            ? npc : null;

    internal float ActiveWallSkillRange => fighter != null && OperatorWeaponTerrain.WallChargeActive(fighter, fighter.HeldItem)
        ? OperatorWeaponTerrain.AmbrielWallReach : 0f;

    private Vector2 NativePoint(Player owner, NPC target, Item held, float reach, bool contact, bool charge = false)
    {
        tracking.Observe(target);
        var state = fighter.GetModPlayer<WeaponPlayer>();
        bool directFiammetta = held.ModItem is FiammettaHandCannon && state.Skill == 1 &&
            OperatorSkillSettings.AttackInput(owner, ammoProfileId) == OperatorAttackInput.Right && state.StockCount > 0;
        if (OperatorAim.IsMortar(held) && !directFiammetta)
            return tracking.MortarPoint(target, fighter.MountedCenter, fighter.gravDir, reach);
        Item ammo = OperatorAmmoLoadout.ForNativeUse(owner, ammoProfileId, held);
        if (ammo == null && held.useAmmo > 0)
        {
            RestockDefaultAmmo(held, held.useAmmo);
            ammo = defaultAmmo;
        }
        float speed = directFiammetta ? 18f : OperatorAim.NativeSpeed(held, ammo);
        // Full rifle charge releases an instantaneous laser, not a traveling bullet.
        if (charge && held.ModItem is ChargedOperatorWeapon) speed = 0f;
        bool through = OperatorWeaponTerrain.WallRange(held) > 0 ||
            OperatorWeaponTerrain.WallChargeActive(fighter, held);
        int misses = 0;
        if (!charge && OperatorAimFeedback.UsesFeedback(held, ammo))
        {
            misses = feedback.Misses;
            if (feedback.MeasuredSpeed > 0 && Math.Abs(feedback.MeasuredSpeed - speed) < speed * .25f)
                speed = feedback.MeasuredSpeed;
        }
        return tracking.DirectPoint(target, fighter.MountedCenter, reach, speed, contact, through, misses);
    }
    private readonly TriggersPack controls = new();
    private readonly Item cursor = new();
    internal const int DefaultSummonCount = 3;
    private bool primary, guard, right, skillPulse, nativeDashHeld;
    private OperatorTactic tactic;
    private bool chargeEnabled, chargeCanAct;
    private float chargeReach;
    private int chargeTargetIndex = -1;
    private int recovery, skillRetry, lastPreference = -1, summonRetry, nextTrigger;

    internal bool IsNativeGuarding => fighter != null && DefenderHoldout.Find(fighter)?.Guarding == true;

    internal void NotifyGuardIntercept()
    {
        if (fighter == null) return;
        // A real interception supplies a defensive charge opportunity without hurting the operator.
        using var scope = new ExecutionScope(this);
        fighter.GetModPlayer<WeaponPlayer>().TryHurtCharge();
    }

    internal static bool SyntheticSkillHeld(Player player) =>
        TryResolve(player?.whoAmI ?? -1, out var runtime) && ReferenceEquals(runtime.fighter, player) && runtime.skillPulse;

    internal static bool TryGetNativeDashHeld(Player player, out bool held)
    {
        held = false;
        if (!TryResolve(player?.whoAmI ?? -1, out var runtime) || !ReferenceEquals(runtime.fighter, player))
            return false;
        held = runtime.nativeDashHeld;
        return true;
    }

    internal Player Performer => fighter;
    internal Vector2 PerformanceAim => aim;
    internal static AdvancedPerformance Performance(int owner)
    {
        if (!TryResolve(owner, out var runtime) || (uint)runtime.actorIndex >= Main.maxProjectiles) return null;
        var body = Main.projectile[runtime.actorIndex];
        return body.active && body.identity == runtime.actorIdentity && body.owner == runtime.actorOwner
            && body.ModProjectile is FieldOperator op ? op.Presentation : null;
    }

    internal bool IsUsing => fighter != null && (primary || fighter.itemAnimation > 0);
    // Read actual native presentation state, not the AI's attempt to press fire.
    internal bool IsPresentingWeapon => fighter != null && (HasHoldout || fighter.itemAnimation > 0 ||
        fighter.channel && fighter.HeldItem.channel && (fighter.controlUseItem || fighter.controlUseTile));
    internal Item SignatureItem => fighter?.HeldItem;
    internal float SignatureScale(Item signature, Player visual) =>
        (fighter ?? visual).GetAdjustedItemScale(signature);
    // Liberators draw their own sheathed blade even between casts. Do not draw
    // a second inventory icon on the back of the native actor.
    internal bool HasHoldout => fighter != null &&
        (fighter.HeldItem.ModItem is global::ArknightsMod.Content.Items.Weapons.Guard.Liberator.LiberatorWeapon ||
         (uint)fighter.heldProj < Main.maxProjectiles &&
         Main.projectile[fighter.heldProj] is { active: true } p && p.owner == fighter.whoAmI
         && !IsRestingHoldout(p));

    private bool IsRestingHoldout(Projectile projectile) => projectile.ModProjectile switch
    {
        ExusiaiVectorHoldout vector => !(fighter.controlUseItem || fighter.itemAnimation > 0
            || vector.ReleasingShot),
        StandardBearerHoldout flag => flag.Idle,
        DreadnoughtDrawnBlade => fighter.itemAnimation <= 0 && !fighter.controlUseItem && !fighter.controlUseTile,
        _ => false,
    };

    internal static bool HideIdleCarryProjectile(Projectile projectile) =>
        projectile.ModProjectile is ExusiaiVectorHoldout or StandardBearerHoldout or DreadnoughtDrawnBlade
        && TryResolve(projectile.owner, out var runtime)
        && runtime.IsRestingHoldout(projectile);
    internal static bool Available => Main.netMode == NetmodeID.SinglePlayer && !Main.dedServ;
    internal static bool IsSurrogate(Player player) => TryResolve(player?.whoAmI ?? -1, out var runtime) &&
        ReferenceEquals(runtime.fighter, player);
    internal static bool IsWeaponProjectile(Projectile projectile) =>
        projectile != null && TryResolve(projectile.owner, out _);
    internal static bool TryGetOwner(int slot, out Player owner)
    {
        owner = null;
        if (!TryResolve(slot, out var runtime) || (uint)runtime.actorOwner >= Main.maxPlayers) return false;
        owner = Main.player[runtime.actorOwner];
        return owner is { active: true };
    }

    internal static int ProfileIdFor(Player fighter) =>
        fighter != null && TryResolve(fighter.whoAmI, out var runtime) ? runtime.ammoProfileId : 0;

    private static bool TryResolve(int slot, out OperatorWeaponRuntime runtime)
    {
        runtime = null;
        return Available && BySlot.TryGetValue(slot, out runtime) &&
            ReferenceEquals(Main.player[slot], runtime.fighter);
    }

    private bool Attach(Projectile actor, Player owner, OperatorProfile profile)
    {
        if (fighter != null) return true;
        // Unlinked companion builds allocate from the high end and cannot see
        // dormant operator actors. Keep the two pools apart when both mods run.
        bool lowFirst = !PhantomLink.Enabled && ModLoader.HasMod("MoreAIPlayer");
        for (int index = 0; index < Main.maxPlayers; index++)
        {
            int slot = lowFirst ? index : Main.maxPlayers - 1 - index;
            if (slot == Main.myPlayer || BySlot.ContainsKey(slot) || Main.player[slot].active ||
                PhantomLink.IsReservedSlot(slot)) continue;
            bool occupied = false;
            foreach (Projectile projectile in Main.ActiveProjectiles)
                if (projectile.owner == slot) { occupied = true; break; }
            if (occupied) continue;
            var candidate = new Player()
            {
                whoAmI = slot, selectedItem = 0, direction = owner.direction, gravDir = owner.gravDir,
                name = Terraria.Localization.Language.GetTextValue(profile.NameKey),
                team = owner.team, releaseUseItem = true, heldProj = -1,
            };
            PhantomLink.MarkExternalActor(candidate);
            candidate.inventory[0] = new Item(profile.WeaponType);
            controls.Initialize();
            actorOwner = owner.whoAmI;
            ammoProfileId = profile.Id;
            actorIndex = actor.whoAmI;
            actorIdentity = actor.identity;
            itemType = profile.WeaponType;
            original = Main.player[slot];
            fighter = candidate;
            Main.player[slot] = fighter;
            BySlot[slot] = this;
            return true;
        }
        return false;
    }

    internal void Tick(Projectile actor, Player owner, OperatorProfile profile, NPC target, bool canAttack, bool wantsGuard = false, Vector2? guardAim = null, bool canStartCharge = false, NPC alert = null, bool allowOffense = true, int fieldFacing = 1)
    {
        if (!Available || !Attach(actor, owner, profile)) return;
        bool sentry = actor.sentry;
        offenseAllowed = allowOffense;
        fighter.velocity = actor.velocity;
        // MountedCenter uses a fixed 21 px offset. Keep the native weapon proxy
        // player-sized so melee hitboxes line up with the middle of the sentry.
        fighter.width = sentry ? Player.defaultWidth : actor.width;
        fighter.height = sentry ? Player.defaultHeight : actor.height;
        fighter.Center = actor.Center;
        fighter.gravDir = sentry || owner.gravDir >= 0f ? 1f : -1f;
        fighter.direction = fieldFacing < 0 ? -1 : 1;
        fighter.wet = actor.wet;
        // A nonzero life value is required by native ItemCheck. The sentry itself
        // has no life or defense and the transient input proxy cannot be targeted.
        fighter.statLife = fighter.statLifeMax2 = 100;
        // Some native spells debit a flat amount rather than using item mana hooks.
        // Refill the isolated actor before every native tick; no Mana Flower or potions.
        fighter.statMana = fighter.statManaMax = fighter.statManaMax2 = 1_000_000;
        fighter.heldProj = -1;
        fighter.dead = false;
        fighter.noItems = false;
        // This is an unarmoured separate Player. Do not copy equipment, prefixes, or class stats.
        // Followers inherit half the best class bonus on hit. Sentries inherit full summon
        // stats once at the weapon source, including attacks that strike directly.
        fighter.statDefense = default;
        fighter.endurance = 0f;
        fighter.slotsMinions = 0f;

        if (fighter.HeldItem.type != itemType) fighter.inventory[0] = new Item(itemType);
        Item held = fighter.HeldItem;
        // Terraria recalculates sentry damage from originalDamage and the owner's
        // current summon bonuses before AI. Native skills then apply their ratios.
        if (sentry) held.damage = Math.Max(1, actor.damage);
        if (OperatorTargeting.IsSaw(held)) held.axe = 0; // Follower copy only; no cutting tiles.
        ResetCombatBonuses(DamageClass.Generic);
        ResetCombatBonuses(DamageClass.Melee);
        ResetCombatBonuses(DamageClass.Ranged);
        ResetCombatBonuses(DamageClass.Magic);
        ResetCombatBonuses(DamageClass.Summon);
        ResetCombatBonuses(DamageClass.Throwing);
        ResetCombatBonuses(held.DamageType);
        // The surrogate never runs Player.ResetEffects, which restores native whip reach.
        if (held.ModItem is RopeClaw) fighter.whipRangeMultiplier = 1f;
        aimTarget = target;
        aimSample = target?.Center ?? default;
        aimType = target?.type ?? -1;
        aimReady = allowOffense && canAttack && FieldOperator.IsHostile(target);
        fighter.MinionAttackTargetNPC = aimReady ? target.whoAmI : -1;
        feedback.Update(OperatorAimFeedback.IsFastDirect(held) ? target : null, aimReady);
        bool shortContact = profile.Reach < 160 && profile.Attack is OperatorAttack.Blade or OperatorAttack.Shield;
        float reach = held.ModItem is global::ArknightsMod.Content.Items.Weapons.Phalanx.PhalanxStaff staff
            ? global::ArknightsMod.Content.Projectiles.Phalanx.PhalanxWave.BaseRadius(staff.Tier) : profile.Reach;
        reach = Math.Max(reach, Math.Max(ActiveWallSkillRange, OperatorWeaponTerrain.WallRange(held)));
        if (OperatorAim.IsMortar(held)) reach = 626f;
        if (held.ModItem is global::ArknightsMod.Content.Items.Weapons.BlastCasters.BlastCasterWeapon blast)
            reach = global::ArknightsMod.Content.Items.Weapons.BlastCasters.BlastCasterRules.FlameReach(blast.Kind);
        // Keep an idle/withdrawn actor's arbitrary stance separate from a valid firing cursor.
        aim = aimReady ? NativePoint(owner, target, held, reach, shortContact)
            : target?.Center ?? alert?.Center ?? (actor.Center + new Vector2(fighter.direction * 160f, 0f));
        if (!aimReady) tracking.Observe(target);
        guard = wantsGuard;
        if (guard && guardAim.HasValue) aim = guardAim.Value;
        if ((aimReady || guard && guardAim.HasValue) && Math.Abs(aim.X - actor.Center.X) > 7f)
            fighter.direction = aim.X >= actor.Center.X ? 1 : -1;

        bool healing = OperatorMedicalSupport.IsDedicatedMedic(held);
        Entity patient = healing ? OperatorMedicalSupport.FindPatient(owner, actor.Center, held, profile.Id) : null;
        if (patient != null && !guard)
        {
            aim = patient.Center;
            if (Math.Abs(aim.X - actor.Center.X) > 1f) fighter.direction = aim.X >= actor.Center.X ? 1 : -1;
        }
        bool healOwner = patient != null;
        bool attackTarget = aimReady;
        skillPulse = false;
        if (skillRetry > 0) skillRetry--;
        if (summonRetry > 0) summonRetry--;
        if (nextTrigger > 0) nextTrigger--;
        bool resting = recovery > 0;
        if (resting) { recovery--; guard = false; }
        bool wantsAlternate = OperatorSkillSettings.AttackInput(owner, profile.Id) == OperatorAttackInput.Right;
        chargeEnabled = allowOffense && wantsAlternate && (held.ModItem is ChargedOperatorWeapon { Melee: false } || ArcherCharge.Supports(held));
        chargeCanAct = canStartCharge && !resting && !guard;
        bool plannedWallSkill = OperatorWeaponTerrain.WallSkillPlanned(owner, profile.Id, held);
        NPC plannedTarget = plannedWallSkill ? target ?? alert : null;
        bool prepareWallSkill = allowOffense && plannedTarget != null && Vector2.DistanceSquared(actor.Center, plannedTarget.Center) <=
            OperatorWeaponTerrain.AmbrielWallReach * OperatorWeaponTerrain.AmbrielWallReach;
        chargeReach = plannedWallSkill || ActiveWallSkillRange > 0f ? OperatorWeaponTerrain.AmbrielWallReach : profile.Reach;
        Projectile chargeHoldout = null;
        bool releasePrimary = false;
        Array.Clear(fighter.ownedProjectileCounts);
        foreach (Projectile shot in Main.ActiveProjectiles)
            if (shot.owner == fighter.whoAmI && (uint)shot.type < fighter.ownedProjectileCounts.Length)
            {
                fighter.ownedProjectileCounts[shot.type]++;
                if (shot.minion) fighter.slotsMinions += shot.minionSlots;
                if (ChargeProgress(shot, held, out _)) chargeHoldout = shot;
                // These two left-click attacks fire only on button release.
                if (shot.ModProjectile is TyphonDraw && shot.ai[1] >= 72f ||
                    actor.ModProjectile is FieldOperator { Presentation: not null } &&
                    shot.ModProjectile is global::ArknightsMod.Content.Projectiles.Guard.Crusher.CrusherHeldBlade
                        { IsCharging: true, ChargeProgress: >= 1f })
                    releasePrimary = true;
            }
        bool chargeButton = false;
        if (chargeEnabled)
        {
            NPC mark = FindChargeTarget(owner, target);
            chargeTargetIndex = mark?.whoAmI ?? -1;
            if (mark != null) aim = NativePoint(owner, mark, held, chargeReach, false, charge: true);
            NPC watch = plannedTarget ?? alert;
            bool precharge = watch != null && Vector2.DistanceSquared(actor.Center, watch.Center) <=
                MathF.Max(chargeReach + 135f, 860f) * MathF.Max(chargeReach + 135f, 860f);
            if (chargeHoldout == null) chargeButton = (mark != null || precharge) && chargeCanAct;
            else if (mark == null && !precharge)
            {
                using var cancel = new ExecutionScope(this);
                chargeHoldout.Kill(); // no native release, ammunition use or residual attack
                chargeHoldout = null;
            }
            else if (ChargeProgress(chargeHoldout, held, out float progress))
                chargeButton = progress < 1f || mark == null || !chargeCanAct;
        }
        else chargeTargetIndex = -1;
        tactic = OperatorTactics.Preference(owner, profile.Id);
        bool permitAttack = OperatorTactics.CanRelease(fighter, held.ModItem, tactic);
        var lance = fighter.GetModPlayer<VanguardSpearPlayer>().ActiveCharge;
        bool activeCharge = lance?.Projectile.active == true;
        bool startCharge = !sentry && allowOffense && tactic == OperatorTactic.DashPriority && !activeCharge && !resting && !guard
            && canStartCharge && fighter.itemAnimation <= 0 && fighter.itemTime <= 0
            && nextTrigger == 0 && OperatorTactics.CanStartLance(fighter, held.ModItem, target);
        bool holdCharge = allowOffense && activeCharge && tactic == OperatorTactic.DashPriority && target is { active: true }
            && Vector2.DistanceSquared(actor.Center, owner.Center) < 580f * 580f
            && (lance.Projectile.ai[1] < 6f || Vector2.Dot(target.Center - fighter.Center,
                lance.Projectile.velocity.SafeNormalize(Vector2.UnitX)) > -96f);
        bool deploying = PlanSummon(held, out bool alternate, out bool summonerOnly) && allowOffense;
        alternate &= allowOffense;
        int actionSkill = OperatorSkillSettings.AlternateSkill(held.ModItem);
        var nativeSkills = fighter.GetModPlayer<WeaponPlayer>();
        bool skillAlternate = wantsAlternate && actionSkill != 0 &&
            nativeSkills.SkillActive && nativeSkills.Skill == actionSkill - 1;
        alternate |= startCharge || skillAlternate && attackTarget;
        int summonCapacity = summonerOnly || held.ModItem is DeepcolorSketch ? DefaultSummonCount : 1;
        fighter.maxMinions = summonCapacity;
        fighter.maxTurrets = summonCapacity;
        if (summonerOnly && ContentSamples.ProjectilesByType.TryGetValue(held.shoot, out Projectile baseline))
            fighter.maxMinions = Math.Max(DefaultSummonCount, (int)MathF.Ceiling(DefaultSummonCount * baseline.minionSlots));
        if (deploying && !guard && (target == null || summonerOnly))
            aim = actor.Center + new Vector2(fighter.direction * 44f, -42f * fighter.gravDir);
        bool fire = !resting && !guard && (deploying || (!summonerOnly && (healing ? healOwner : attackTarget)));
        fire = !activeCharge && !chargeEnabled && (startCharge || permitAttack && fire);
        bool switchCannon = allowOffense && held.ModItem is WisadelCannon && ConfigureWisadel(owner, profile, target, ref fire);
        bool pressToUse = alternate || summonerOnly || !held.autoReuse && !held.channel;
        bool freshPress = fire && pressToUse && fighter.itemAnimation <= 0 && fighter.itemTime <= 0 && nextTrigger == 0;
        if (freshPress)
        {
            // Player.Update normally rearms this edge outside ItemCheck. Our isolated player
            // does not run that outer loop, so rearm deliberately between native item uses.
            fighter.releaseUseItem = true;
            nextTrigger = 3;
        }
        else if (!fire)
            fighter.releaseUseItem = true;
        nativeDashHeld = !resting && !guard && (holdCharge || freshPress && startCharge);
        right = chargeButton || !resting && (guard || (freshPress && alternate) || switchCannon || nativeDashHeld);
        primary = fire && (!pressToUse || freshPress);
        if (releasePrimary) primary = false;
        fighter.controlUseItem = primary;
        fighter.controlUseTile = right;
        fighter.controlThrow = false;
        // Vanilla promotes 1 to an active right-click use; 2 is cleared when the animation is idle.
        if (freshPress && alternate) fighter.altFunctionUse = 1;
        else if (fighter.itemAnimation <= 0) fighter.altFunctionUse = 0;
        controls.Reset();
        controls.Current.MouseLeft = primary && !alternate;
        controls.Current.MouseRight = right;
        controls.Update();
        if (resting) { fighter.slotsMinions = 0f; fighter.numMinions = 0; return; }
        try
        {
            using var scoped = new ExecutionScope(this);
            using var ammunition = RestockAmmo(held);
            Mod ownMod = ModContent.GetInstance<OperatorNativeCombatSystem>().Mod;
            // The same mod's player extensions maintain live skill timers, stance, and magazine
            // state. Never run a full Player.Update: it would simulate a second controllable
            // player (tile interactions, pickup, damage, camera, and save data).
            BeginSkillFrame(owner, profile, nativeSkills, sentry);
            foreach (ModPlayer state in fighter.ModPlayers)
                if (state.Mod == ownMod) state.ResetEffects();
            foreach (ModPlayer state in fighter.ModPlayers)
                if (state.Mod == ownMod) state.PreUpdate();
            TickBuffs();
            ConfigureSkill(owner, profile, held, !startCharge && !activeCharge && (chargeHoldout == null || plannedWallSkill && chargeTargetIndex < 0) && permitAttack && (healOwner || !healing && (attackTarget || chargeTargetIndex >= 0 || prepareWallSkill || guard && allowOffense)), deploying);
            if (held.ModItem is WisadelCannon && !allowOffense)
                fighter.GetModPlayer<WisdelProbePlayer>().channelTimer = 0; // cease fire without triggering the native release shot
            if (allowOffense && held.ModItem is OblivionisSword oblivionis)
                ConfigureOblivionis(owner, profile, oblivionis, target);
            if (skillPulse)
                foreach (ModPlayer state in fighter.ModPlayers)
                    if (state.Mod == ownMod) state.ProcessTriggers(controls.Current);
            ItemLoader.UpdateInventory(held, fighter);
            if (chargeEnabled && chargeHoldout?.ModProjectile is ChargedOperatorHoldout)
            {
                // Scoped rifle alternate fire can still follow its owner, but at a controlled pace.
                // Leave vertical motion alone, and never reduce running velocity for unscoped fire.
                float scopedSpeed = MathF.Max(2.4f, MathF.Max(owner.maxRunSpeed, owner.accRunSpeed) * .45f);
                actor.velocity.X = fighter.velocity.X = Math.Clamp(actor.velocity.X, -scopedSpeed, scopedSpeed);
            }
            // Alternate deployment is an explicit native use attempt; don't send the player's
            // real input, inventory, or modifier keys into it.
            if (!sentry && activeCharge)
            {
                // Step the actual collision-aware native lance movement. The normal AI's
                // left/right motion is replaced for this frame, not applied as a second dash.
                lance.ApplyMovement(fighter);
                if (nativeDashHeld || lance.Projectile.active) actor.velocity = fighter.velocity;
            }
            fighter.ItemCheck();
            foreach (ModPlayer state in fighter.ModPlayers)
                if (state.Mod == ownMod && state is not OperatorSquad)
                    state.PostUpdate();
            FinishSkillFrame(nativeSkills);
        }
        catch (Exception ex)
        {
            if (recovery == 0)
                ModContent.GetInstance<OperatorNativeCombatSystem>().Mod.Logger.Warn(
                    $"Native operator weapon {held.type} failed in its isolated player context; retrying.", ex);
            recovery = 120;
            primary = right = guard = skillPulse = nativeDashHeld = false;
            fighter.controlUseItem = fighter.controlUseTile = fighter.channel = false;
            fighter.releaseUseItem = true;
            fighter.itemTime = fighter.itemAnimation = 0;
        }
        finally
        {
            // ItemCheck needs the current census, but the next native projectile loop adds each
            // minion again as Terraria normally does after Player.Update clears this accumulator.
            fighter.slotsMinions = 0f;
            fighter.numMinions = 0;
        }
    }

    private void ResetCombatBonuses(DamageClass damageClass)
    {
        fighter.GetDamage(damageClass) = StatModifier.Default;
        fighter.GetAttackSpeed(damageClass) = 1f;
        fighter.GetCritChance(damageClass) = 0f;
    }

    private static bool ChargeProgress(Projectile shot, Item weapon, out float progress)
    {
        if (shot.ModProjectile is ChargedOperatorHoldout rifle && rifle.IsSniperCharging(weapon))
        {
            progress = rifle.Completion;
            return true;
        }
        if (ArcherCharge.Supports(weapon) && shot.ModProjectile is TyphonMagazine bow)
        {
            progress = bow.TotalLoadProgress;
            return true;
        }
        progress = 0;
        return false;
    }

    private NPC FindChargeTarget(Player owner, NPC preferred = null)
    {
        if (!chargeCanAct) return null;
        bool passes = OperatorWeaponTerrain.WallChargeActive(fighter, fighter.HeldItem);
        bool sentry = Main.projectile[actorIndex].sentry;
        float radius = sentry ? chargeReach : MathF.Max(OperatorTargeting.ViewRadius(), chargeReach + 190f);
        Vector2 origin = sentry ? fighter.Center : owner.Center;
        bool Nearby(NPC npc) => npc is { active: true, friendly: false } &&
            OperatorTargeting.HitboxGap(origin, npc) <= radius * radius;
        bool otherBoss = false;
        foreach (NPC npc in Main.ActiveNPCs)
            if (npc.type != NPCID.DungeonGuardian && FieldOperator.IsHostile(npc) && OperatorTargeting.Boss(npc) &&
                Nearby(npc) && OperatorAim.CanEngage(fighter.MountedCenter, npc, chargeReach, false, fighter.gravDir, passes))
            { otherBoss = true; break; }

        NPC closest = null;
        int tier = int.MaxValue;
        float distance = float.MaxValue;
        foreach (NPC npc in Main.ActiveNPCs)
        {
            if (!Nearby(npc) || !FieldOperator.IsHostile(npc) ||
                !OperatorAim.CanEngage(fighter.MountedCenter, npc, chargeReach, false, fighter.gravDir, passes)) continue;
            int rank = OperatorTargeting.Tier(OperatorTargeting.Boss(npc),
                OperatorTargeting.HardTarget(npc, fighter.HeldItem.damage),
                npc.type == NPCID.DungeonGuardian, otherBoss, ready: true);
            if (rank == int.MaxValue || rank > tier) continue;
            float d = OperatorTargeting.Score(fighter.MountedCenter, owner, npc, sentry);
            if (ReferenceEquals(npc, preferred ?? aimTarget)) d -= radius;
            else if (npc.whoAmI == chargeTargetIndex) d -= 75f;
            if (rank == tier && d >= distance) continue;
            closest = npc; distance = d; tier = rank;
        }
        return closest;
    }

    private bool PlanSummon(Item held, out bool alternate, out bool summonerOnly)
    {
        alternate = held.ModItem is DeepcolorSketch;
        summonerOnly = held.ModItem is MagallanController;
        int type = held.ModItem switch
        {
            DeepcolorSketch => ModContent.ProjectileType<DeepcolorMinion>(),
            _ => held.shoot,
        };
        if (type <= 0 || type >= fighter.ownedProjectileCounts.Length) { alternate = false; return false; }
        // Only actual minion/sentry launchers, not Summon-class damage (e.g. standard bearers).
        if (!alternate && !summonerOnly &&
            ContentSamples.ProjectilesByType.TryGetValue(type, out Projectile shot))
            summonerOnly = held.CountsAsClass(DamageClass.Summon) && (shot.minion || shot.sentry);
        if (!alternate && !summonerOnly || fighter.ownedProjectileCounts[type] >= DefaultSummonCount) { alternate = false; return false; }
        if (held.ModItem is DeepcolorSketch &&
            !fighter.GetModPlayer<DeepcolorSketchPlayer>().CanRedeploy) { alternate = false; return false; }
        return true;
    }

    private bool ConfigureWisadel(Player owner, OperatorProfile profile, NPC target, ref bool fire)
    {
        var mode = fighter.GetModPlayer<WisdelProbePlayer>();
        int choice = OperatorSkillSettings.Preference(owner, profile.Id);
        int selected = choice is 1 or 2 ? choice - 1 :
            target is { active: true } && (target.boss || target.lifeMax >= 500 || Vector2.DistanceSquared(fighter.Center, target.Center) > 290f * 290f) ? 1 : 0;
        if (mode.mode == 1 && (!aimReady || target == null))
        {
            mode.channelTimer = 0; // a native release edge with no firing lane must not launch at idle aim
            fire = false;
        }
        if (mode.mode != selected && mode.modeSwitchCooldown == 0)
        {
            fire = false;
            return true; // The original probe runs its own right-click ModeSwitch.
        }
        // The combined cannon shoots on release, whereas its probe array fires while held.
        if (mode.mode == 1 && mode.channelTimer > Math.Max(1, (int)(fighter.HeldItem.useTime * .7f /
            Math.Max(.1f, fighter.GetTotalAttackSpeed(fighter.HeldItem.DamageType)))))
            fire = false;
        return false;
    }

    private void ConfigureOblivionis(Player owner, OperatorProfile profile, OblivionisSword sword, NPC target)
    {
        int choice = OperatorSkillSettings.Preference(owner, profile.Id);
        int selected = 0;
        if (choice >= 1 && choice <= 5)
            selected = choice - 1;
        else if (target is { active: true })
        {
            selected = target.boss ? 4 :
                Vector2.DistanceSquared(fighter.Center, target.Center) > 165f * 165f ? 2 : 3;
            int near = 0;
            foreach (NPC npc in Main.ActiveNPCs)
                if (npc.CanBeChasedBy() && Vector2.DistanceSquared(npc.Center, target.Center) < 140f * 140f && ++near >= 3)
                { selected = 1; break; }
        }
        if (sword.skills == selected || fighter.itemAnimation > 0) return;
        // Select the same per-item native mode as C would; original HoldItem/Shoot does the attack.
        sword.skills = selected;
        if (selected != 0) global::ArknightsMod.Systems.Gameplay.MujicaFeverSystem.SkillStarted(fighter);
    }

    private void ConfigureSkill(Player owner, OperatorProfile profile, Item held, bool moment, bool deploying)
    {
        if (SquadArts.Mask(profile.Id) != 0)
        {
            UpdateSquadArt(owner, profile, moment && !deploying);
            return;
        }
        if (held.ModItem is not UpgradeWeaponBase native) return;
        var skills = fighter.GetModPlayer<WeaponPlayer>();
        int preference = OperatorSkillSettings.Preference(owner, profile.Id);
        int selected = (preference == 0 && !Main.projectile[actorIndex].sentry
            ? OperatorSkillSettings.DefaultSkill(profile.Id) : preference) - 1;
        // The advanced roster favours signature skills in Auto. Never override a fixed selection.
        if (preference == 0 && Main.projectile[actorIndex].ModProjectile is FieldOperator { Presentation: not null }
            && skills.SkillData.Length > 2 && skills.SkillData[2] != null)
            selected = 2;
        if (selected < 0 || selected >= skills.SkillData.Length || skills.SkillData[selected] == null)
        {
            selected = -1;
            // For permanently resilient non-shield users prefer a rechargeable skill in Auto.
            // Shield users can charge Hurt skills by defending their player.
            for (int i = 0; i < skills.SkillData.Length; i++)
                if (skills.SkillData[i] is { } candidate &&
                    (selected < 0 || !profile.Defender && skills.SkillData[selected].ChargeType == SkillChargeType.Hurt &&
                        candidate.ChargeType != SkillChargeType.Hurt))
                    selected = i;
        }
        if (selected < 0) return;
        if ((lastPreference != preference || skills.Skill != selected) &&
            (!skills.SkillActive || skills.CurrentSkill?.IsPermanent == true))
        {
            if (skills.Skill != selected &&
                skills.TrySelectSkill(native, selected, force: true) && lastPreference < 0)
                skills.InitSkill(giveCharge: true);
            lastPreference = preference;
        }

        if (skills.Skill != selected) return;
        var data = skills.CurrentSkill;
        if (manual && commandTicks == 0) return;
        if (OperatorMedicalSupport.IsImmediateRecoverySkill(held, skills.Skill))
            moment = OperatorMedicalSupport.CanRecover(owner);
        if (!moment || deploying || data == null || skills.SkillActive || skills.SkillRecoveryBlocked || !NativeReady(skills))
            return;
        // Some channelled weapons read the key only in CanUseItem. Holding fire
        // reopens their animation before the next key pulse, or keeps a blocking
        // holdout alive. Give these attacks a release edge and wait for an idle tick.
        bool releaseChannel = held.ModItem switch
        {
            ChenSword_Item or BlazeGreatsword => skills.Skill == 2,
            EntelechiaScythe => skills.Skill != 0,
            FiammettaHandCannon => true,
            _ => false
        };
        if (releaseChannel && (skillRetry > 0 || fighter.itemAnimation > 0 || fighter.itemTime > 0))
        {
            primary = fighter.controlUseItem = fighter.channel = Main.mouseLeft = false;
            fighter.releaseUseItem = true;
            return;
        }
        if (skillRetry > 0) return;
        if (manual && !skills.AwaitingOperatorSpend)
        {
            skills.ReserveOperatorCharges(true, release: true);
            issued = true;
        }
        // Next-hit skills consume the authorized charge on their own, sometimes from
        // the projectile AI. Pressing the skill key can cancel the very shot we need.
        if (data.AutoTrigger || held.ModItem is global::ArknightsMod.Content.Items.Weapons.Caster.Steward.StewardStaff) return;
        // Rope's first skill is consumed by the next whip. The double hook, like
        // Ebenholz's volley, needs a fresh press after the native animation ends.
        if (held.ModItem is RopeClaw && skills.Skill == 0) return;
        bool waitForIdle = !held.channel && !guard || held.ModItem is RopeClaw ||
            profile.Id == AdvancedOperatorDispatcher.Ebenholz &&
            Main.projectile[actorIndex].ModProjectile is FieldOperator { Presentation: not null };
        if (waitForIdle && (fighter.itemAnimation > 0 || fighter.itemTime > 0))
        {
            primary = fighter.controlUseItem = false;
            fighter.releaseUseItem = true;
            return;
        }
        skillPulse = true;
        if (fighter.itemAnimation <= 0)
        {
            fighter.releaseUseItem = true;
            if (!guard && (!held.channel || releaseChannel))
            {
                fighter.altFunctionUse = 0;
                fighter.controlUseTile = right = false;
            }
        }
        skillRetry = 8;
        fighter.controlUseItem = true;
    }

    private void TickBuffs()
    {
        for (int slot = 0; slot < Player.MaxBuffs; slot++)
        {
            int type = fighter.buffType[slot];
            if (type <= 0) continue;
            if (fighter.buffTime[slot] > 0) fighter.buffTime[slot]--;
            if (fighter.buffTime[slot] <= 0)
            {
                fighter.DelBuff(slot);
                slot--;
                continue;
            }
            // Only this mod's native skill/minion buffs are simulated, never owner buffs or potion AI.
            if (BuffLoader.GetBuff(type) is ModBuff buff && buff.Mod == ModContent.GetInstance<OperatorNativeCombatSystem>().Mod)
                buff.Update(fighter, ref slot);
        }
    }

    private AmmoScope RestockAmmo(Item held)
    {
        int family = held.useAmmo;
        if (family <= 0) return default;
        Player owner = (uint)actorOwner < Main.maxPlayers ? Main.player[actorOwner] : null;
        Item special = OperatorAmmoLoadout.ForNativeUse(owner, ammoProfileId, held);
        RestockDefaultAmmo(held, family);
        return new AmmoScope(fighter, special, defaultAmmo);
    }

    private void RestockDefaultAmmo(Item held, int family)
    {
        Item ammo = defaultAmmo;
        if (ammo.ammo == family && ammo.stack > 3) return;
        if (!AmmoTypes.TryGetValue(family, out int type))
        {
            type = family == AmmoID.Arrow ? ItemID.WoodenArrow : family == AmmoID.Bullet ? ItemID.MusketBall
                : ContentSamples.ItemsByType.Values
                    .Where(i => i.ammo == family && !i.IsAir && i.type != held.type)
                    .OrderBy(i => i.type >= ItemID.Count).ThenBy(i => i.value).ThenBy(i => i.type)
                    .FirstOrDefault()?.type ?? 0;
            AmmoTypes[family] = type;
        }
        if (type > 0)
        {
            ammo.SetDefaults(type);
            ammo.stack = Math.Max(1, Math.Min(ammo.maxStack, 99));
        }
    }

    internal void ApplyNativePose(Player visual)
    {
        if (fighter == null) return;
        visual.meleeScaleGlove = fighter.meleeScaleGlove;
        if (!IsPresentingWeapon) return;
        visual.direction = fighter.direction;
        visual.itemRotation = fighter.itemRotation;
        visual.itemLocation = visual.Center + (fighter.itemLocation - fighter.Center);
        visual.compositeFrontArm = fighter.compositeFrontArm;
        visual.compositeBackArm = fighter.compositeBackArm;
        // A native held sprite is only requested here for genuine native animation.
        if (!HasHoldout && fighter.itemAnimation > 0 && !fighter.HeldItem.noUseGraphic)
        {
            visual.inventory[0] = fighter.HeldItem;
            // BoringSetup reads this cache; visual dolls do not run Player.Update.
            visual.lastVisualizedSelectedItem = fighter.lastVisualizedSelectedItem.type == fighter.HeldItem.type
                ? fighter.lastVisualizedSelectedItem : fighter.HeldItem;
            visual.itemAnimation = fighter.itemAnimation;
            visual.itemAnimationMax = fighter.itemAnimationMax;
            visual.itemTime = fighter.itemTime;
            visual.itemTimeMax = fighter.itemTimeMax;
        }
    }

    public void Dispose()
    {
        if (fighter == null) return;
        int slot = fighter.whoAmI;
        // No Kill callbacks: a dismissed launcher must not detonate its charges or generate
        // child shots tied to a slot that is about to be recycled.
        if (Available && ReferenceEquals(Main.player[slot], fighter))
            foreach (Projectile shot in Main.ActiveProjectiles)
                if (shot.owner == slot) shot.active = false;
        if (ReferenceEquals(Main.player[slot], fighter)) Main.player[slot] = original;
        BySlot.Remove(slot);
        fighter = original = null;
    }

    internal static void Clear()
    {
        foreach (var runtime in BySlot.Values.ToArray()) runtime.Dispose();
        BySlot.Clear();
        AmmoTypes.Clear();
    }

    internal static void ClearOrphans()
    {
        if (BySlot.Count <= 0) return;
        List<OperatorWeaponRuntime> stale = null;
        foreach (var runtime in BySlot.Values)
        {
            Projectile body = Main.projectile[runtime.actorIndex];
            if (Available && body.active && body.identity == runtime.actorIdentity &&
                body.owner == runtime.actorOwner && body.ModProjectile is FieldOperator) continue;
            (stale ??= new()).Add(runtime);
        }
        if (stale != null) foreach (var runtime in stale) runtime.Dispose();
    }

    private readonly struct AmmoScope : IDisposable
    {
        private readonly Player player;
        private readonly Item originalFirst, originalSecond;

        internal AmmoScope(Player player, Item special, Item fallback)
        {
            this.player = player;
            originalFirst = player.inventory[54];
            originalSecond = player.inventory[55];
            // Native PickAmmo prioritizes the ammo slots in ascending order. The separate default
            // slot also handles a repeat use inside the same update that spent the final special round.
            player.inventory[54] = special ?? fallback;
            player.inventory[55] = special == null ? originalSecond : fallback;
        }

        public void Dispose()
        {
            if (player == null) return;
            player.inventory[54] = originalFirst;
            player.inventory[55] = originalSecond;
        }
    }

    private readonly struct ExecutionScope : IDisposable
    {
        private readonly Player player;
        private readonly int originalLocal, mouseX, mouseY, tileX, tileY;
        private readonly bool wasActive, left, right, releaseLeft, releaseRight, inventory, chat, blocked;
        private readonly Item realCursor;
        private readonly TriggersPack realTriggers;

        public ExecutionScope(OperatorWeaponRuntime runtime)
        {
            player = runtime.fighter;
            originalLocal = Main.myPlayer;
            mouseX = Main.mouseX;
            mouseY = Main.mouseY;
            tileX = Player.tileTargetX;
            tileY = Player.tileTargetY;
            wasActive = player.active;
            left = Main.mouseLeft;
            right = Main.mouseRight;
            releaseLeft = Main.mouseLeftRelease;
            releaseRight = Main.mouseRightRelease;
            inventory = Main.playerInventory;
            chat = Main.drawingPlayerChat;
            blocked = Main.blockInput;
            realCursor = Main.mouseItem;
            realTriggers = PlayerInput.Triggers;

            try
            {
                Main.myPlayer = player.whoAmI;
                player.active = true;
                PlayerInput.Triggers = runtime.controls;
                Main.mouseLeft = runtime.primary;
                Main.mouseRight = runtime.right;
                Main.mouseLeftRelease = !runtime.primary || player.releaseUseItem;
                Main.mouseRightRelease = !runtime.right || runtime.controls.JustPressed.MouseRight;
                Main.playerInventory = Main.drawingPlayerChat = Main.blockInput = false;
                Main.mouseItem = runtime.cursor;
                SetWorldAim(runtime.aim);
                Player.tileTargetX = Math.Clamp((int)(runtime.aim.X / 16f), 5, Main.maxTilesX - 5);
                Player.tileTargetY = Math.Clamp((int)(runtime.aim.Y / 16f), 5, Main.maxTilesY - 5);
            }
            catch { Dispose(); throw; }
        }

        public void Dispose()
        {
            Main.myPlayer = originalLocal;
            player.active = wasActive;
            Main.mouseX = mouseX;
            Main.mouseY = mouseY;
            Player.tileTargetX = tileX;
            Player.tileTargetY = tileY;
            Main.mouseLeft = left;
            Main.mouseRight = right;
            Main.mouseLeftRelease = releaseLeft;
            Main.mouseRightRelease = releaseRight;
            Main.playerInventory = inventory;
            Main.drawingPlayerChat = chat;
            Main.blockInput = blocked;
            Main.mouseItem = realCursor;
            PlayerInput.Triggers = realTriggers;
        }

        internal static void SetWorldAim(Vector2 world)
        {
            // Same affine correction used by MoreAIPlayer; this is also correct when the
            // simulated gravity flips the y map or the game is zoomed.
            Vector2 position = world - Main.screenPosition;
            Main.mouseX = (int)MathF.Round(position.X);
            Main.mouseY = (int)MathF.Round(position.Y);
            int x = Main.mouseX, y = Main.mouseY;
            Vector2 basis = Main.MouseWorld;
            Vector2 error = world - basis;
            if (error.LengthSquared() < 2.25f) return;
            const int sample = 32;
            Main.mouseX = x + sample;
            Vector2 h = (Main.MouseWorld - basis) / sample;
            Main.mouseX = x;
            Main.mouseY = y + sample;
            Vector2 v = (Main.MouseWorld - basis) / sample;
            Main.mouseY = y;
            float det = h.X * v.Y - h.Y * v.X;
            if (!float.IsFinite(det) || Math.Abs(det) < .0001f) return;
            Main.mouseX = x + (int)MathF.Round((error.X * v.Y - v.X * error.Y) / det);
            Main.mouseY = y + (int)MathF.Round((error.Y * h.X - h.Y * error.X) / det);
        }
    }

    // A different operator can kill our mark between the actor and holdout updates.
    // Check before entering ExecutionScope so crosshair orders still belong to the real player.
    private bool RefreshDirectAim(Projectile shot)
    {
        if (shot.ModProjectile is not (CrossbowHoldout or ExusiaiVectorHoldout or TyphonDraw)) return true;
        if (shot.ModProjectile is ExusiaiVectorHoldout && !primary && !right &&
            fighter.HeldItem.ModItem is ExusiaiVector { Triggered: false })
            return true; // idle carry
        var body = Main.projectile[actorIndex];
        if (body.sentry) return true;
        if (!body.active || body.identity != actorIdentity || body.owner != actorOwner ||
            body.ModProjectile is not FieldOperator op || op.IsInTransit || !aimReady || !offenseAllowed ||
            !TryGetOwner(fighter.whoAmI, out Player owner) || !OperatorCatalog.TryGet(ammoProfileId, out var profile))
            return false;

        return RefreshMark(op, owner, profile);
    }

    private bool RefreshMark(FieldOperator op, Player owner, OperatorProfile profile)
    {
        NPC mark = aimTarget;
        bool Valid(NPC n) => FieldOperator.IsHostile(n) &&
            OperatorAim.CanEngage(fighter.MountedCenter, n, profile.Reach, false, fighter.gravDir);
        bool valid = mark?.type == aimType && Valid(mark);
        if (valid && mark.Center == aimSample) return true;
        if (!valid)
        {
            mark = op.ReacquireDirectTarget(owner, profile.Reach, fighter.HeldItem.damage);
            if (!Valid(mark))
            {
                aimReady = false;
                fighter.MinionAttackTargetNPC = -1;
                return false;
            }
        }
        aimTarget = mark;
        aimType = mark.type;
        aimSample = mark.Center;
        fighter.MinionAttackTargetNPC = mark.whoAmI;
        if (OperatorAimFeedback.IsFastDirect(fighter.HeldItem)) feedback.Update(mark, true);
        aim = NativePoint(owner, mark, fighter.HeldItem, profile.Reach, false);
        return true;
    }

    internal static void UpdateProjectile(OperatorNativeCombatSystem.ProjectileUpdate original, Projectile projectile, int index)
    {
        if (!TryResolve(projectile.owner, out var runtime))
        {
            original(projectile, index);
            return;
        }
        try
        {
            if (Performance(projectile.owner)?.AwaitRelease(projectile) == true) return;
            bool charging = ChargeProgress(projectile, runtime.fighter.HeldItem, out float progress);
            if (charging ? !runtime.chargeEnabled : !runtime.RefreshDirectAim(projectile))
            {
                using var cancel = new ExecutionScope(runtime);
                projectile.Kill(); // cancel without invoking a release or consuming ammunition
                return;
            }
            using var scope = new ExecutionScope(runtime);
            if (charging && !runtime.right)
            {
                // A target may have died/moved behind a tile between the actor tick and
                // this native release edge. Reacquire now or keep the actual button held.
                bool foundOwner = TryGetOwner(runtime.fighter.whoAmI, out Player summoner);
                NPC mark = foundOwner ? runtime.FindChargeTarget(summoner) : null;
                Main.mouseRight = progress < 1f || mark == null;
                if (!Main.mouseRight) ExecutionScope.SetWorldAim(runtime.NativePoint(summoner, mark, runtime.fighter.HeldItem, runtime.chargeReach, false, charge: true));
            }
            if (projectile.ModProjectile is FiammettaMortarShell &&
                projectile.TryGetGlobalProjectile(out OperatorMortarCursor cursor))
                ExecutionScope.SetWorldAim(cursor.Cursor(projectile, runtime.fighter));
            // Holdout weapons such as Vector pick their ammo on the native firing frame here,
            // not in ItemCheck or at the start of a reload.
            using var ammunition = runtime.RestockAmmo(runtime.fighter.HeldItem);
            original(projectile, index);
        }
        catch (Exception ex)
        {
            projectile.active = false;
            ModContent.GetInstance<OperatorNativeCombatSystem>().Mod.Logger.Warn(
                $"Native operator projectile {projectile.type} failed in its isolated player context; deactivated.", ex);
        }
    }

    internal static void DrawProjectile(OperatorNativeCombatSystem.ProjectileDraw original, Main main, Projectile projectile)
    {
        if (!TryResolve(projectile.owner, out var runtime))
        {
            original(main, projectile);
            return;
        }
        if (Main.projectile[runtime.actorIndex].ModProjectile is FieldOperator { Presentation: { } presentation }
            && presentation.DrawReplacement(projectile)) return;
        // Native PreDraw branches also use Main.myPlayer.
        // The entire original draw runs inside finally protection, just like its native update.
        using var scope = new ExecutionScope(runtime);
        original(main, projectile);
    }
}

public sealed class OperatorNativeCombatSystem : ModSystem
{
    internal delegate void ProjectileUpdate(Projectile projectile, int index);
    private delegate void ProjectileDetour(ProjectileUpdate original, Projectile projectile, int index);
    internal delegate void ProjectileDraw(Main main, Projectile projectile);
    private delegate void DrawDetour(ProjectileDraw original, Main main, Projectile projectile);
    private delegate bool ShouldFastUse();
    private delegate bool FastUseDetour(ShouldFastUse original);

    public override void Load()
    {
        if (Main.dedServ) return;
        Main.OnPreDraw += AdvancedRig.PrepareAll;
        var update = typeof(Projectile).GetMethod(nameof(Projectile.Update), BindingFlags.Instance | BindingFlags.Public);
        if (update == null) throw new MissingMethodException(typeof(Projectile).FullName, nameof(Projectile.Update));
        MonoModHooks.Add(update, (ProjectileDetour)OperatorWeaponRuntime.UpdateProjectile);
        var draw = typeof(Main).GetMethod(nameof(Main.DrawProjDirect), BindingFlags.Instance | BindingFlags.Public);
        if (draw != null) MonoModHooks.Add(draw, (DrawDetour)OperatorWeaponRuntime.DrawProjectile);
        var fastUse = typeof(PlayerInput).GetProperty(nameof(PlayerInput.ShouldFastUseItem))?.GetMethod;
        if (fastUse != null)
            MonoModHooks.Add(fastUse, (FastUseDetour)(original => !OperatorWeaponRuntime.IsSurrogate(Main.LocalPlayer) && original()));
    }

    public override void PostUpdateProjectiles() => OperatorWeaponRuntime.ClearOrphans();
    public override void OnWorldUnload() => OperatorWeaponRuntime.Clear();
    public override void Unload()
    {
        OperatorWeaponRuntime.Clear();
        OperatorDeploymentDamage.Reset();
        if (!Main.dedServ) Main.OnPreDraw -= AdvancedRig.PrepareAll;
        AdvancedRig.Clear();
        AdvancedEffects.Clear();
    }
}

public sealed class OperatorNativeCombatProjectile : GlobalProjectile
{
    public override bool? CanHitNPC(Projectile projectile, NPC target) =>
        (projectile.minion || projectile.sentry) && !OperatorWeaponRuntime.AllowsAutonomousAttack(projectile.owner)
            ? false : null;

    public override void ModifyHitNPC(Projectile projectile, NPC target, ref NPC.HitModifiers modifiers)
    {
        if (OperatorWeaponRuntime.TryGetOwner(projectile.owner, out Player owner) && !owner.dead &&
            OperatorWeaponRuntime.Performance(projectile.owner) == null)
            modifiers.FinalDamage *= OperatorDeploymentDamage.Multiplier(owner);
    }

    public override void OnSpawn(Projectile projectile, IEntitySource source)
    {
        OperatorWeaponRuntime.Performance(projectile.owner)?.Spawn(projectile);
        if (!OperatorWeaponRuntime.Available || !projectile.friendly || projectile.hostile ||
            source is not EntitySource_Parent from) return;
        if (from.Entity is Player player && OperatorWeaponRuntime.IsSurrogate(player))
            projectile.owner = player.whoAmI;
        else if (from.Entity is Projectile parent && OperatorWeaponRuntime.IsWeaponProjectile(parent))
            projectile.owner = parent.owner;
        OperatorWeaponRuntime.ApplySquadShot(projectile);
    }

    public override void OnHitNPC(Projectile projectile, NPC target, NPC.HitInfo hit, int damageDone)
    {
        if (OperatorWeaponRuntime.TryGetOwner(projectile.owner, out Player owner))
        {
            OperatorWeaponRuntime.Performance(projectile.owner)?.Hit(projectile, target);
            Credit(target, owner);
            OperatorMedicalSupport.HealFromReedFlame(projectile, target, owner, damageDone);
        }
    }

    internal static void Credit(NPC target, Player owner)
    {
        target.playerInteraction[owner.whoAmI] = true;
        target.lastInteraction = owner.whoAmI;
    }
}

internal static class OperatorDeploymentDamage
{
    // Damage classes are registered before the first hit. Cache the candidates,
    // never the owner's stats: even projectiles in flight follow equipment changes.
    private static DamageClass[] classes;
    internal static void Reset() => classes = null;

    private static DamageClass[] FindClasses()
    {
        var result = new List<DamageClass>();
        for (int i = 0; i < DamageClassLoader.DamageClassCount; i++)
        {
            DamageClass candidate = DamageClassLoader.GetDamageClass(i);
            if (candidate == DamageClass.Default || candidate == DamageClass.Generic) continue;
            // Hybrid attacks (e.g. Forbidden Storm) add multiple class bonuses.
            // They must not turn two smaller bonuses into the winning class.
            int sources = 0;
            for (int j = 0; j < DamageClassLoader.DamageClassCount && sources < 2; j++)
            {
                DamageClass source = DamageClassLoader.GetDamageClass(j);
                if (source == candidate || source == DamageClass.Default || source == DamageClass.Generic) continue;
                if (candidate.GetModifierInheritance(source).damageInheritance > 0f) sources++;
            }
            if (sources < 2) result.Add(candidate);
        }
        return result.ToArray();
    }

    internal static float Multiplier(Player owner)
    {
        float best = 1f;
        foreach (DamageClass damageClass in classes ??= FindClasses())
        {
            StatModifier stats = owner.GetTotalDamage(damageClass);
            float total = stats.Additive * stats.Multiplicative;
            if (float.IsFinite(total) && total > best) best = total;
        }
        return 1f + (best - 1f) * .5f;
    }
}

public sealed class OperatorNativeCombatPlayer : ModPlayer
{
    public override bool ImmuneTo(PlayerDeathReason damageSource, int cooldownCounter, bool dodgeable)
        => OperatorWeaponRuntime.IsSurrogate(Player);

    public override void ModifyHitNPCWithItem(Item item, NPC target, ref NPC.HitModifiers modifiers)
    {
        if (OperatorWeaponRuntime.TryGetOwner(Player.whoAmI, out Player owner) && !owner.dead &&
            OperatorWeaponRuntime.Performance(Player.whoAmI) == null)
            modifiers.FinalDamage *= OperatorDeploymentDamage.Multiplier(owner);
    }

    public override void OnHitNPCWithItem(Item item, NPC target, NPC.HitInfo hit, int damageDone)
    {
        if (OperatorWeaponRuntime.TryGetOwner(Player.whoAmI, out Player owner))
            OperatorNativeCombatProjectile.Credit(target, owner);
    }
}
