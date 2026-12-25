using Terraria.ModLoader;
using ArknightsMod.Content.Items.Armor.NeoArmorReforge;
using ArknightsMod.Content.Items.Material;

namespace ArknightsMod.Content.Items.Armor.Supporter.Pramanix
{
	[AutoloadEquip(EquipType.Body)]
	public class PramanixBody : NeoArmorReforgeVanityBody
	{
		public override int Rarity => 5;

		public override NeoArmorReforgeSetProfile SetProfile => new() {
			Defense = 8,
			LifeBonus = 80,
			LocalizationPrefix = "Mods.ArknightsMod.ArmorSets.Pramanix",
			Materials = recipe => recipe
				.AddIngredient<Orundum>(50)
				.AddIngredient<OrirockConcentration>(3)
				.AddIngredient<Grindstone>(4),
		};
	}
}
