using System;
using Microsoft.Xna.Framework;
using Terraria;

namespace ArknightsMod.Content.OperatorSupport;

// Choose goals only. OperatorMotion still owns jumps, collisions, dodges and recall.
internal sealed class OperatorEngagement
{
    private int searchDelay, targetId = -1, targetType, gravity;
    private Vector2? perch;
    private Vector2 lastTarget;
    private float jumpOrigin;
    private ulong lastUpdate;

    internal Vector2 RangedGoal(Projectile body, Player owner, NPC target, Vector2 home, float reach,
        bool ready, bool mortar, bool throughWalls)
    {
        int down = owner.gravDir < 0 ? -1 : 1;
        Vector2 here = body.Center;
        Vector2 edge = OperatorAim.Contact(here, target);
        float leash = Math.Clamp(OperatorTargeting.ViewRadius() * .55f, 300f, 720f);
        bool stale = Main.GameUpdateCount - lastUpdate > 1;
        lastUpdate = Main.GameUpdateCount;
        if (stale || targetId != target.whoAmI || targetType != target.type || gravity != down ||
            Vector2.DistanceSquared(lastTarget, target.Center) > 64f * 64f)
        {
            lastTarget = target.Center;
            targetId = target.whoAmI;
            targetType = target.type;
            gravity = down;
            searchDelay = 0;
            perch = null;
        }
        // Do not abandon a descending or departing owner for a firing position.
        bool jumping = perch is Vector2 goalPoint && (jumpOrigin - goalPoint.Y) * down >= 32f;
        float baseY = jumping ? jumpOrigin : here.Y;
        if ((owner.Center.Y - baseY) * down >= 14f || Vector2.DistanceSquared(here, home) > leash * leash)
        {
            perch = null;
            searchDelay = 0;
            return home;
        }

        if (ready)
        {
            perch = null;
            searchDelay = 0;
            // Do not retreat to a formation slot which would immediately break the shot.
            if (OperatorAim.CanEngage(home, target, reach * .94f, mortar, down, throughWalls)) return home;
            Vector2 predicted = OperatorAim.Advance(edge, target.velocity, 6f, 64f);
            if (Vector2.DistanceSquared(here, predicted) < reach * reach * .83f) return here;
        }
        else if (!throughWalls && !mortar && (Vector2.DistanceSquared(here, edge) <= reach * reach ||
            SealedAhead(here, edge, down)))
        {
            // Already within range, but the muzzle is behind cover. A zero-distance
            // advance here would leave a shooter waiting at the wall indefinitely.
            if (--searchDelay <= 0)
            {
                jumpOrigin = here.Y;
                lastTarget = target.Center;
                perch = FindLane(body, target, down, reach);
                searchDelay = 10 + (body.identity & 3);
            }
            if (perch is Vector2 spot && Vector2.DistanceSquared(spot, home) <= leash * leash)
                return spot;
            // Don't bounce between a distant home and the edge of range at a sealed wall.
            return owner.velocity.LengthSquared() < 1f && Vector2.DistanceSquared(home, edge) > reach * reach
                ? here : home;
        }

        // Close the gap along the actual line of approach, even if home is on the
        // opposite side of the enemy. Stop inside the range boundary with room to brake.
        Vector2 approach = OperatorAim.Advance(edge, target.velocity, 6f, 64f) - here;
        Vector2 goal = here + approach.SafeNormalize(Vector2.Zero) * Math.Max(0f, approach.Length() - reach * .76f);
        Vector2 offset = goal - home;
        return offset.LengthSquared() <= leash * leash ? goal : home + offset.SafeNormalize(Vector2.Zero) * leash;
    }

    private static bool SealedAhead(Vector2 here, Vector2 edge, int down)
    {
        // Outside range, keep closing unless a local obstruction blocks both
        // the approach and a jump over it. Distant cover should not stop pursuit.
        Vector2 forward = Vector2.UnitX * Math.Clamp(edge.X - here.X, -96f, 96f);
        if (Collision.CanHitLine(here, 2, 2, here + forward, 2, 2)) return false;
        Vector2 high = here - Vector2.UnitY * (80f * down);
        return !Collision.CanHitLine(high, 2, 2, high + forward, 2, 2);
    }

    private static Vector2? FindLane(Projectile body, NPC target, int down, float reach)
    {
        Vector2 here = body.Center;
        int side = target.Center.X < here.X ? -1 : 1;
        // Walk to a clear angle when possible. Do not plan a shortcut through solid
        // tiles or across an unsupported gap. A short jump may clear low cover.
        for (int dir = 1; dir >= -1; dir -= 2)
        {
            for (int distance = 8; distance <= 96; distance += 8)
            {
                Vector2 at = body.position + Vector2.UnitX * (distance * dir * side);
                if (!OperatorTerrain.TrySupport(at, body.width, body.height, down, 8f, out Vector2 floor)) break;
                Vector2 standing = floor + body.Size * .5f;
                if (distance >= 24 && OperatorAim.CanEngage(standing, target, reach, false, down)) return standing;
            }
        }
        if (!OperatorMotion.Grounded(body, down)) return null;
        for (int height = 8; height <= 80; height += 8)
        {
            Vector2 offset = -Vector2.UnitY * (height * down);
            if (!OperatorTerrain.Clear(body.position + offset, body.width, body.height)) break;
            if (height >= 32 && OperatorAim.CanEngage(here + offset, target, reach, false, down))
                // OperatorMotion eases off jump input within 22 px of a goal.
                return here + offset - Vector2.UnitY * (22f * down);
        }
        return null;
    }

    internal static Vector2 MeleeGoal(Projectile body, NPC target, float reach, int flank, float gravity)
    {
        // Use the approaching edge, not the center of a giant boss. Pursue an escaping
        // target earlier, and avoid crossing over when it is already coming to us.
        Vector2 edge = OperatorAim.Contact(body.Center, target);
        Vector2 toward = (edge - body.Center).SafeNormalize(-Vector2.UnitX * flank);
        float closing = Vector2.Dot(target.velocity, toward);
        float ticks = Math.Clamp(4f + closing * .35f, 1f, 8f);
        Vector2 next = OperatorAim.Advance(edge, target.velocity, ticks, Math.Min(80f, reach * .8f));
        float gap = Math.Clamp(reach * .62f, 18f, 78f);
        return next - toward * gap + Vector2.UnitY * (gravity * 3f);
    }
}
