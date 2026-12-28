using System.Collections.Generic;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Items.Armor.Caster.Logos
{
	internal class LogosDefault : ArknightsVanityBag
	{
		public override int Rarity => 6;
		protected override List<int> GetItems() {
			return
			[
				ModContent.ItemType<LogosHead>(),
				ModContent.ItemType<LogosBody>(),
				ModContent.ItemType<LogosLegs>()
			];
		}
	}
}
