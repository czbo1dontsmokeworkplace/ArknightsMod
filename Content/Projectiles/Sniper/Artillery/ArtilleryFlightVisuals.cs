using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace ArknightsMod.Content.Projectiles.Sniper.Artillery;

internal static class ArtilleryFlightVisuals
{
    internal static void Emit(Projectile shell, Color outer, Color inner)
    {
        if (Main.dedServ || shell.numUpdates != 0) return;
        Vector2 axis = shell.velocity.SafeNormalize(Vector2.UnitY);
        var spark = Dust.NewDustPerfect(shell.Center - axis * 10, DustID.FireworksRGB,
            -axis.RotatedByRandom(.35f) * 1.4f, 40, Color.Lerp(outer, inner, Main.rand.NextFloat()), 1.1f);
        spark.noGravity = true;
        if (shell.timeLeft % 4 == 0)
            Dust.NewDustPerfect(shell.Center - axis * 12, DustID.Smoke, -axis * .6f - Vector2.UnitY, 115, default, .9f);
    }
}