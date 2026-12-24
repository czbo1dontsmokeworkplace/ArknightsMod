using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace ArknightsMod.Content.OperatorSupport;

/// <summary>Keeps native signed tile collision and adds one-way footing on hammered platform stairs.</summary>
internal static class OperatorTerrain
{
    internal static bool Clear(Vector2 topLeft, int width, int height)
    {
        if (!float.IsFinite(topLeft.X) || !float.IsFinite(topLeft.Y)) return false;
        int x = (int)(topLeft.X / 16), y = (int)(topLeft.Y / 16);
        if (!WorldGen.InWorld(x, y, 6)
            || !WorldGen.InWorld((int)((topLeft.X + width) / 16), (int)((topLeft.Y + height) / 16), 6)
            || Collision.SolidCollision(topLeft, width, height)) return false;
        for (int i = x; i <= (int)((topLeft.X + width - 1) / 16); i++)
            for (int j = y; j <= (int)((topLeft.Y + height - 1) / 16); j++)
            {
                var tile = Main.tile[i, j];
                if (tile.LiquidType == LiquidID.Lava && tile.LiquidAmount > 24) return false;
            }
        return true;
    }

    internal static bool TrySupport(Vector2 topLeft, int width, int height, int gravity, float depth,
        out Vector2 standing, bool throughPlatforms = false)
    {
        standing = topLeft;
        if (!Clear(topLeft, width, height)) return false;
        Vector2 drop = Move(topLeft, new Vector2(0, gravity * depth), width, height, gravity,
            throughPlatforms, followStairs: false, out _);
        if (drop.Y * gravity >= depth - .07f || drop.Y * gravity < -1f) return false;
        standing += drop;
        return Clear(standing, width, height);
    }

    // Pass only the support we are standing on. Testing the entire column with
    // fallThrough=true misses every lower wooden platform, including the destination.
    internal static bool TryDrop(Vector2 from, int width, int height, int gravity, float distance, out Vector2 landing)
    {
        landing = from;
        if (distance < 14f || !TrySupport(from, width, height, gravity, 1.25f, out _)) return false;
        Vector2 first = Move(from, new Vector2(0, 3f * gravity), width, height, gravity, true, false, out _);
        if (first.Y * gravity < 2.95f) return false; // solid or mixed footing
        float limit = Math.Clamp(distance + 40f, 40f, 480f);
        Vector2 probe = from + first;
        while ((probe.Y - from.Y) * gravity < limit)
        {
            if (!Clear(probe, width, height)) return false;
            // Small steps also check the actual path for lava, not just the landing.
            Vector2 step = Move(probe, new Vector2(0, gravity * 8f), width, height, gravity, false, false, out _);
            probe += step;
            if (step.Y * gravity < 7.99f)
            {
                float drop = (probe.Y - from.Y) * gravity;
                if (drop < 8f || drop > limit || !Clear(probe, width, height)) return false;
                landing = probe;
                return true;
            }
        }
        return false;
    }

    private const float Contact = .76f;

    internal static Vector2 Move(Vector2 position, Vector2 velocity, int width, int height, int gravity,
        bool throughPlatforms, bool followStairs, out bool stairContact)
    {
        stairContact = false;
        Vector2 accepted = Collision.TileCollision(position, velocity, width, height,
            throughPlatforms, throughPlatforms, gravity);
        // The underside is still open. Inverted Terraria players also pass through stairs.
        if (gravity != 1 || throughPlatforms || velocity.Y < 0f)
            return accepted;

        float feet = position.Y + height;
        float nextX = position.X + accepted.X;
        float maxFall = Math.Max(0f, accepted.Y);
        float step = followStairs && MathF.Abs(accepted.X) > .01f
            ? MathF.Min(16f, MathF.Abs(accepted.X) + 2f) : 0f;
        float high = feet - Math.Max(Contact, step);
        float low = feet + Math.Max(maxFall, step) + Contact;

        if (TryStairSurface(nextX, width, high, low, out float surface))
        {
            float rise = surface - feet;
            // Vanilla solid/flat footing wins when it blocks the actor sooner.
            if ((maxFall + Contact >= rise || accepted.Y == velocity.Y)
                && Clear(new Vector2(nextX, surface - height), width, height))
            {
                stairContact = true;
                return new Vector2(accepted.X, rise);
            }
        }

        if (step > 0f && TryStairSurface(position.X, width, feet - Contact, feet + Contact, out _))
        {
            // Leaving a stair can step smoothly onto a neighboring flat platform or floor.
            // At a real gap this probe returns no footing and does not create an invisible bridge.
            Vector2 probe = new(nextX, position.Y - step);
            if (TrySupport(probe, width, height, 1, step * 2f + Contact, out var ground))
            {
                stairContact = true;
                return new Vector2(accepted.X, ground.Y - position.Y);
            }
        }
        return accepted;
    }

    internal static bool TryWalkingSupport(Vector2 from, Vector2 to, int width, int height, int gravity)
    {
        if (TrySupport(to, width, height, gravity, 20f, out _)) return true;
        if (gravity != 1 || MathF.Abs(from.X - to.X) < .01f) return false;
        float feet = from.Y + height;
        float up = MathF.Min(32f, MathF.Abs(from.X - to.X) + 2f);
        return TryStairSurface(to.X, width, feet - up, feet + 20f, out float y)
            && Clear(new Vector2(to.X, y - height), width, height);
    }

    private static bool TryStairSurface(float left, int width, float high, float low, out float surface)
    {
        surface = float.PositiveInfinity;
        if (!float.IsFinite(left) || !float.IsFinite(high) || !float.IsFinite(low)) return false;
        int x0 = Math.Max(1, (int)MathF.Floor(left / 16f));
        int x1 = Math.Min(Main.maxTilesX - 2, (int)MathF.Floor((left + width - .01f) / 16f));
        int y0 = Math.Max(1, (int)MathF.Floor(high / 16f) - 1);
        int y1 = Math.Min(Main.maxTilesY - 2, (int)MathF.Floor(low / 16f));
        for (int x = x0; x <= x1; x++)
            for (int y = y0; y <= y1; y++)
            {
                var tile = Main.tile[x, y];
                int slope = (int)tile.Slope;
                if (!tile.HasUnactuatedTile || !TileID.Sets.Platforms[tile.TileType] || slope is not (1 or 2))
                    continue;
                // Choose the uphill edge of the actual overlap, like Terraria's slope floor.
                // A neighboring step may touch a single foot while the other spans open air.
                float dx = slope == 1
                    ? Math.Clamp(left - x * 16f, 0f, 16f)
                    : Math.Clamp((x + 1) * 16f - (left + width), 0f, 16f);
                float edge = y * 16f + dx;
                if (edge >= high && edge <= low && edge < surface)
                    surface = edge;
            }
        return float.IsFinite(surface);
    }

    internal static bool TryFormation(Projectile actor, Player player, float dx, out Vector2 point)
    {
        int gravity = player.gravDir < 0 ? -1 : 1;
        Vector2 half = actor.Size * .5f;
        int sign = Math.Sign(dx);
        for (int i = 0; i < 5; i++)
        {
            float offset = Math.Max(21f, Math.Abs(dx) - 13f * i) * sign;
            Vector2 near = player.Center + new Vector2(offset, -12f * gravity) - half;
            if (TrySupport(near, actor.width, actor.height, gravity, 31f, out var floor))
            { point = floor + half; return true; }
        }
        point = player.Center + new Vector2(dx, 0);
        return false;
    }

    internal static bool TryRecall(Projectile actor, Player player, Vector2 desired, out Vector2 center)
    {
        int gravity = player.gravDir < 0 ? -1 : 1;
        Vector2 half = actor.Size * .5f;
        int side = desired.X >= player.Center.X ? 1 : -1;
        Vector2? safeAir = null;
        // Prefer footing near the assigned side; use the owner's actual clear body volume only as a last resort.
        for (int i = 0; i < 13; i++)
        {
            int sign = i % 2 == 0 ? side : -side;
            float x = (24f + 12f * (i / 2)) * sign;
            for (int height = 0; height <= 3; height++)
            {
                Vector2 test = player.Center + new Vector2(x, -height * 14f * gravity) - half;
                if (!Clear(test, actor.width, actor.height)) continue;
                if (TrySupport(test, actor.width, actor.height, gravity, 36f, out var floor))
                { center = floor + half; return true; }
                safeAir ??= test + half;
            }
        }
        Vector2 owner = player.Center - half;
        if (Clear(owner, actor.width, actor.height)) { center = player.Center; return true; }
        if (safeAir.HasValue && (player.wingsLogic > 0 || MathF.Abs(player.velocity.Y) > 1))
        { center = safeAir.Value; return true; }
        center = default;
        return false;
    }
}
