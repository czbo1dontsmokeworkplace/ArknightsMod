using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;

namespace ArknightsMod;

// Pixel coordinates in the right-facing sprite. Body pitch, gravity and recoil
// move the grip and muzzle as one, without changing the player's aim vector.
internal readonly record struct FirearmMount(float X, float Y, float TipX, float TipY, float Scale = 1f)
{
    internal Vector2 Origin(Texture2D art, bool flip) => new(X, flip ? art.Height - Y : Y);

    internal Vector2 Tip(Vector2 hand, float angle, bool flip) =>
        hand + new Vector2(TipX - X, (TipY - Y) * (flip ? -1 : 1)).RotatedBy(angle) * Scale;

    internal static Vector2 Hand(Player p, float angle, Player.CompositeArmStretchAmount stretch = Player.CompositeArmStretchAmount.Full) =>
        p.GetFrontHandPosition(stretch, angle * p.gravDir - MathHelper.PiOver2) + Vector2.UnitY * p.gfxOffY;

    internal static bool Flip(Player p) => p.direction * p.gravDir < 0;

    internal static Vector2 Safe(Player p, Vector2 tip)
    {
        Vector2 start = p.MountedCenter;
        Vector2 end = start + Collision.TileCollision(start - new Vector2(3), tip - start, 6, 6, true, true);
        foreach (NPC target in Main.ActiveNPCs)
        {
            if (!target.CanBeChasedBy(p) || target.DistanceSQ(start) > (100f + target.width + target.height) * (100f + target.width + target.height)) continue;
            float along = 0;
            if (Collision.CheckAABBvLineCollision(target.position, target.Size, start, end, 4f, ref along))
                return start;
        }
        return end;
    }
}
