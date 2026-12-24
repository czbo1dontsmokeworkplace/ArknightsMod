using System;
using System.IO;
using ArknightsMod.Content.Projectiles.Defender;
using ArknightsMod.Content.Items.Weapons.BlastCasters;
using ArknightsMod.Content.Projectiles.Sniper.Artillery;
using ArknightsMod.Content.Items.Weapons.Phalanx;
using ArknightsMod.Content.Projectiles.Phalanx;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.OperatorSupport;

public sealed partial class FieldOperator : ModProjectile
{
    private readonly OperatorMotion motion = new();
    private readonly OperatorFollowSteering followSteering = new();
    private readonly OperatorWeaponRuntime weapon = new();
    internal OperatorWeaponRuntime Combat => weapon;
    private Player visual;
    private ulong lastVisualUpdate = ulong.MaxValue;
    private int targetIndex = -1, enemyRefresh, direction = 1;
    private OperatorOwnerActivity priorActivity;
    private bool priorArmed;
    private int attackPose, blockPose, guardRefresh, nextIntercept;
    private Projectile guardThreat;
    private int guardThreatIdentity;
    private Vector2 guardPoint;
    internal Vector2? GuardAim { get; private set; }
    internal bool ThreatReady { get; private set; }
    internal NPC WatchedThreat { get; private set; }
    internal int OperatorId => (int)Projectile.ai[0];
    private float windRotation;
    private bool flying, hasNativeHoldout;
    private Vector2 flameSpot;
    private int flameRefresh, flameTarget = -1;
    private bool Authoritative => Main.netMode != NetmodeID.MultiplayerClient;
    private int Id => (int)Projectile.ai[0];

    public override string Texture => global::ArknightsMod.ArknightsMod.noTexture;
    public override void SetDefaults()
    {
        Projectile.width = Player.defaultWidth;
        Projectile.height = Player.defaultHeight;
        Projectile.friendly = Projectile.hostile = false;
        Projectile.netImportant = true;
        Projectile.ignoreWater = false;
        Projectile.tileCollide = false; // Gravity-aware player collision is resolved by OperatorMotion.
        Projectile.penetrate = -1;
        Projectile.timeLeft = 45;
    }
    public override bool? CanDamage() => false;
    public override void OnKill(int timeLeft) => weapon.Dispose();

    public override void AI()
    {
        if ((uint)Projectile.owner >= Main.maxPlayers || !OperatorCatalog.TryGet(Id, out OperatorProfile profile))
        {
            Projectile.Kill();
            return;
        }
        Player player = Main.player[Projectile.owner];
        if (!player.active)
        {
            if (Authoritative) Projectile.Kill();
            return;
        }
        if (Terminal != null)
        {
            UpdateSentry(player, profile);
            return;
        }
        // Departure still animates while the owner is dead; no movement or weapon AI can run.
        Projectile.timeLeft = 20;
        if (player.dead)
        {
            if (Authoritative) BeginWithdrawal();
            if (IsDeparting) RunTransit(player);
            return;
        }
        if (RunTransit(player)) return;
        if (attackPose > 0) attackPose--;
        if (blockPose > 0) blockPose--;
        if (!Authoritative) return;
        if (nextIntercept > 0) nextIntercept--;
        GuardAim = null;
        var activity = player.GetModPlayer<OperatorActivity>().Mode;
        bool guarding = activity != OperatorOwnerActivity.Moving;
        var orders = player.GetModPlayer<OperatorAttackOrderPlayer>();
        bool armed = orders.AllowsAttackFor(profile.Id);
        bool defending = profile.Defender && !armed;
        if (priorActivity != activity || priorArmed != armed)
        {
            enemyRefresh = 0;
            targetIndex = -1;
            priorActivity = activity;
            priorArmed = armed;
        }
        var weaponTemplate = ContentSamples.ItemsByType[profile.WeaponType];
        var phalanx = weaponTemplate.ModItem as PhalanxStaff;
        float reach = phalanx == null ? profile.Reach : PhalanxWave.BaseRadius(phalanx.Tier);
        bool mortar = OperatorAim.IsMortar(weaponTemplate);
        bool saw = OperatorTargeting.IsSaw(weaponTemplate);
        var flame = weaponTemplate.ModItem as BlastCasterWeapon;
        if (flame != null) reach = BlastCasterRules.FlameReach(flame.Kind);
        float wallRange = Math.Max(OperatorWeaponTerrain.WallRange(weaponTemplate), weapon.ActiveWallSkillRange);
        if (wallRange > 0) reach = wallRange;
        if (mortar) reach = ArtilleryBallistics.MaximumRange - 24f;
        bool plannedWallSkill = OperatorWeaponTerrain.WallSkillPlanned(player, profile.Id, weaponTemplate);
        WatchedThreat = player.GetModPlayer<OperatorThreatSense>().Watch();
        var target = !armed || profile.Attack == OperatorAttack.Heal ? null :
            ChooseTarget(player, reach, mortar, wallRange > 0, plannedWallSkill, orders, weaponTemplate.damage);
        followSteering.ObserveOwner(player.direction, player.velocity);
        Vector2 home = Home(player, guarding || defending);
        // A stationary player can still be fighting. Protect construction spacing,
        // but allow a deployed operator to close distance on a boss or nearby enemy.
        bool advance = activity != OperatorOwnerActivity.Working && target != null &&
            (!guarding || OperatorTargeting.Boss(target) ||
             OperatorTargeting.HitboxGap(player.Center, target) <= MathF.Pow(OperatorTargeting.ViewRadius(), 2f));
        bool pressingWithSaw = saw && advance &&
            OperatorTargeting.HitboxGap(Projectile.Center, target) <= 400f * 400f;
        if (motion.ShouldRecall(Projectile, player, pressingWithSaw))
        {
            if (!Recall(player, home)) motion.DelayRecall();
            weapon.Tick(Projectile, player, profile, null, false, allowOffense: false, fieldFacing: direction);
            return;
        }

        if (defending) UpdateProtection(player, ref home);
        else guardThreat = null;
        ThreatReady = WatchedThreat != null || (plannedWallSkill && target != null);
        Vector2 goal = home;
        bool inWeaponRange = false;
        if (target != null)
        {
            float dist = Projectile.Distance(target.Center);
            float ideal = reach * (profile.Attack is OperatorAttack.Bolt or OperatorAttack.Water ? .66f : .82f);
            // Shared spacing; variation comes only from the fixed weapon reach.
            int flank = Math.Abs(Projectile.Center.X - target.Center.X) >= 9f ? Math.Sign(Projectile.Center.X-target.Center.X) : -followSteering.TravelDirection;
            // A ranged operator keeps its formation velocity while firing. Only contact
            // roles need to step toward a target; they never hold the whole squad still.
            bool movingFire = profile.Attack is OperatorAttack.Bolt or OperatorAttack.Water or OperatorAttack.Summon;
            if (advance && !profile.Defender && saw)
            {
                // Pursue the reachable edge of the enemy hitbox; don't stack on the
                // exact center of large bosses or get dragged away by squad spacing.
                Vector2 touch = OperatorAim.Contact(Projectile.Center, target);
                Vector2 approach = (touch - Projectile.Center).SafeNormalize(Vector2.UnitX * -flank);
                Vector2 next = OperatorAim.Advance(touch, target.velocity, 5f, 71f) - approach * (reach * .48f);
                float leash = Math.Clamp(OperatorTargeting.ViewRadius() + 160f, 950f, 2300f);
                Vector2 offset = next - player.Center;
                goal = offset.LengthSquared() < leash * leash ? next : player.Center + offset.SafeNormalize(Vector2.Zero) * leash;
            }
            else if (advance && flame != null)
            {
                if (--flameRefresh <= 0 || flameTarget != target.whoAmI)
                {
                    flameSpot = OperatorTargeting.FlamePosition(Projectile, player, target, reach);
                    flameRefresh = 9;
                    flameTarget = target.whoAmI;
                }
                goal = flameSpot;
            }
            else if (advance && movingFire && !OperatorAim.CanEngage(Projectile.Center, target, reach, mortar, player.gravDir, wallRange > 0))
            {
                Vector2 intercept = OperatorAim.Contact(Projectile.Center, target);
                Vector2 offset = intercept - home;
                goal = home + offset.SafeNormalize(Vector2.Zero) * Math.Clamp(offset.Length() - reach * .72f, 0f, Math.Max(520f, OperatorTargeting.ViewRadius() * .9f));
            }
            else if ((!advance && guarding) || movingFire || Projectile.Distance(player.Center) > 170f && profile.Defender ||
                (wallRange <= 0 && !mortar && (player.ZoneDirtLayerHeight || player.ZoneRockLayerHeight) && !LineOfSight(Projectile, target)))
            {
                // On guard duty the formation owns movement; never drag mining/building support into a chase.
                goal = home;
            }
            else if (!profile.Defender)
            {
                if (dist > ideal + 16f || dist < ideal * .63f || wallRange <= 0 && !mortar && !LineOfSight(Projectile, target))
                {
                    Vector2 next = OperatorAim.Advance(target.Center, target.velocity, 4f, 58f);
                    goal = next + new Vector2(flank * ideal, 6f * player.gravDir);
                    if (wallRange <= 0 && !mortar && !LineOfSight(Projectile, target))
                    {
                        Vector2 highSide = goal - new Vector2(0f, 52f * player.gravDir);
                        if (Collision.CanHitLine(highSide, 2, 2, target.Center, 2, 2)) goal = highSide;
                    }
                }
            }
            else if (GuardAim == null && dist > ideal && Vector2.DistanceSquared(player.Center, target.Center) < 205f * 205f)
            {
                // A melee defender steps up to attack, but stays in the owner's screen rather than chasing away.
                Vector2 close = target.Center + new Vector2(flank * ideal * .58f, 6f * player.gravDir);
                goal = player.Center + Vector2.Clamp(close - player.Center, new(-115f, -66f), new(115f, 66f));
            }
            inWeaponRange = IsHostile(target) && OperatorAim.CanEngage(Projectile.Center, target, reach, mortar, player.gravDir, wallRange > 0);
            if (flame != null && advance && MathF.Abs(target.Center.Y - Projectile.Center.Y) > 65f &&
                Vector2.DistanceSquared(flameSpot, Projectile.Center) > 33f * 33f &&
                MathF.Abs(flameSpot.Y - target.Center.Y) + 18f < MathF.Abs(Projectile.Center.Y - target.Center.Y))
                inWeaponRange = false; // close the vertical gap before spraying an enemy on another level.
            if (inWeaponRange) windRotation = (target.Center - Projectile.Center).ToRotation();
        }
        else if (WatchedThreat is { } watch)
            windRotation = (watch.Center - Projectile.Center).ToRotation();

        // Don't cancel the equipped dash just to hold a travel formation.
        motion.Update(Projectile, player, goal, profile.Defender, guarding || (defending && guardThreat != null),
            settlingFormation: goal == home && guardThreat == null);
        int followFacing = followSteering.WalkFacing(Projectile.velocity.X,
            target?.Center.X - Projectile.Center.X ?? WatchedThreat?.Center.X - Projectile.Center.X ?? 0f);
        float? combatFacing = GuardAim?.X ?? (inWeaponRange ? target?.Center.X : null);
        direction = combatFacing.HasValue
            ? (MathF.Abs(combatFacing.Value - Projectile.Center.X) > 7f
                ? Math.Sign(combatFacing.Value - Projectile.Center.X) : direction)
            : followFacing;
        if (flying != motion.Flying)
        {
            flying = motion.Flying;
            Projectile.netUpdate = true;
        }
        if (defending && motion.BlockTicks > blockPose)
        {
            blockPose = motion.BlockTicks;
            Projectile.netUpdate = true;
        }
        weapon.Tick(Projectile, player, profile, target, armed && inWeaponRange,
            defending && ShieldGuardRules.Supports(weaponTemplate), GuardAim,
            canStartCharge: armed && !motion.Evading, alert: armed ? WatchedThreat : null, allowOffense: armed, fieldFacing: direction);
        if (defending && nextIntercept == 0) TryIntercept(player, profile);
        attackPose = weapon.IsUsing ? 3 : 0;
        if (hasNativeHoldout != weapon.HasHoldout)
        {
            hasNativeHoldout = weapon.HasHoldout;
            Projectile.netUpdate = true;
        }
        if (Main.GameUpdateCount % 18 == (ulong)(Projectile.identity % 18))
            Projectile.netUpdate = true;
    }

    private Vector2 Home(Player p, bool guarding)
    {
        int i = Math.Clamp((int)Projectile.ai[1], 0, OperatorDispatcher.SlotCount - 1);
        // Fixed world sides on guard duty prevent the whole formation from crossing when the
        // player switches which way they face to mine or place the next platform.
        int side = i % 2 == 0 ? -1 : 1;
        float spacing = 44f + 28f * (i / 2);
        float offset = followSteering.SlotOffset(side * spacing, guarding);
        if (guarding && OperatorTerrain.TryFormation(Projectile, p, offset, out Vector2 supported))
            return supported;
        if (guarding && MathF.Abs(Projectile.Center.Y - p.Center.Y) < 25f
            && Math.Sign(Projectile.Center.X - p.Center.X) == side
            && MathF.Abs(Projectile.Center.X - p.Center.X) <= 100f
            && OperatorMotion.Grounded(Projectile, p.gravDir < 0 ? -1 : 1))
            return Projectile.Center; // no safe stepping tile on this side: keep existing footing
        return p.Center + new Vector2(offset, 0f);
    }

    internal bool RecallToOwner(Player player)
    {
        if (Terminal != null || IsDeparting) return false;
        return Recall(player, Home(player, guarding: false), preserveFormation: true);
    }

    private bool Recall(Player player, Vector2 home, bool preserveFormation = false)
    {
        Vector2 origin;
        // First retain the operator's assigned position. In flight, the clear air slot
        // is preferable to stacking everybody at the owner's center.
        float offset = home.X - player.Center.X;
        Vector2 half = Projectile.Size * .5f;
        bool atAssignedSlot = preserveFormation &&
            (OperatorTerrain.TryFormation(Projectile, player, offset, out home) ||
                (MathF.Abs(player.velocity.Y) > 1f && OperatorTerrain.Clear(home - half, Projectile.width, Projectile.height)));
        if (atAssignedSlot) origin = home;
        else if (!OperatorTerrain.TryRecall(Projectile, player, home, out origin)) return false;
        Vector2 oldCenter = Projectile.Center;
        if (IsInTransit)
        {
            Projectile.ai[2] = 0f;
            transitAnchor = origin;
            phaseOpacity = 1f;
        }
        Projectile.Center = origin;
        Projectile.velocity = Vector2.Zero;
        motion.ResetAfterRecall();
        flying = false;
        if (!Main.dedServ)
        {
            if (float.IsFinite(oldCenter.X) && float.IsFinite(oldCenter.Y)) RecallEffect(oldCenter);
            RecallEffect(origin);
        }
        Projectile.netUpdate = true;
        return true;
    }

    private static void RecallEffect(Vector2 point)
    {
        for (int i = 0; i < 10; ++i)
        {
            Vector2 outward = Vector2.UnitX.RotatedBy(MathHelper.TwoPi * i / 10f);
            var dust = Dust.NewDustPerfect(point + outward * 7f, DustID.Teleporter, outward * 1.9f, 120, default, .9f);
            dust.noGravity = true;
        }
    }

    private NPC ChooseTarget(Player player, float reach, bool mortar, bool throughWalls,
        bool plannedWallSkill, OperatorAttackOrderPlayer orders, int weaponDamage)
    {
        float searchReach = plannedWallSkill ? OperatorWeaponTerrain.AmbrielWallReach : reach;
        bool sentry = Terminal != null;
        float radius = sentry ? reach : MathF.Max(OperatorTargeting.ViewRadius(), searchReach + 215f);
        bool Nearby(NPC npc) => npc is { active: true, friendly: false } &&
            (OperatorTargeting.HitboxGap(Projectile.Center, npc) <= radius * radius ||
                !sentry && OperatorTargeting.HitboxGap(player.Center, npc) <= radius * radius);
        bool Ready(NPC npc) => OperatorAim.CanEngage(Projectile.Center, npc, reach, mortar,
            sentry ? 1f : player.gravDir, throughWalls);
        NPC current = (uint)targetIndex < Main.maxNPCs && Nearby(Main.npc[targetIndex]) && IsHostile(Main.npc[targetIndex])
            ? Main.npc[targetIndex] : null;
        if (enemyRefresh > 0 && --enemyRefresh > 0 &&
            (current != null && (!sentry || Ready(current)) && (current.type != NPCID.DungeonGuardian || enemyRefresh % 3 != 0)
                || current == null && targetIndex < 0)) return current;
        enemyRefresh = 8 + Projectile.identity % 4;
        bool otherBoss = false;
        foreach (NPC npc in Main.ActiveNPCs)
            if (npc.type != NPCID.DungeonGuardian && Nearby(npc) && OperatorTargeting.Boss(npc))
            { otherBoss = true; break; }

        NPC preferred = orders.PreferredTarget(n => Nearby(n) && IsHostile(n) && Ready(n));
        int marked = player.MinionAttackTargetNPC;
        NPC best = null;
        int bestTier = int.MaxValue;
        float bestScore = float.PositiveInfinity;
        foreach (NPC npc in Main.ActiveNPCs)
        {
            if (!Nearby(npc) || !IsHostile(npc)) continue;
            bool ready = Ready(npc);
            if (sentry && !ready) continue;
            int tier = OperatorTargeting.Tier(OperatorTargeting.Boss(npc),
                OperatorTargeting.HardTarget(npc, weaponDamage), npc.type == NPCID.DungeonGuardian, otherBoss, ready);
            if (tier == int.MaxValue || tier > bestTier) continue;
            float score = MathF.Sqrt(OperatorTargeting.HitboxGap(Projectile.Center, npc));
            if (ReferenceEquals(npc, current)) score -= 42f;
            if (ReferenceEquals(npc, preferred)) score -= mortar ? 108f : radius;
            if (npc.whoAmI == marked) score -= mortar ? 86f : radius * .60f;
            if (mortar && ready) score -= OperatorTargeting.BlastGroup(npc) * 140f;
            if (tier < bestTier || score < bestScore) { bestTier = tier; bestScore = score; best = npc; }
        }
        targetIndex = best?.whoAmI ?? -1;
        return best;
    }

    internal static bool IsHostile(NPC npc) =>
        npc is { active: true, friendly: false, dontTakeDamage: false } && npc.CanBeChasedBy();

    internal static bool LineOfSight(Projectile source, NPC target) =>
        Collision.CanHitLine(source.Center, 2, 2, target.Center, 2, 2);

    private void UpdateProtection(Player player, ref Vector2 home)
    {
        int lane = (int)Projectile.ai[1];
        int outward = lane % 2 == 0 ? -1 : 1;
        GuardAim = Projectile.Center + new Vector2(outward * 120f, 0f);
        // In flight keep forward cover, split across the travel axis. Ground formations
        // use separate sides and still respect the existing platform/footing checks.
        int gravity = player.gravDir < 0f ? -1 : 1;
        bool airborne = (player.velocity.Y * gravity < -.05f) ||
            !OperatorTerrain.TrySupport(player.position, player.width, player.height, gravity, 1.25f, out _);
        if (airborne && followSteering.FlightWeight > .14f)
        {
            Vector2 travel = followSteering.FlightHeading;
            Vector2 flank = travel.RotatedBy(MathHelper.PiOver2);
            Vector2 lead = player.Center + travel * (50f + 9f * (lane / 2)) + flank * (outward * 22f);
            home = Vector2.Lerp(home, lead, followSteering.FlightWeight);
            GuardAim = Projectile.Center + travel * 120f;
        }

        if (guardRefresh <= 0 || !TrackedThreatValid())
        {
            guardRefresh = 3;
            guardThreat = null;
            float best = 64f;
            foreach (var shot in Main.ActiveProjectiles)
            {
                if (!TryProtectivePosition(player, shot, lane, out Vector2 point, out float arrival)) continue;
                float score = arrival + Vector2.Distance(Projectile.Center, point) * .055f;
                if (score >= best) continue;
                best = score;
                guardPoint = point;
                guardThreat = shot;
                guardThreatIdentity = shot.identity;
            }
        }
        else guardRefresh--;

        if (!TrackedThreatValid() ||
            !TryProtectivePosition(player, guardThreat, lane, out guardPoint, out _))
        {
            guardThreat = null;
            return;
        }
        // A ground guard stays on the owner's level; an airborne guard can meet a shot
        // from above or below. Physical motion must reach the shot before it can block.
        if (airborne) home = guardPoint;
        else if (MathF.Abs(guardPoint.Y - player.Center.Y) < 30f &&
            OperatorTerrain.TryFormation(Projectile, player, guardPoint.X - player.Center.X, out var footing))
            home = footing;
        GuardAim = Projectile.Center - guardThreat.velocity.SafeNormalize(Vector2.UnitX * -outward) * 120f;
    }

    private bool TrackedThreatValid() => guardThreat is { active: true } && guardThreat.identity == guardThreatIdentity;

    // Only ordinary, finite, independently consumed shots can disappear on a shield.
    // Persistent hit volumes, beams and bosses' scripted controllers retain their original lifetime.
    private static bool IsBlockable(Projectile shot) =>
        shot.active && shot.hostile && !shot.friendly && shot.damage > 0 &&
        shot.penetrate == 1 && shot.timeLeft > 0 && shot.width <= 52 && shot.height <= 52 &&
        shot.velocity.LengthSquared() >= 4f && shot.alpha < 250 && !shot.hide &&
        (shot.type < ProjectileID.Count || shot.ModProjectile != null);

    private static bool TryProtectivePosition(Player owner, Projectile shot, int lane, out Vector2 point, out float arrival)
    {
        point = default;
        arrival = 0f;
        if (!IsBlockable(shot)) return false;

        Vector2 velocity = shot.velocity * (shot.extraUpdates + 1);
        Vector2 rel = owner.Center - shot.Center;
        if (rel.LengthSquared() > 600f * 600f || Vector2.Dot(rel, velocity) <= 0f) return false;
        Vector2 relativeSpeed = velocity - Vector2.Clamp(owner.velocity, new(-36f), new(36f));
        float speedSq = relativeSpeed.LengthSquared();
        if (speedSq < 1f) return false;
        arrival = Vector2.Dot(rel, relativeSpeed) / speedSq;
        if (arrival < 0f || arrival > 43f || shot.timeLeft < arrival * (shot.extraUpdates + 1)) return false;
        Vector2 miss = rel - relativeSpeed * arrival;
        if (MathF.Abs(miss.X) > owner.width * .5f + shot.width * .5f + 4f ||
            MathF.Abs(miss.Y) > owner.height * .5f + shot.height * .5f + 4f)
            return false;

        Vector2 incoming = velocity.SafeNormalize(Vector2.UnitX);
        float lead = 37f + 7f * (lane % 3);
        point = shot.Center + velocity * arrival - incoming * lead;
        if (Vector2.DistanceSquared(owner.Center, point) > 165f * 165f) return false;
        if (Collision.SolidCollision(point - new Vector2(10f, 21f), 20, 42) ||
            !Collision.CanHitLine(shot.Center, 2, 2, owner.Center, 2, 2))
            return false;
        return true;
    }

    private void TryIntercept(Player player, OperatorProfile profile)
    {
        if (!TrackedThreatValid() || !GuardAim.HasValue ||
            Vector2.DistanceSquared(Projectile.Center, player.Center) > 159f * 159f ||
            !TryProtectivePosition(player, guardThreat, (int)Projectile.ai[1], out _, out _))
            return;
        // Real shield holdouts should finish their own guard transition before a shot is caught.
        if (ShieldGuardRules.Supports(ContentSamples.ItemsByType[profile.WeaponType]) && !weapon.IsNativeGuarding)
            return;
        Vector2 front = (GuardAim.Value - Projectile.Center).SafeNormalize(Vector2.UnitX * direction);
        Vector2 center = Projectile.Center + front * 14f;
        Vector2 shotStart = guardThreat.Center;
        Vector2 shotEnd = shotStart + guardThreat.velocity * (guardThreat.extraUpdates + 1);
        if (Vector2.Dot(shotStart - Projectile.Center, front) < -5f ||
            Vector2.Dot(guardThreat.velocity, front) >= -.7f)
            return;
        float sweep = 0f;
        if (!Collision.CheckAABBvLineCollision(center - new Vector2(14f, 21f), new Vector2(28f, 42f),
            shotStart, shotEnd, Math.Min(26f, Math.Max(guardThreat.width, guardThreat.height) * .50f), ref sweep))
            return;

        var spark = center;
        // Skip OnKill on purpose: intercepting an incoming projectile must not detonate its payload.
        guardThreat.active = false;
        weapon.NotifyGuardIntercept();
        guardThreat = null;
        nextIntercept = 15;
        blockPose = 15;
        Projectile.netUpdate = true;
        if (!Main.dedServ)
        {
            Terraria.Audio.SoundEngine.PlaySound(SoundID.Tink, spark);
            Lighting.AddLight(spark, new Vector3(.42f, .31f, .11f));
            for (int i = 0; i < 8; i++)
            {
                var d = Dust.NewDustPerfect(spark, DustID.GoldFlame,
                    front.RotatedBy(MathHelper.Lerp(-.88f, .88f, i / 7f)) * (1.5f + i * .18f), 65, default, .82f);
                d.noGravity = true;
            }
        }
    }

    public override void SendExtraAI(BinaryWriter writer)
    {
        writer.Write((byte)Math.Clamp(blockPose,0,100));
        writer.Write((byte)Math.Clamp(attackPose,0,100));
        writer.Write((sbyte)direction);
        writer.Write(windRotation);
        writer.Write((byte)((flying ? 1 : 0) | (hasNativeHoldout ? 2 : 0) | (ThreatReady ? 4 : 0)));
    }
    public override void ReceiveExtraAI(BinaryReader reader)
    {
        blockPose = reader.ReadByte();
        attackPose = reader.ReadByte();
        direction = reader.ReadSByte() >= 0 ? 1 : -1;
        windRotation = reader.ReadSingle();
        int state = reader.ReadByte();
        flying = (state & 1) != 0;
        hasNativeHoldout = (state & 2) != 0;
        ThreatReady = (state & 4) != 0;
    }

    public override void PostAI()
    {
        // A native player advances its walk cycle once per simulation tick, not per draw pass.
        if (Main.dedServ || Main.gamePaused || lastVisualUpdate == Main.GameUpdateCount || !Projectile.active
            || (uint)Projectile.owner >= Main.maxPlayers || !OperatorCatalog.TryGet(Id, out OperatorProfile profile))
            return;
        Player owner = Main.player[Projectile.owner];
        if (!owner.active) return;
        lastVisualUpdate = Main.GameUpdateCount;
        if (presentation != null)
        {
            presentation.Update(Projectile, weapon, direction, 1, false);
            return;
        }
        visual ??= OperatorVisual.Create(Mod, profile);
        visual.Center = Projectile.Center;
        visual.velocity = Projectile.velocity;
        // Combat targeting can look back at a nearby threat while the actor is walking
        // to its slot. Only a real attack or guard pose may override the travel-facing body.
        bool presenting = weapon.IsPresentingWeapon || hasNativeHoldout || attackPose > 0 || blockPose > 0;
        visual.direction = !IsInTransit && !presenting && MathF.Abs(Projectile.velocity.X) >= .55f
            ? Math.Sign(Projectile.velocity.X) : direction;
        int gravity = owner.gravDir < 0f ? -1 : 1;
        visual.gravDir = gravity;
        if (!IsInTransit)
        {
            // PlayerFrame expects exactly zero Y on footing, including when motion follows a slope.
            // At the apex of a jump an operator can have zero Y without actually being grounded.
            if (!flying && OperatorMotion.Grounded(Projectile, gravity))
                visual.velocity.Y = 0f;
            else if (visual.velocity.Y == 0f)
                visual.velocity.Y = .01f * gravity;
        }
        visual.controlJump = flying;
        visual.wet = Projectile.wet;
        visual.wingTime = flying ? Math.Max(1, owner.wingTimeMax) : 0f;
        visual.itemAnimation = visual.itemAnimationMax = visual.itemTime = visual.itemTimeMax = 0;
        visual.compositeFrontArm = visual.compositeBackArm = default;
        visual.wingsLogic = owner.wingsLogic;
        visual.wings = owner.wings;
        visual.equippedWings = owner.equippedWings;
        visual.cWings = owner.cWings;
        visual.ResetVisibleAccessories();
        Item previousVisualItem = visual.lastVisualizedSelectedItem;
        weapon.ApplyNativePose(visual);
        visual.PlayerFrame();
        visual.wingsLogic = owner.wingsLogic;
        visual.wings = owner.wings;
        visual.balloon = owner.balloon;
        visual.balloonFront = owner.balloonFront;
        visual.cBalloon = owner.cBalloon;
        visual.cBalloonFront = owner.cBalloonFront;
        visual.WingFrame(flying, ItemLoader.WingUpdate(visual, flying));
        visual.lastVisualizedSelectedItem = previousVisualItem;
    }

    public override bool PreDraw(ref Color lightColor)
    {
        if (presentation != null)
        {
            if (phaseOpacity > .01f) presentation.Draw(Projectile, lightColor, phaseOpacity);
            return false;
        }
        if (visual == null || phaseOpacity <= .01f) return false;
        Vector2 p = Projectile.Center - Main.screenPosition;
        visual.Center = Projectile.Center; // Projectile integration occurs after PostAI.
        Item previousVisualItem = visual.lastVisualizedSelectedItem;
        weapon.ApplyNativePose(visual);
        bool nativeHoldout = weapon.SignatureItem != null ? weapon.HasHoldout : hasNativeHoldout;
        bool displayingUse = nativeHoldout || weapon.IsPresentingWeapon;
        var carry = visual.GetModPlayer<OperatorCarryDrawState>();
        carry.FieldDraw = true;
        carry.DrawHands = !nativeHoldout && visual.ItemAnimationActive;
        carry.DrawReady = ThreatReady && !displayingUse && !carry.DrawHands && !IsInTransit;
        carry.DrawBack = !displayingUse && !carry.DrawHands && !carry.DrawReady;
        if (carry.DrawReady)
            visual.SetCompositeArmFront(true, Player.CompositeArmStretchAmount.ThreeQuarters,
                visual.direction * -.88f * visual.gravDir);
        carry.Signature = weapon.SignatureItem ?? visual.HeldItem;
        carry.SignatureScale = (carry.DrawBack || carry.DrawReady) && carry.Signature is { IsAir: false }
            ? weapon.SignatureScale(carry.Signature, visual) : 1f;
        try
        {
            Main.PlayerRenderer.DrawPlayer(Main.Camera, visual, visual.position, 0f, Vector2.Zero, 1f - phaseOpacity, 1f);
        }
        finally
        {
            carry.FieldDraw = false;
            carry.Signature = null;
            visual.lastVisualizedSelectedItem = previousVisualItem;
        }

        if (blockPose is > 0 and < 20)
        {
            Texture2D pix = TextureAssets.MagicPixel.Value;
            Vector2 center = p + new Vector2(direction*13f,visual.gravDir);
            Color tint = new Color(247,214,133) * (blockPose / 19f * .72f);
            DrawLine(pix,center-new Vector2(direction*5f,11f),center+new Vector2(direction*2f,-5),tint);
            DrawLine(pix,center+new Vector2(direction*2f,-5),center+new Vector2(direction*2f,5),tint);
            DrawLine(pix,center+new Vector2(direction*2f,5),center+new Vector2(-direction*5f,11),tint);
        }
        return false;
    }

    private static void DrawLine(Texture2D px,Vector2 from,Vector2 to,Color tint)
    {
        Vector2 v = to - from;
        Main.EntitySpriteDraw(px,from,new Rectangle(0,0,1,1),tint,v.ToRotation(),new Vector2(0f,.5f),
            new Vector2(v.Length(),1.45f),SpriteEffects.None);
    }
}

