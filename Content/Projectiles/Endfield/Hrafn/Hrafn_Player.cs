using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;
using Sword = ArknightsMod.Content.Items.Weapons.Endfield.Hrafn.Hrafn;

namespace ArknightsMod.Content.Projectiles.Endfield.Hrafn;

public sealed class Hrafn_Player : ModPlayer
{
    public override void PostUpdate()
    {
        if (Player.whoAmI != Main.myPlayer || Player.dead || Player.HeldItem.ModItem is not Sword ||
            Player.ownedProjectileCounts[ModContent.ProjectileType<Hrafn_Projectile>()] != 0)
            return;

        Projectile.NewProjectile(Player.GetSource_ItemUse(Player.HeldItem), Player.MountedCenter,
            Vector2.Zero, ModContent.ProjectileType<Hrafn_Projectile>(), 0, 0, Player.whoAmI);
    }
}
