using System.Collections.Generic;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Items.Armor.Supporter.Pramanix
{
	public class PramanixDefault : ArknightsVanityBag
	{
		public override int Rarity => 5;

		protected override List<int> GetItems() {
			return
			[
				ModContent.ItemType<PramanixHead>(),
				ModContent.ItemType<PramanixBody>(),
				ModContent.ItemType<PramanixLegs>()
			];
		}
	}
}
