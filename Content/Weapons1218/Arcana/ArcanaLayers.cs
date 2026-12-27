using Microsoft.Xna.Framework;
using Terraria.ID;

namespace ArknightsMod.Content.Weapons1218.Arcana;

internal static class ArcanaLayers
{
    internal static void Injection(Vector2 point, float angle, Color light) =>
        global::ArknightsMod.Content.Projectiles.ClassicWeaponVisuals.Sprite(
            point, 18, angle + MathHelper.PiOver2, ProjectileID.PoisonDart, light);
}
