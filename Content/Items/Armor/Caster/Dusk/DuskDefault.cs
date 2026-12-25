using System.Collections.Generic;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Items.Armor.Caster.Dusk
{
	internal class DuskDefault : ArknightsVanityBag
	{
		public override ObtainTypes ObtainType => ObtainTypes.Limited_Festival;
		public override int Rarity => 6;
		protected override List<int> GetItems() {
			return
			[
				ModContent.ItemType<DuskHead>(),
				ModContent.ItemType<DuskBody>(),
				ModContent.ItemType<DuskLegs>()
			];
		}
	}
}
