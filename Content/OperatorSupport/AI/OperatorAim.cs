using System;
using ArknightsMod.Content.Items.Weapons.Sniper.Fiammetta;
using ArknightsMod.Content.Items.Weapons.Sniper.Catapult;
using ArknightsMod.Content.Items.Weapons.Sniper.Meteorite;
using ArknightsMod.Content.Items.Weapons.Sniper.Wisadel;
using ArknightsMod.Content.Projectiles.Sniper.Fiammetta;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.GameContent;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.OperatorSupport;

// Produces a virtual cursor for native Terraria attacks; never changes a spawned shot's motion or hits.
internal sealed class OperatorAim
{
    private NPC sampled;
    private int sampledType;
    private Vector2 previous, estimated;
    private ulong timestamp;

    internal void Observe(NPC target)
    {
        if (target == null) { sampled = null; return; }
        ulong time = Main.GameUpdateCount;
        if (ReferenceEquals(sampled, target) && sampledType == target.type && timestamp == time) return;
        Vector2 reported = SafeVelocity(target.velocity);
        if (ReferenceEquals(sampled, target) && sampledType == target.type && time > timestamp && time - timestamp <= 4)
        {
            Vector2 delta = (target.Center - previous) / (float)(time - timestamp);
            // Ignore teleport discontinuities and nominal velocities from NPCs which don't integrate them.
            if (delta.LengthSquared() <= 46f * 46f)
                estimated = Vector2.Lerp(estimated, delta, Vector2.Dot(estimated, delta) < 0 ? .92f : .78f);
            else
                estimated = reported * .45f;
        }
        else estimated = reported;
        sampled = target;
        sampledType = target.type;
        previous = target.Center;
        timestamp = time;
    }

    internal Vector2 Velocity(NPC target) =>
        ReferenceEquals(sampled, target) && sampledType == target.type && Main.GameUpdateCount - timestamp <= 3
            ? estimated : SafeVelocity(target.velocity);

    private static Vector2 SafeVelocity(Vector2 v) =>
        !float.IsFinite(v.X) || !float.IsFinite(v.Y) || v.LengthSquared() > 46f * 46f ? Vector2.Zero : v;

    internal static bool IsMortar(Item held) => held != null &&
        (held.ModItem is FiammettaHandCannon or CatapultLauncher or MeteoriteCannon ||
         ContentSamples.ProjectilesByType.TryGetValue(held.shoot, out Projectile shot) && shot.ModProjectile is FiammettaMortarShell);

    internal static float NativeSpeed(Item item, Item ammo)
    {
        if (item.ModItem is WisadelCannon) return 48f; // native 16 pixels per sub-update, three updates per frame
        float speed = item.shootSpeed;
        int type = item.shoot;
        if (ammo is { IsAir: false })
        {
            speed += ammo.shootSpeed;
            if (ammo.shoot > ProjectileID.None) type = ammo.shoot;
        }
        if (ContentSamples.ProjectilesByType.TryGetValue(type, out Projectile p))
            speed *= Math.Clamp(p.extraUpdates + 1, 1, 6);
        return float.IsFinite(speed) && speed >= 3f ? speed : 0f;
    }

    internal static Vector2 Advance(Vector2 position, Vector2 velocity, float ticks, float limit)
    {
        Vector2 advance = SafeVelocity(velocity) * ticks;
        float length = advance.Length();
        return position + (length > limit ? advance * (limit / length) : advance);
    }

    internal static Vector2 Intercept(Vector2 origin, Vector2 position, Vector2 velocity, float speed)
    {
        if (speed < 1f || velocity.LengthSquared() < .12f) return position;
        Vector2 offset = position - origin;
        float a = velocity.LengthSquared() - speed * speed, b = 2f * Vector2.Dot(offset, velocity);
        float c = offset.LengthSquared();
        float travel = MathF.Sqrt(c) / speed;
        float d = b * b - 4f * a * c;
        if (MathF.Abs(a) < .0001f)
        {
            if (b < -.0001f) travel = -c / b;
        }
        else if (d >= 0f)
        {
            float root = MathF.Sqrt(d);
            float near = (-b - root) / (2f * a), far = (-b + root) / (2f * a);
            if (near > 0f && far > 0f) travel = Math.Min(near, far);
            else if (near > 0f || far > 0f) travel = Math.Max(near, far);
        }
        return Advance(position, velocity, Math.Clamp(travel, 0f, 18f), 160f);
    }

    internal static Vector2 Contact(Vector2 origin, NPC target) => Vector2.Clamp(origin,
        new Vector2(target.Hitbox.Left + 2, target.Hitbox.Top + 2),
        new Vector2(Math.Max(target.Hitbox.Left + 2, target.Hitbox.Right - 2),
            Math.Max(target.Hitbox.Top + 2, target.Hitbox.Bottom - 2)));

    private static bool Free(Vector2 p) =>
        p.X >= 16 && p.Y >= 16 && p.X < Main.maxTilesX * 16 - 16 && p.Y < Main.maxTilesY * 16 - 16 &&
        !Collision.SolidCollision(p - new Vector2(2, 2), 4, 4);

    private static bool Clear(Vector2 from, Vector2 to) => Free(to) && Collision.CanHitLine(from, 2, 2, to, 2, 2);

    internal static bool TryVisiblePoint(Vector2 origin, NPC target, out Vector2 point)
    {
        point = target.Center;
        if (Clear(origin, point)) return true;
        point = Contact(origin, target);
        if (Clear(origin, point)) return true;
        point = target.Center - new Vector2(0f, target.height * .30f);
        if (Clear(origin, point)) return true;
        point = target.Center + new Vector2(0f, target.height * .30f);
        return Clear(origin, point);
    }

    private static bool TryDropPoint(NPC target, float gravity, out Vector2 point)
    {
        point = target.Center - Vector2.UnitY * (target.height * .23f * gravity);
        if (Free(point)) return true;
        point = target.Center;
        return Free(point);
    }

    internal static bool CanEngage(Vector2 origin, NPC target, float reach, bool mortar, float gravity, bool throughWalls = false)
    {
        if (target == null || Vector2.DistanceSquared(origin, Contact(origin, target)) > reach * reach)
            return false;
        return throughWalls || (mortar ? TryDropPoint(target, gravity, out _) : TryVisiblePoint(origin, target, out _));
    }

    internal Vector2 MortarPoint(NPC target, Vector2 origin, float gravity, float reach)
    {
        if (!TryDropPoint(target, gravity, out Vector2 point)) return target.Center;
        // While the shell stages the native weapon still reads the cursor. Only account for
        // the short final dive here, rather than extrapolating a whole initial flight on every frame.
        float duration = Math.Clamp((600f + (point.Y - origin.Y) * gravity) / 135f + 1f, 3f, 9f);
        Vector2 advanced = Advance(point, Velocity(target), duration, 105f);
        if (Free(advanced) && Vector2.DistanceSquared(origin, advanced) <= reach * reach) return advanced;
        Vector2 half = Vector2.Lerp(point, advanced, .5f);
        if (Free(half) && Vector2.DistanceSquared(origin, half) <= reach * reach) return half;
        return point;
    }

    internal Vector2 DirectPoint(NPC target, Vector2 origin, float reach, float speed, bool contact,
        bool throughWalls = false, float leadWeight = 1f)
    {
        Vector2 point = target.Center;
        bool Valid(Vector2 p) => throughWalls || Clear(origin, p);
        if (!throughWalls && !TryVisiblePoint(origin, target, out point)) return target.Center;
        if (contact)
        {
            Vector2 nearest = Contact(origin, target);
            if (Clear(origin, nearest)) point = nearest;
        }
        Vector2 advanced = contact ? Advance(point, Velocity(target), 2f, 20f) : Intercept(origin, point, Velocity(target), speed);
        advanced = Vector2.Lerp(point, advanced, leadWeight);
        if (Vector2.DistanceSquared(origin, advanced) <= reach * reach && Valid(advanced)) return advanced;
        Vector2 half = Vector2.Lerp(point, advanced, .5f);
        return Vector2.DistanceSquared(origin, half) <= reach * reach && Valid(half) ? half : point;
    }
}

// Each shell keeps the enemy that was selected when it was deployed. The game still owns
// the native staging, cursor clamps, terrain, detonation, damage and target selection on descent.
public sealed class OperatorMortarCursor : GlobalProjectile
{
    public override bool InstancePerEntity => true;
    private NPC target;
    private int type;
    private OperatorAim tracking;

    public override bool AppliesToEntity(Projectile entity, bool lateInstantiation) =>
        lateInstantiation && entity.ModProjectile is FiammettaMortarShell;

    public override void OnSpawn(Projectile projectile, IEntitySource source)
    {
        target = OperatorWeaponRuntime.TargetAtLaunch(projectile.owner);
        if (target != null) { type = target.type; tracking = new(); }
    }

    internal Vector2 Cursor(Projectile projectile, Player fighter)
    {
        Vector2 last = new(projectile.ai[0], projectile.ai[1]);
        if (target is not { active: true } || target.type != type || !target.CanBeChasedBy(projectile)) return last;
        float reach = ((FiammettaMortarShell)projectile.ModProjectile).OperatorAimRange;
        if (!OperatorAim.CanEngage(fighter.MountedCenter, target, reach, true, fighter.gravDir)) return last;
        tracking.Observe(target);
        return tracking.MortarPoint(target, fighter.MountedCenter, fighter.gravDir, reach);
    }
}

