using System;
using System.Collections.Generic;
using ArknightsMod.Content.Items.Weapons.Sniper.Exusiai;
using ArknightsMod.Content.Items.Weapons.Charged;
using ArknightsMod.Content.Projectiles.Charged;
using ArknightsMod.Content.Projectiles.Sniper.Exusiai;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.OperatorSupport;

internal sealed class OperatorAimFeedback
{
    private readonly Queue<Round> pending = new();
    private Round last;
    private NPC target;
    private int type, misses;
    private float speed;
    private ulong lastFireTick;
    internal int Misses => misses;
    internal float MeasuredSpeed => speed;
    internal float LeadWeight => Math.Clamp((misses - 2) * .34f, 0f, 1f);

    internal void Update(NPC current, bool clear)
    {
        if (!ReferenceEquals(current, target) || current?.type != type)
        {
            pending.Clear(); last = null; target = current; type = current?.type ?? -1;
            misses = 0;
        }
        if (current == null || !clear)
        {
            // Losing the shooting lane is not evidence that our aim was wrong.
            pending.Clear(); last = null; return;
        }
        ulong now = Main.GameUpdateCount;
        while (pending.TryPeek(out var round) && (round.Hit || now >= round.Due))
        {
            pending.Dequeue();
            if (ReferenceEquals(round, last)) last = null;
            misses = round.Hit ? Math.Max(0, misses - 3) : Math.Min(9, misses + 1);
        }
    }

    internal Round Register(Projectile shot, NPC current)
    {
        if (!ReferenceEquals(target, current) || target is not { active: true } || target.type != type) return null;
        float shotSpeed = shot.velocity.Length() * shot.MaxUpdates;
        if (!float.IsFinite(shotSpeed) || shotSpeed < 13f) return null;
        ulong now = Main.GameUpdateCount;
        if (last != null && lastFireTick == now) return last; // one result per trigger, not each Vector lane
        speed = shotSpeed;
        lastFireTick = now;
        ulong duration = (ulong)Math.Clamp(MathF.Ceiling(Vector2.Distance(shot.Center, target.Center) / shotSpeed) + 9, 10, 38);
        last = new Round(target, now + duration);
        if (pending.Count >= 28) pending.Dequeue();
        pending.Enqueue(last);
        return last;
    }

    internal sealed class Round(NPC target, ulong due)
    {
        internal ulong Due { get; } = due;
        internal bool Hit { get; private set; }
        internal void HitNPC(NPC npc) { if (ReferenceEquals(target, npc)) Hit = true; }
    }

    // Explicit fast straight fire. Homing and splitting special ammunition stays on its native path.
    internal static bool IsFastDirect(Item item) => item.ModItem is ExusiaiVector ||
        item.ModItem is ChargedOperatorWeapon { Kind: ChargedOperatorKind.Ambriel or ChargedOperatorKind.Andreana or ChargedOperatorKind.Firewatch or ChargedOperatorKind.Fartooth };
    internal static bool UsesFeedback(Item item, Item ammo) => IsFastDirect(item) &&
        (item.ModItem is ChargedOperatorWeapon || ammo == null || ammo.IsAir ||
            ammo.shoot is ProjectileID.Bullet or ProjectileID.BulletHighVelocity);

    internal static bool IsWatchedRound(Projectile shot) => shot.ModProjectile is ExusiaiVector_Bullet or ChargedOperatorShot ||
        shot.type is ProjectileID.Bullet or ProjectileID.BulletHighVelocity;
}
public sealed class OperatorStraightRound : GlobalProjectile
{
    public override bool InstancePerEntity => true;
    private OperatorAimFeedback.Round round;
    public override bool AppliesToEntity(Projectile entity, bool lateInstantiation) =>
        lateInstantiation && OperatorAimFeedback.IsWatchedRound(entity);
    public override void OnSpawn(Projectile projectile, IEntitySource source) =>
        round = OperatorWeaponRuntime.RegisterStraightRound(projectile);
    public override void OnHitNPC(Projectile projectile, NPC target, NPC.HitInfo hit, int damageDone)
    {
        if (damageDone > 0) round?.HitNPC(target);
    }
}

