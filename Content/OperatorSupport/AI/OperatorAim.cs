using System;
using ArknightsMod.Content.Items.Weapons.Charged;
using ArknightsMod.Content.Items.Weapons.Sniper;
using ArknightsMod.Content.Items.Weapons.Sniper.Exusiai;
using ArknightsMod.Content.Items.Weapons.Sniper.Typhon;
using ArknightsMod.Content.Projectiles.Sniper.Exusiai;
using ArknightsMod.Content.Projectiles.Sniper.Typhon;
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
    private Vector2 previous, estimated, acceleration, accelerationChange;
    private int smoothSamples;
    private float uncertainty;
    private ulong timestamp;
    // Repeated patrols and dashes: keep just over two seconds of positions per active aim.
    private readonly Vector2[] history = new Vector2[128];
    private int latest, samples, period;

    private Vector2 Ago(int ticks) => history[(latest - ticks) & (history.Length - 1)];

    private void Remember(Vector2 center, bool continuous)
    {
        if (!continuous) samples = period = 0;
        latest = (latest + 1) & (history.Length - 1);
        history[latest] = center;
        samples = Math.Min(samples + 1, history.Length);
        // Abandon a learned path on the first divergent frame. A single crossing or
        // repeated stationary point is insufficient evidence for a loop.
        if (period > 0 && Vector2.DistanceSquared(center, Ago(period)) > 4f) period = 0;
        if (period != 0 || samples < 23 || Vector2.DistanceSquared(center, Ago(6)) < 12f * 12f) return;
        for (int gap = 12; gap + 10 < samples; gap++)
        {
            if (Vector2.DistanceSquared(center, Ago(gap)) > 4f) continue;
            bool match = true;
            for (int back = 1; back <= 10; back++)
                if (Vector2.DistanceSquared(Ago(back), Ago(gap + back)) > 4f) { match = false; break; }
            if (match) { period = gap; break; }
        }
    }

    internal void Observe(NPC target)
    {
        if (target == null) { sampled = null; return; }
        ulong time = Main.GameUpdateCount;
        if (ReferenceEquals(sampled, target) && sampledType == target.type && timestamp == time) return;
        Vector2 reported = SafeVelocity(target.velocity);
        if (ReferenceEquals(sampled, target) && sampledType == target.type && time > timestamp && time - timestamp <= 4)
        {
            Vector2 delta = (target.Center - previous) / (float)(time - timestamp);
            Vector2 change = delta - estimated;
            // Ignore discontinuities, including teleports and abrupt direction changes.
            // A gentle turn at the apex of an arc can still have a consistent acceleration.
            if (time - timestamp != 1 || delta.LengthSquared() > 46f * 46f ||
                change.LengthSquared() > 4f || delta == Vector2.Zero)
            {
                acceleration = accelerationChange = Vector2.Zero;
                smoothSamples = 0;
                uncertainty = 1f;
            }
            else
            {
                Vector2 drift = change - acceleration;
                bool consistent = smoothSamples > 0 && drift.LengthSquared() < .35f * .35f;
                smoothSamples = consistent ? Math.Min(3, smoothSamples + 1) : 1;
                accelerationChange = consistent ? drift : Vector2.Zero;
                acceleration = change;
                uncertainty = Math.Max(uncertainty * .55f, consistent ? 0f : change.Length() / 8f);
            }
            estimated = SafeVelocity(delta);
        }
        else
        {
            estimated = reported;
            acceleration = accelerationChange = Vector2.Zero;
            smoothSamples = 0;
            uncertainty = 0f;
        }
        Remember(target.Center, ReferenceEquals(sampled, target) && sampledType == target.type &&
            time == timestamp + 1 && Vector2.DistanceSquared(previous, target.Center) <= 46f * 46f);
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
        // Several native weapons replace the ammo projectile after PickAmmo.
        if (item.ModItem is ExusiaiVector && (ammo == null || ExusiaiVector.ConvertsAmmo(ammo.type)))
            return ExusiaiVector_Bullet.MuzzleStep * ExusiaiVector_Bullet.TotalUpdates * (item.shootSpeed / 16f);
        if (item.ModItem is ChargedOperatorWeapon { Melee: false }) return 22f * 1.2f * 5f;
        if (item.ModItem is TyphonBow) return TyphonAstralShot.LaunchSpeed * 4f;
        float speed = item.shootSpeed;
        int type = item.shoot;
        if (ammo is { IsAir: false })
        {
            speed += ammo.shootSpeed;
            if (ammo.shoot > ProjectileID.None) type = ammo.shoot;
        }
        if (item.ModItem is CrossbowWeaponBase)
        {
            speed *= 1.35f;
            if (ammo == null || ammo.type == ItemID.WoodenArrow) return speed * 2f;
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
        velocity = SafeVelocity(velocity);
        if (!float.IsFinite(speed) || speed < 1f || velocity.LengthSquared() < .01f) return position;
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
        return Advance(position, velocity, Math.Clamp(travel, 0f, 32f), 320f);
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
        if (Clear(origin, point)) return true;
        // Exposed edges of wide enemies can remain hittable beside a pillar.
        if (target.width < 16) return false;
        point = target.Center - Vector2.UnitX * (target.width * .38f);
        if (Clear(origin, point)) return true;
        point = target.Center + Vector2.UnitX * (target.width * .38f);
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

    // Discrete motion: the next n steps add n(n+1)/2 times the last velocity change.
    // Only extend the horizon for a stable arc. Dampen changes in acceleration to avoid
    // magnifying small position errors, and drop the history on abrupt movement.
    private Vector2 Refine(Vector2 point, Vector2 prediction, float ticks, int misses = 0)
    {
        if (period > 0 && ticks <= 32f)
        {
            int back = period - (int)ticks % period;
            Vector2 repeated = Vector2.Lerp(Ago(back), Ago(back - 1), ticks - (int)ticks) - Ago(period);
            if (repeated.LengthSquared() <= 320f * 320f) return point + repeated;
        }
        float horizon = Math.Clamp(ticks, 0f, smoothSamples >= 3 ? 10f : 4f);
        float confidence = 1f - uncertainty * (.32f + Math.Min(4, misses) * .09f);
        Vector2 curve = acceleration;
        if (smoothSamples >= 3)
            curve += accelerationChange * ((horizon + 2f) * .22f);
        Vector2 bend = curve * (.5f * horizon * (horizon + 1f));
        if (bend.LengthSquared() > 96f * 96f) bend = bend.SafeNormalize(Vector2.Zero) * 96f;
        return Vector2.Lerp(point, prediction + bend, confidence);
    }

    internal Vector2 MortarPoint(NPC target, Vector2 origin, float gravity, float reach)
    {
        if (!TryDropPoint(target, gravity, out Vector2 point)) return target.Center;
        // While the shell stages the native weapon still reads the cursor. Only account for
        // the short final dive here, rather than extrapolating a whole initial flight on every frame.
        float duration = Math.Clamp((600f + (point.Y - origin.Y) * gravity) / 135f + 1f, 3f, 9f);
        Vector2 advanced = Refine(point, Advance(point, Velocity(target), duration, 144f), duration);
        if (Free(advanced) && Vector2.DistanceSquared(origin, advanced) <= reach * reach) return advanced;
        Vector2 half = Vector2.Lerp(point, advanced, .5f);
        if (Free(half) && Vector2.DistanceSquared(origin, half) <= reach * reach) return half;
        return point;
    }

    internal Vector2 DirectPoint(NPC target, Vector2 origin, float reach, float speed, bool contact,
        bool throughWalls = false, int misses = 0)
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
        if (!contact && speed >= 1f)
        {
            float time = Vector2.Distance(origin, advanced) / speed;
            advanced = Refine(point, advanced, time, misses);
            // A turn can shorten the flight of a slow bolt substantially. Recompute its
            // arrival time against the curved path, keeping the same bounded horizon.
            if (time > 4f && (period > 0 || smoothSamples >= 3 && acceleration.LengthSquared() > .001f))
            {
                for (int i = 0; i < 2; i++)
                {
                    time = Math.Min(32f, Vector2.Distance(origin, advanced) / speed);
                    advanced = Refine(point, Advance(point, estimated, time, 320f), time, misses);
                }
            }
        }
        if (advanced == point) return point;
        // Keep the direction of an intercept near max range. Clamp the cursor, not the angle.
        for (int step = 4; step > 0; step--)
        {
            Vector2 candidate = Vector2.Lerp(point, advanced, step * .25f);
            Vector2 offset = candidate - origin;
            if (offset.LengthSquared() > reach * reach)
                candidate = origin + offset.SafeNormalize(Vector2.Zero) * reach;
            if (Valid(candidate)) return candidate;
        }
        return point;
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
        if (!FieldOperator.IsHostile(target) || target.type != type || !target.CanBeChasedBy(projectile)) return last;
        float reach = ((FiammettaMortarShell)projectile.ModProjectile).OperatorAimRange;
        if (!OperatorAim.CanEngage(fighter.MountedCenter, target, reach, true, fighter.gravDir)) return last;
        tracking.Observe(target);
        return tracking.MortarPoint(target, fighter.MountedCenter, fighter.gravDir, reach);
    }
}

