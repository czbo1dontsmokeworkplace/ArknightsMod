using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.Endfield.Hrafn;

public class Hrafn_Player : ModPlayer
{
	public override void PostUpdate() {
		if (Player.HeldItem.type == ModContent.ItemType<Items.Weapons.Endfield.Hrafn.Hrafn>()
		    && Player.ownedProjectileCounts[ModContent.ProjectileType<Hrafn_Projectile>()] == 0) {
			Projectile.NewProjectile(Player.GetSource_FromThis(), Player.MountedCenter, Vector2.Zero,
				ModContent.ProjectileType<Hrafn_Projectile>(),
				Player.GetWeaponDamage(Player.HeldItem), Player.HeldItem.knockBack, Player.whoAmI);
		}
	}
}