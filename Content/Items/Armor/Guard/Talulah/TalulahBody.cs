using Terraria.ModLoader;
using ArknightsMod.Content.Items.Armor.NeoArmorReforge;
using ArknightsMod.Content.Items.Material;

namespace ArknightsMod.Content.Items.Armor.Guard.Talulah
{
	[AutoloadEquip(EquipType.Body)]
	public class TalulahBody : NeoArmorReforgeVanityBody
	{
		public override int Rarity => 6;

		public override NeoArmorReforgeSetProfile SetProfile => new() {
			Defense = 32,
			LifeBonus = 145,
			LocalizationPrefix = "Mods.ArknightsMod.ArmorSets.Talulah",
			Materials = recipe => recipe
				.AddIngredient<Orundum>(60)
				.AddIngredient<RephasicEnantiomer>(6)
				.AddIngredient<SolidifiedFiberBoard>(1),
		};
	}
}