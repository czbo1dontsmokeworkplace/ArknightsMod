using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using ArknightsMod.Content.Items.Weapons.Endfield.Perlica;
using ArknightsMod.Content.Items.Weapons.Endfield.Yvonne;
using ArknightsMod.Systems.Gameplay.Damage;

namespace ArknightsMod.Content.Items.Weapons.Endfield.Operators;

public abstract class OperatorAttack : ModProjectile, IEndfieldFx
{
    internal abstract Kit Kind { get; }
    internal Move Action => (Move)(int)Projectile.ai[0];
    internal int Step => (int)Projectile.ai[1];
    internal int Frames => (int)Projectile.ai[2];
    internal virtual int Life => Frames;
    internal int Age => 900 - Projectile.timeLeft;
    internal Player Owner => Main.player[Projectile.owner];
    internal bool Mine => Main.myPlayer == Projectile.owner;
    internal bool Held => Owner.HeldItem.ModItem is OperatorWeapon item && item.Kind == Kind;
    internal OperatorState State => Owner.GetModPlayer<OperatorPlayer>().State(Kind);
    internal Vector2 Hand => Owner.MountedCenter;
    internal Vector2 Axis => (Point - Origin).SafeNormalize(Vector2.UnitX * Owner.direction);
    internal int Face => Axis.X < 0 ? -1 : 1;
    internal bool Heavy => Action == Move.Normal && Step == (Kind == Kit.Gilberta ? 3 : 4);
    // Projectile slots and identities get reused during a combo. Roll once on
    // spawn and transmit the roll with the pose, independent of gameplay RNG.
    private ushort variation;
    internal int Seed => variation;
    internal static float Rand(int n)
    {
        uint x = unchecked((uint)(n + 1049) * 2654435761u);
        return (unchecked((x ^ (x >> 12)) * 2246822519u) & 65535) / 65535f;
    }
    internal float Sample(int channel) => Rand(Seed * 397 ^ channel);
    internal float Signed(int channel) => Sample(channel) * 2f - 1f;
    internal static float EaseOut(float time)
    {
        float t = Math.Clamp(time, 0, 1);
        return t * (2f - t);
    }
    internal Vector2 Origin, Point;
    private int targetSlot = -1, targetType;
    private int phase = -1;
    private int immunity;
    private HashSet<int> victims;
    private bool rewarded;
    private float power, radius;
    private Vector2 start, end;

    internal static DamageClass Class(Kit k) => k switch
    {
        Kit.Gilberta => DamageClass.Magic, Kit.Typhoeus => DamageClass.Ranged, _ => DamageClass.Melee
    };

    internal static int TypeFor(Kit k) => k switch
    {
        Kit.Chen => ModContent.ProjectileType<RiverCut>(),
        Kit.Gilberta => ModContent.ProjectileType<GravityLens>(),
        Kit.Endmin => ModContent.ProjectileType<OriginiumSequence>(),
        Kit.Kay => ModContent.ProjectileType<PicnicStrike>(),
        _ => ModContent.ProjectileType<HuntArrow>()
    };

    internal static bool Spawn(IEntitySource source, Player p, Kit kit, Move action, int step, int frames,
        Vector2 point, NPC target, int damage, float kb, Vector2? from = null)
    {
        Vector2 origin = from ?? p.MountedCenter;
        int id = Projectile.NewProjectile(source, origin, Vector2.Zero, TypeFor(kit), damage, kb,
            p.whoAmI, (int)action, step, frames);
        if (!Main.projectile.IndexInRange(id)) return false;
        var proj = Main.projectile[id];
        var a = (OperatorAttack)proj.ModProjectile;
        a.Origin = origin;
        a.Point = point;
        a.targetSlot = target?.whoAmI ?? -1;
        a.targetType = target?.type ?? 0;
        proj.netUpdate = true;
        return true;
    }

    internal bool FollowUp(Move action, Vector2 at, NPC target, int frames, int step = 0, Vector2? from = null) =>
        Mine && Held && Spawn(Projectile.GetSource_FromThis(), Owner, Kind, action, step, frames,
            at, target, Projectile.damage, Projectile.knockBack, from);

    public override string Texture => "Terraria/Images/MagicPixel";
    public override string LocalizationCategory => "Projectiles.Operators";
    public override void SetStaticDefaults() => ProjectileID.Sets.DrawScreenCheckFluff[Type] = 1300;
    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 16;
        Projectile.timeLeft = 900;
        Projectile.penetrate = -1;
        Projectile.DamageType = Class(Kind);
        Projectile.tileCollide = false;
        Projectile.ignoreWater = Projectile.friendly = Projectile.usesLocalNPCImmunity = true;
        Projectile.localNPCHitCooldown = -1;
    }

    public override void OnSpawn(IEntitySource source)
    {
        if (Mine) variation = (ushort)Random.Shared.Next(65536);
        if (Kind == Kit.Gilberta) Projectile.GetGlobalProjectile<ArtsProjectileMarker>().IsArtsDamage = true;
    }
    public override bool ShouldUpdatePosition() => false;
    public override bool CanHitPvp(Player target) => false;
    public override void SendExtraAI(BinaryWriter w)
    {
        w.Write((ushort)Age);
        w.Write(Origin.X); w.Write(Origin.Y); w.Write(Point.X); w.Write(Point.Y);
        w.Write((short)targetSlot); w.Write(targetType);
        w.Write(variation);
    }
    public override void ReceiveExtraAI(BinaryReader r)
    {
        Projectile.timeLeft = Math.Clamp(900 - r.ReadUInt16(), 1, 900);
        Origin = new Vector2(r.ReadSingle(), r.ReadSingle());
        Point = new Vector2(r.ReadSingle(), r.ReadSingle());
        targetSlot = r.ReadInt16();
        targetType = r.ReadInt32();
        variation = r.ReadUInt16();
    }

    internal bool IsTarget(NPC n) => targetSlot < 0 || (n.whoAmI == targetSlot && n.type == targetType);
    internal void Track(float maxRange)
    {
        if (!Main.npc.IndexInRange(targetSlot)) return;
        NPC n = Main.npc[targetSlot];
        if (n.type == targetType && n.CanBeChasedBy() && n.WithinRange(Point, 95) &&
            n.WithinRange(Origin, maxRange) && ArtsAreaHit.Clear(Origin, n)) Point = n.Center;
    }

    internal void Pose(float angle, bool both = false)
    {
        if (!Held) return;
        Owner.ChangeDir(Face);
        Owner.heldProj = Projectile.whoAmI;
        float arm = angle * Owner.gravDir - MathHelper.PiOver2;
        Owner.SetCompositeArmFront(true, Player.CompositeArmStretchAmount.Full, arm);
        if (both) Owner.SetCompositeArmBack(true, Player.CompositeArmStretchAmount.ThreeQuarters, arm);
    }

    public sealed override void AI()
    {
        power = 0;
        if (!Owner.active || Owner.dead || Frames < 1 || Age >= Life ||
            !float.IsFinite(Vector2.DistanceSquared(Origin, Point)) || !Point.WithinRange(Origin, 1450f) ||
            !Owner.WithinRange(Origin, 2000) || !Held)
        {
            Projectile.Kill();
            return;
        }
        UpdateAction();
    }

    internal abstract void UpdateAction();
    internal void Sound(SoundStyle fx, float volume, float pitch = 0)
    {
        if (!Main.dedServ)
            SoundEngine.PlaySound(fx with { Volume = volume, Pitch = pitch }, Projectile.Center);
    }
    internal void Light(Vector2 at, Vector3 rgb)
    {
        if (!Main.dedServ) Lighting.AddLight(at, rgb);
    }

    // One immunity window for each real strike. A worm or a large enemy overlapping
    // several parts of a sweep can only take damage once in that window.
    internal void Hit(int pulse, Vector2 center, float r, float factor) => Hit(pulse, center, center, r, factor);
    internal void Hit(int pulse, Vector2 a, Vector2 b, float r, float factor)
    {
        if (phase != pulse)
        {
            if (phase != -1) Array.Clear(Projectile.localNPCImmunity);
            victims?.Clear();
            phase = pulse;
        }
        start = a; end = b; radius = r; power = factor;
    }
    public override bool? CanDamage() => power > 0 ? null : false;
    public override bool? Colliding(Rectangle box, Rectangle other)
    {
        if (ArtsAreaHit.Inside(start, other, radius) || ArtsAreaHit.Inside(end, other, radius)) return true;
        float d = 0;
        return start != end && Collision.CheckAABBvLineCollision(other.TopLeft(), other.Size(), start, end, 2 * radius, ref d);
    }
    public override bool? CanHitNPC(NPC n)
    {
        if (!ArtsAreaHit.CanTarget(n) || n.immortal || victims?.Contains(WandererTargeting.Root(n).whoAmI) == true ||
            !ArtsAreaHit.Clear(Projectile.Center, n) || !ArtsAreaHit.Clear(Hand, n)) return false;
        return n.immune[Projectile.owner] > 0 ? Owner.CanNPCBeHitByPlayerOrPlayerProjectile(n, Projectile) : null;
    }
    public override void ModifyHitNPC(NPC n, ref NPC.HitModifiers modifiers)
    {
        immunity = n.immune[Projectile.owner];
        modifiers.SourceDamage *= power;
        if (Action == Move.Normal && EndfieldCombat.Staggered(n) && n.WithinRange(Hand, 142)) modifiers.SourceDamage *= 1.62f;
        Modify(n, ref modifiers);
    }

    public override void OnHitNPC(NPC n, NPC.HitInfo hit, int damageDone)
    {
        if (immunity > 0) n.immune[Projectile.owner] = Math.Max(n.immune[Projectile.owner], immunity);
        NPC root = WandererTargeting.Root(n);
        if (!(victims ??= []).Add(root.whoAmI) || !Mine || !Held) return;
        bool first = !rewarded && ArtsTyrantPlayer.Rewards(root);
        if (first)
        {
            rewarded = true;
            State.Gain(Action switch
            {
                Move.Normal => Heavy ? 22 : 9, Move.Skill => 15, Move.Chain => 12, Move.Air => 10, _ => 0
            });
        }
        if (Action == Move.Normal && n.WithinRange(Hand, 142) && EndfieldCombat.Staggered(n))
        {
            EndfieldCombat.Execute(n);
            if (first) EndfieldCombat.Recover(Owner, 25);
        }
        else if (Action is Move.Normal or Move.Skill) EndfieldCombat.AddStagger(n, Heavy ? 17 : 3);
        Impact(root, first);
    }

    internal virtual void Modify(NPC n, ref NPC.HitModifiers modifiers) { }
    internal virtual void Impact(NPC n, bool first) { }
    public override bool PreDraw(ref Color lightColor) => false;
    public abstract void DrawEndfieldFx();
}

// Use synchronized debuffs for movement on each simulation. Bosses, linked
// segments and anchored NPCs keep their AI.
public abstract class OperatorMark : ModBuff
{
    public override string LocalizationCategory => "Buffs.Operators";
    public override string Texture => "Terraria/Images/Buff_" + BuffID.ShadowFlame;
    public override void SetStaticDefaults()
    {
        Main.debuff[Type] = true;
        Main.buffNoSave[Type] = true;
        BuffID.Sets.IsATagBuff[Type] = true;
        if (this is PrismLock or VerdantMark) BuffID.Sets.CanBeRemovedByNetMessage[Type] = true;
    }
}
public sealed class VerdantMark : OperatorMark { }
public sealed class PrismLock : OperatorMark { }
public sealed class WindBreak : OperatorMark { }
public sealed class LowGravity : OperatorMark { }
public sealed class AirLift : OperatorMark { }
public sealed class BrambleSnare : OperatorMark { }

public sealed partial class OperatorStatus : GlobalNPC
{
    internal static bool Movable(NPC n) => n.active && !n.friendly && n.knockBackResist > 0 && !n.boss &&
        n.realLife < 0 && !n.dontTakeDamage && !n.immortal && n.type != NPCID.TargetDummy &&
        !NPCID.Sets.ShouldBeCountedAsBoss[n.type];

    public override void PostAI(NPC npc)
    {
        if (!Movable(npc)) return;
        bool field = npc.HasBuff<LowGravity>();
        if (npc.HasBuff<PrismLock>()) npc.velocity *= .12f;
        else if (field || npc.HasBuff<BrambleSnare>()) npc.velocity *= .77f;
        if (npc.HasBuff<AirLift>())
        {
            int left = npc.buffTime[npc.FindBuffIndex(ModContent.BuffType<AirLift>())];
            npc.velocity.Y = left > 17 ? -4.1f : field ? -.18f : Math.Min(0, npc.velocity.Y * .82f);
            if (field && left <= 2) npc.buffTime[npc.FindBuffIndex(ModContent.BuffType<AirLift>())] = 3;
        }
    }

    public override void ModifyIncomingHit(NPC npc, ref NPC.HitModifiers modifiers)
    {
        if (npc.HasBuff<LowGravity>() && modifiers.DamageType.CountsAsClass(DamageClass.Magic))
            modifiers.FinalDamage *= EndfieldCombat.DefenseBroken(npc) || npc.HasBuff<WindBreak>() ? 1.28f : 1.16f;
    }
}
