using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace ArknightsMod.Content.Projectiles.Guard.Talulah;

internal static class TalulahVisuals
{
    internal const string BladeTexture = "ArknightsMod/Content/Items/Weapons/Guard/Talulah/TalulahSword";
    internal static bool Visible(Vector2 center, float padding)
    {
        Vector2 screen = center - Main.screenPosition - new Vector2(Main.screenWidth, Main.screenHeight) * .5f;
        Vector2 zoom = Main.GameViewMatrix.Zoom;
        return MathF.Abs(screen.X * zoom.X) < Main.screenWidth * .5f + padding
            && MathF.Abs(screen.Y * zoom.Y) < Main.screenHeight * .5f + padding;
    }

    internal static void Sparks(Vector2 point, Vector2 axis, int count, float strength)
    {
        if (Main.dedServ || !Visible(point, 170f))
            return;
        axis = axis.SafeNormalize(-Vector2.UnitY);
        for (int i = 0; i < count; i++)
        {
            Vector2 speed = axis.RotatedBy(Main.rand.NextFloat(-.9f, .9f))
                * Main.rand.NextFloat(1.3f, 5.7f) * strength;
            int dust = Dust.NewDust(point - new Vector2(2), 4, 4, i % 4 == 0 ? DustID.Torch : DustID.OrangeTorch,
                0, 0, 0, default, Main.rand.NextFloat(.75f, 1.30f) * strength);
            Main.dust[dust].velocity = speed;
            Main.dust[dust].noGravity = i % 3 != 0;
        }
    }

}
