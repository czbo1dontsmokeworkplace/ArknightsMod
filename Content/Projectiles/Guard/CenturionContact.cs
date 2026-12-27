using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace ArknightsMod.Content.Projectiles.Guard;

// Only cosmetic particles. Contact, skill charge, heat and area damage stay with the saw controllers.
internal static class CenturionContact
{

    internal static Vector2 Point(NPC target, Vector2 hand, Vector2 tip)
    {
        Vector2 edge = tip - hand;
        float t = Vector2.Dot(target.Center - hand, edge) / Math.Max(1f, edge.LengthSquared());
        return target.Hitbox.ClosestPointInRect(hand + edge * Math.Clamp(t, .21f, 1f));
    }

    internal static void Blaze(Vector2 at, Vector2 axis, bool power, bool extended, int order) =>
        OperatorDust.Scatter(at, DustID.Torch, power ? 5 : 3);
    internal static void Specter(Vector2 at, Vector2 axis, int mode, int order) =>
        OperatorDust.Scatter(at, DustID.Blood, 3);
    internal static void Gavial(Vector2 at, Vector2 axis, int mode, int order) =>
        OperatorDust.Scatter(at, DustID.Torch, 3);
    internal static void GavialBurst(Vector2 center) =>
        OperatorDust.Scatter(center, DustID.Torch, 16);
}
