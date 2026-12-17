using Microsoft.Xna.Framework;
using Terraria;

namespace ArknightsMod.Content.Projectiles.Sniper.Artillery;

internal static class ArtilleryBallistics
{
    internal const float MaximumRange = 650f;
    internal const float LaunchSpeed = 21.6f;

    // Semi-implicit integration: v += g followed by x += v, including the first step.
    internal static Vector2 Lob(Vector2 from, Vector2 target, float gravity, float speed)
    {
        Vector2 delta = target - from;
        float ticks = System.MathF.Max(4, System.MathF.Ceiling(delta.Length()/speed));
        return delta / ticks - Vector2.UnitY * (gravity * (ticks + 1) * .5f);
    }

    internal static Vector2 HighArc(Player player, Vector2 from, Vector2 target, float gravity)
    {
        Vector2 delta = target - player.MountedCenter;
        float rise = System.MathF.Max(0, -delta.Y * player.gravDir);
        float ticks = System.MathF.Ceiling(System.MathF.Max(32f + System.MathF.Abs(delta.X) / 22f,
            System.MathF.Sqrt(2 * rise / System.MathF.Abs(gravity)) + 20f));
        return (target - from) / ticks - Vector2.UnitY * (gravity * (ticks + 1) * .5f);
    }

    internal static Vector2 LaunchDirection(Player player, Vector2 target)
    {
        Vector2 anchor = new(MathHelper.Lerp(target.X, player.Center.X, .55f),
            player.Center.Y - 500f * player.gravDir);
        return (anchor - player.Center).SafeNormalize(-Vector2.UnitY * player.gravDir);
    }
}
