using Terraria.ModLoader;
using ArknightsMod.Content.Items.Armor.NeoArmorReforge;
using ArknightsMod.Content.Items.Material;

namespace ArknightsMod.Content.Items.Armor.Supporter.Pramanix
{
	[AutoloadEquip(EquipType.Legs)]
	public class PramanixLegs : NeoArmorReforgeVanityLegs
	{
		public override int Rarity => 5;

		public override NeoArmorReforgeSetProfile SetProfile => new() {
			Defense = 3,
			LifeBonus = 80,
			LocalizationPrefix = "Mods.ArknightsMod.ArmorSets.Pramanix",
			Materials = recipe => recipe
				.AddIngredient<Orundum>(50)
				.AddIngredient<SugarLump>(3)
				.AddIngredient<RMA7012>(3),
		};
	}
}
