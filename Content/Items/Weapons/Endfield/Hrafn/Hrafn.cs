using ArknightsMod.Content;
using ArknightsMod.Content.Items.Material;
using ArknightsMod.Content.Items.Weapons;
using ArknightsMod.Content.Projectiles.Guard.Astesia;
using ArknightsMod.Content.Projectiles.Guard.ArtsFighter;
using ArknightsMod.Content.Tiles.Infrastructure;
using ArknightsMod.Content.Items.Weapons.Guard.Mousse;
using ArknightsMod.Content.Items.Weapons.Guard.Reaper;
using ArknightsMod.Players;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Items.Weapons.Endfield.Hrafn
{
	public class Hrafn : ScytheWeapon
	{
		protected override int[] EliteDamage => [60, 75, 90];

		private static SoundStyle SkillActiveSfx;
		public override void SetDefaults() {

		}
	}
}