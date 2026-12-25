using System.Collections.Generic;
using ArknightsMod.Content.Items.Armor.Guard.Talulah;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Items.Armor.Guard.Talulah
{
	public class TalulahDefault : ArknightsVanityBag
	{
		public override int Rarity => 6;
		protected override List<int> GetItems()
		{
			return
			[
				ModContent.ItemType<TalulahHead>(),
				ModContent.ItemType<TalulahBody>(),
				ModContent.ItemType<TalulahLegs>(),
			];
		}
	}
}