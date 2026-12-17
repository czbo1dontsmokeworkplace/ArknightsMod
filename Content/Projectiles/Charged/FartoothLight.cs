using ArknightsMod.Common.VisualEffects;
using Microsoft.Xna.Framework;
using Terraria;

namespace ArknightsMod.Content.Projectiles.Charged;

// Mirrored vanes converge on the shot line. Purely visual, no child hitboxes.
internal static class FartoothLight
{
    private static readonly Color Amber = new(255, 192, 89);
    private static readonly Color Ivory = new(255, 247, 200);
    internal static void Fan(Vector2 center, Vector2 direction, bool heavy, bool impact)
    {
        if (!ChargedOperatorVfx.Visible(center)) return;
        Vector2 axis = direction.SafeNormalize(Vector2.UnitX);
        Vector2 across = new(-axis.Y, axis.X);
        float size = heavy ? 1.35f : .82f;
        int count = heavy ? 5 : 3;
        for (int side = -1; side <= 1; side += 2)
        {
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)count;
                Vector2 wing = (axis * (impact ? 1 : -1) + across * (side * (.45f + .95f * t))).SafeNormalize(axis);
                Vector2 point = center - axis * (i * 4f) + across * (side * i * 3.5f);
                OperatorReworkVfx.Spawn(RfxKind.Line, point, wing * (2.6f - .8f * t),
                    new Vector2(30 - t * 14, 2.6f) * size, Color.Lerp(Ivory, Amber, t), 12 + i,
                    wing.ToRotation(), .91f, .94f);
            }
        }
        OperatorReworkVfx.Spawn(RfxKind.Star, center, Vector2.Zero, new Vector2(44f, 36f) * size,
            Ivory, 11, axis.ToRotation() + .3f, grow: .94f);
        if (impact)
            OperatorReworkVfx.Spawn(RfxKind.Ring, center, Vector2.Zero, new Vector2(24f, 43f) * size,
                Amber * .78f, 14, axis.ToRotation(), grow: 1.065f);
    }
}
