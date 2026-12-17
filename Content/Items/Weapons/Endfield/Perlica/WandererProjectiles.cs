using System;
using System.Collections.Generic;
using System.IO;
using ArknightsMod.Systems.Gameplay.Damage;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Items.Weapons.Endfield.Perlica;

// Stationary casts store the relay offset in velocity. ai[0] selects the phase,
// ai[1..2] track the original target.
public abstract class WandererAttack : ModProjectile, IEndfieldFx
{
    private HashSet<int> struck;
    protected bool IsOwner => Projectile.owner == Main.myPlayer;
    protected Player Owner => Main.player[Projectile.owner];
    protected WildWandererPlayer State => Owner.GetModPlayer<WildWandererPlayer>();
    protected abstract int Lifetime { get; }
    protected abstract int Impact { get; }
    protected int Age => Lifetime - Projectile.timeLeft;
    protected int Phase => (int)Projectile.ai[0];
    protected int After => Age - Impact;
    protected Vector2 Point => Projectile.Center;
    protected int Facing => Point.X < Owner.MountedCenter.X ? -1 : 1;
    protected Vector2 Hand => Owner.MountedCenter + new Vector2(Facing * 19, -7 * Owner.gravDir);
    protected bool First => struck?.Count == 1;
    protected NPC Target
    {
        get
        {
            int slot = (int)Projectile.ai[1] - 1;
            if (!Main.npc.IndexInRange(slot)) return null;
            NPC target = Main.npc[slot];
            return target.active && target.type == (int)Projectile.ai[2] && target.life > 0 ? target : null;
        }
    }

    internal static bool Cast<T>(IEntitySource source, Player owner, Vector2 point, NPC target,
        int baseDamage, int percent, float kb, int phase = 0) where T : ModProjectile
    {
        // One common conversion retains Endfield's stage ratios at Terraria's lower base damage.
        int damage = Math.Max(1, (int)MathF.Round(baseDamage * percent * .045f));
        int index = Projectile.NewProjectile(source, point, Vector2.Zero, ModContent.ProjectileType<T>(), damage,
            kb, owner.whoAmI, phase, target?.whoAmI + 1 ?? 0, target?.type ?? 0);
        return Main.projectile.IndexInRange(index);
    }

    public override string Texture => "Terraria/Images/MagicPixel";
    public override void SetStaticDefaults() => ProjectileID.Sets.DrawScreenCheckFluff[Type] = 1200;
    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 12;
        Projectile.friendly = true;
        Projectile.DamageType = DamageClass.Magic;
        Projectile.penetrate = -1;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.usesLocalNPCImmunity = true;
        Projectile.localNPCHitCooldown = -1;
        Projectile.timeLeft = Lifetime;
    }

    public override bool ShouldUpdatePosition() => false;
    public override bool CanHitPvp(Player target) => false;
    public override bool? CanDamage() => After is >= 0 and <= 2 ? null : false;

    public override void SendExtraAI(BinaryWriter writer) => writer.Write((ushort)Projectile.timeLeft);
    public override void ReceiveExtraAI(BinaryReader reader) => Projectile.timeLeft = Math.Clamp((int)reader.ReadUInt16(), 1, Lifetime);

    public override void OnSpawn(IEntitySource source) =>
        Projectile.GetGlobalProjectile<ArtsProjectileMarker>().IsArtsDamage = true;

    public override bool? CanHitNPC(NPC target) =>
        struck?.Contains(WandererTargeting.Root(target).whoAmI) == true ? false : null;

    protected bool Register(NPC npc)
    {
        NPC root = WandererTargeting.Root(npc);
        if (!(struck ??= []).Add(root.whoAmI) || !IsOwner) return false;
        return root.type != NPCID.TargetDummy && !root.SpawnedFromStatue && root.lifeMax > 5;
    }

    protected bool Overlap(Rectangle box, float rx, float ry)
    {
        Vector2 nearest = Vector2.Clamp(Point, box.TopLeft(), box.BottomRight());
        return ((nearest - Point) / new Vector2(rx, ry)).LengthSquared() <= 1f &&
            Collision.CanHitLine(Point, 1, 1, nearest, 1, 1);
    }

    protected static void Play(SoundStyle style, Vector2 at, float volume, float pitch)
    {
        if (!Main.dedServ) SoundEngine.PlaySound(style with { Volume = volume, Pitch = pitch, MaxInstances = 4 }, at);
    }

    protected bool Track(int lockUntil, float range = 860f)
    {
        if (!Owner.active || Owner.dead)
        {
            Projectile.Kill();
            return false;
        }
        if (Age <= lockUntil && Target is NPC target && target.WithinRange(Owner.MountedCenter, range) &&
            target.WithinRange(Point, 96f) && Collision.CanHitLine(Owner.MountedCenter, 1, 1, target.Center, 1, 1))
            Projectile.Center = target.Center;
        if (Age == lockUntil && IsOwner) Projectile.netUpdate = true;
        return true;
    }

    protected void Pose(float lift, bool both = false)
    {
        if (Owner.HeldItem.ModItem is not WildWanderer) return;
        Owner.heldProj = Projectile.whoAmI;
        Owner.ChangeDir(Facing);
        float angle = -Facing * MathHelper.PiOver2;
        Owner.SetCompositeArmFront(true, Player.CompositeArmStretchAmount.Full, angle - lift * Facing * Owner.gravDir);
        if (both) Owner.SetCompositeArmBack(true, Player.CompositeArmStretchAmount.Full, -angle + lift * .6f * Facing);
    }

    public abstract void DrawEndfieldFx();
    public override bool PreDraw(ref Color lightColor) => false;
}

public sealed class WandererPulse : WandererAttack
{
    // Keep the two-bit combo stage and the casting side together in synchronized ai[0].
    internal const int SecondUnit = 4;
    private bool Secondary => (Phase & SecondUnit) != 0;
    private int Stage => Phase & 3;
    private int Side => Secondary ? -Facing : Facing;
    private Vector2 Emitter => Secondary ? Owner.MountedCenter + new Vector2(Side * 19, -18 * Owner.gravDir) : Hand;
    private bool Heavy => Stage == 3;
    protected override int Lifetime => 88;
    protected override int Impact => Heavy ? 60 : 24;
    private int Recovery => Stage == 0 ? 12 : 23;

    public override void AI()
    {
        if (!Track(Impact - 1)) return;
        if (After >= Recovery) { Projectile.Kill(); return; }
        if (Secondary) return; // One pose, sound and camera impulse per pair.
        Pose(WandererVisuals.Lift(Stage, Age, Impact), true);
        if (Age == 3) Play(SoundID.Item8, Hand, Heavy ? .54f : .26f, Heavy ? -.48f : .03f + Stage * .16f);
        if (After == -8 && Heavy) Play(SoundID.Item4, Point, .4f, .35f);
        if (After != 0) return;
        Play(Heavy ? SoundID.Item122 : SoundID.Item93, Point, Heavy ? .64f : .33f, Heavy ? -.35f : .16f + Stage * .13f);
        WandererVisuals.Impact(Point, Heavy ? 1.2f : .5f + .1f * Stage, Projectile.identity, Heavy);
    }

    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) =>
        Overlap(targetHitbox, Heavy ? 68 : 25, Heavy ? 42 : 25);

    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
    {
        bool rewards = Register(target);
        // Both pulses deal damage. Only the primary awards resources and triggers the combo.
        if (Secondary || (!rewards && !(IsOwner && target.type == NPCID.TargetDummy))) return;
        if (Heavy) EndfieldCombat.AddStagger(target, 15);
        if (!First) return;
        if (rewards) State.Gain(Heavy ? 5 : 2);
        if (Heavy && rewards) EndfieldCombat.Recover(Owner, 24);
        if (target.life <= 0 || !State.Combo.CanPulse || Owner.HeldItem.ModItem is not WildWanderer) return;
        if (WandererAttack.Cast<WandererStrike>(Projectile.GetSource_FromThis(), Owner, target.Center, target,
            Owner.GetWeaponDamage(Owner.HeldItem), 80, Projectile.knockBack, (int)WandererStrikeKind.Flash))
            State.Combo.Pulse(120);
    }

    public override void DrawEndfieldFx() => WandererVisuals.Breach(Emitter, Point, Side, Stage, Age, Impact, Projectile.identity);
    public override bool PreDraw(ref Color lightColor)
    {
        WandererVisuals.DrawUnit(Emitter, Side, Stage, Age, Impact);
        return false;
    }
}

public sealed class WandererExecution : WandererAttack
{
    protected override int Lifetime => 56;
    protected override int Impact => 29;
    public override bool? CanHitNPC(NPC target) =>
        target == Target && EndfieldCombat.Staggered(target) ? base.CanHitNPC(target) : false;

    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) => Overlap(targetHitbox, 58, 58);
    public override void AI()
    {
        if (!Track(Impact - 1)) return;
        Pose(After < 0 ? 1.15f : -.55f, true);
        if (After == -24) Play(SoundID.Item29, Hand, .43f, -.28f);
        if (After != 0) return;
        Play(SoundID.Item122, Point, .7f, -.63f);
        WandererVisuals.Impact(Point, 1.56f, Projectile.identity, true);
    }

    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
    {
        if (!Register(target)) return;
        EndfieldCombat.Execute(target);
        EndfieldCombat.Recover(Owner, 50);
        State.Gain(8);
    }

    public override void DrawEndfieldFx() => WandererVisuals.Execution(Hand, Point, Facing, After, Projectile.identity);
}

internal enum WandererStrikeKind { Bolt, Flash, Relay }

public sealed class WandererStrike : WandererAttack
{
    protected override int Lifetime => 70;
    private const int LockedBolt = 4, EmptyBolt = 8, SuppressRewards = 16, AlreadyIonized = 32;
    private const int LaneShift = 6;
    private WandererStrikeKind Kind => (WandererStrikeKind)(Phase & 3);
    private bool IsBattle => Kind == WandererStrikeKind.Bolt && (Phase & LockedBolt) != 0;
    private bool Empty => (Phase & EmptyBolt) != 0;
    private bool SecondaryBolt => IsBattle && (Phase >> LaneShift) != 0;

    internal static bool CastBattleVolley(IEntitySource source, Player player, int damage, float knockback)
    {
        const float castRange = 690f, cursorRange = 245f;
        Vector2 origin = player.MountedCenter;
        Vector2 aim = WandererTargeting.Aim(player, castRange, 145f, out NPC primary);
        Vector2 cursor = WandererTargeting.ClampPoint(origin, Main.MouseWorld, castRange);
        var targets = new NPC[3];
        targets[0] = primary;
        NPC primaryRoot = primary == null ? null : WandererTargeting.Root(primary);
        bool boss = primaryRoot != null && (primaryRoot.boss || primary.boss);
        if (boss)
        {
            targets[1] = targets[2] = primary;
        }
        else
        {
            var chosen = new HashSet<int>();
            if (primaryRoot != null) chosen.Add(primaryRoot.whoAmI);
            for (int lane = primary == null ? 0 : 1; lane < 3; lane++)
            {
                NPC best = null;
                float distance = cursorRange * cursorRange;
                foreach (NPC candidate in Main.ActiveNPCs)
                {
                    if (!candidate.CanBeChasedBy() || !candidate.WithinRange(origin, castRange)) continue;
                    NPC root = WandererTargeting.Root(candidate);
                    if (root.boss || candidate.boss || chosen.Contains(root.whoAmI)) continue;
                    Vector2 nearest = Vector2.Clamp(cursor, candidate.position, candidate.position + candidate.Size);
                    float current = Vector2.DistanceSquared(cursor, nearest);
                    if (current >= distance || !Collision.CanHitLine(origin, 1, 1, candidate.Center, 1, 1)) continue;
                    best = candidate;
                    distance = current;
                }
                if (best == null) break;
                targets[lane] = best;
                chosen.Add(WandererTargeting.Root(best).whoAmI);
            }
        }

        bool cast = false;
        for (int lane = 0; lane < 3; lane++)
        {
            NPC target = targets[lane];
            if (target == null && (lane != 0 || targets[0] != null)) continue;
            int flags = LockedBolt | (lane << LaneShift);
            if (target == null) flags |= EmptyBolt;
            if (lane > 0) flags |= SuppressRewards;
            if (target != null && WandererProtocolNPC.Ionized(target)) flags |= AlreadyIonized;
            Vector2 point = target?.Center ?? aim;
            // A boss takes all three visible hits, sharing one single-target damage budget.
            int strength = boss ? (lane == 0 ? 60 : 59) : 178;
            cast |= Cast<WandererStrike>(source, player, point, target, damage, strength, knockback * 1.25f, flags);
        }
        return cast;
    }

    protected override int Impact => Kind switch { WandererStrikeKind.Bolt => 30, WandererStrikeKind.Flash => 39, _ => 8 };

    public override bool? CanDamage() => Empty ? false : base.CanDamage();

    public override bool? CanHitNPC(NPC target) =>
        (IsBattle || Kind != WandererStrikeKind.Bolt) && target != Target ? false : base.CanHitNPC(target);

    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) =>
        Kind == WandererStrikeKind.Bolt ? Overlap(targetHitbox, 95, 76) : Overlap(targetHitbox, 48, 48);

    public override void AI()
    {
        if (!Track(Impact - 1, 1024)) return;
        if (After > 31) { Projectile.Kill(); return; }
        bool bolt = Kind == WandererStrikeKind.Bolt;
        if (bolt && !SecondaryBolt && After < 20) Pose(MathHelper.SmoothStep(-.3f, 1.54f, Age / 26f), true);
        if (Age == 1 && Kind != WandererStrikeKind.Relay && !SecondaryBolt)
            Play(SoundID.Item4, Hand, .44f, bolt ? .17f : .6f);
        if (After != 0) return;
        if (!SecondaryBolt)
        {
            Play(bolt ? SoundID.Item122 : SoundID.Item93, Point, bolt ? .72f : .49f, bolt ? -.28f : .36f);
            WandererVisuals.Impact(Point, bolt ? 1.33f : .9f, Projectile.identity, bolt);
        }
    }

    public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers)
    {
        if (Kind == WandererStrikeKind.Bolt && (IsBattle ? (Phase & AlreadyIonized) != 0 : WandererProtocolNPC.Ionized(target)))
            modifiers.SourceDamage *= 1.30f;
    }

    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
    {
        if (!Register(target)) return;
        NPC root = WandererTargeting.Root(target);
        if (Kind == WandererStrikeKind.Bolt)
        {
            root.AddBuff(ModContent.BuffType<WandererIonization>(), 600);
            EndfieldCombat.AddStagger(root, (Phase & SuppressRewards) != 0 ? 3 : 10);
            if (First && (Phase & SuppressRewards) == 0) State.Gain(10);
            return;
        }

        EndfieldCombat.AddStagger(root, 10);
        root.AddBuff(ModContent.BuffType<WandererConductivity>(), 300);
        if (Kind != WandererStrikeKind.Flash || !First) return;
        State.Gain(10);
        // Physical Vulnerability is represented by the game's defense-breaking debuffs.
        if (!EndfieldCombat.DefenseBroken(root)) return;
        NPC second = null;
        float best = 310 * 310;
        foreach (NPC near in Main.ActiveNPCs)
        {
            if (!near.CanBeChasedBy() || WandererTargeting.Root(near) == root) continue;
            float distance = near.DistanceSQ(Point);
            if (distance >= best || !Collision.CanHitLine(Point, 1, 1, near.Center, 1, 1)) continue;
            best = distance;
            second = near;
        }
        if (second != null)
            Projectile.NewProjectile(Projectile.GetSource_FromThis(), second.Center, Point - second.Center, Type,
                Projectile.damage, Projectile.knockBack * .7f, Projectile.owner, (int)WandererStrikeKind.Relay,
                second.whoAmI + 1, second.type);
    }

    public override void DrawEndfieldFx() =>
        WandererVisuals.Strike(Hand, Point, Facing, Kind, Projectile.velocity, Age, After, Projectile.identity,
            IsBattle ? Phase >> LaneShift : 0);

    public override bool PreDraw(ref Color lightColor)
    {
        if (Kind == WandererStrikeKind.Bolt && !SecondaryBolt && After < 20) WandererVisuals.DrawUnit(Hand, Facing, 4, Age, Impact);
        return false;
    }
}

public sealed class WandererOrbitalDrop : WandererAttack
{
    protected override int Lifetime => 202;
    protected override int Impact => 119;
    internal const float MaxRadius = 205f;
    internal static float RadiusAt(int after) => MathHelper.Lerp(60, MaxRadius, MathHelper.SmoothStep(0, 1, after / 11f));
    public override bool? CanDamage() => After is >= 0 and <= 13 ? null : false;
    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) =>
        Overlap(targetHitbox, RadiusAt(After), RadiusAt(After) * .73f);

    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
    {
        if (Register(target)) EndfieldCombat.AddStagger(target, 20);
    }

    public override void AI()
    {
        if (!Track(Impact - 11, 1160)) return;
        if (After <= 14) Pose(MathHelper.SmoothStep(.15f, 1.23f, Age / 76f) -
            MathHelper.SmoothStep(0, 1.37f, (Age - 84) / 14f), true);
        if (Age == 3) Play(SoundID.Item4, Hand, .56f, -.48f);
        if (Age == 49) Play(SoundID.Item29, Hand, .48f, -.38f);
        if (Age == 95) Play(SoundID.Item8, Point, .57f, -.55f);
        if (After == 0)
        {
            Play(SoundID.Item62, Point, .82f, -.55f);
            Play(SoundID.Item122, Point, .68f, -.59f);
            WandererVisuals.Impact(Point, 2.15f, Projectile.identity, true);
        }
        if (After == 9) Play(SoundID.Item14, Point, .54f, -.54f);
    }

    public override void DrawEndfieldFx() => WandererVisuals.Orbital(Hand, Point, Facing, Age, After, Projectile.identity);

    public override bool PreDraw(ref Color lightColor)
    {
        WandererVisuals.Wreckage(Point, Facing, After, Projectile.identity);
        return false;
    }
}
