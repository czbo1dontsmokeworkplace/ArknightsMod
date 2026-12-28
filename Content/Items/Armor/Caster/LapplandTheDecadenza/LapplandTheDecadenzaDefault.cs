using System.Collections.Generic;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Items.Armor.Caster.LapplandTheDecadenza
{
	internal class LapplandTheDecadenzaDefault : ArknightsVanityBag
	{
		public override ObtainTypes ObtainType => ObtainTypes.Limited_Celebration;
		public override int Rarity => 6;
		protected override List<int> GetItems() {
			return
			[
				ModContent.ItemType<LapplandTheDecadenzaHead>(),
				ModContent.ItemType<LapplandTheDecadenzaBody>(),
				ModContent.ItemType<LapplandTheDecadenzaLegs>()
			];
		}
	}
}
