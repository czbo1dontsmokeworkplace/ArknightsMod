using Terraria.ModLoader;
using ArknightsMod.Content.Items.Armor.NeoArmorReforge;
using ArknightsMod.Content.Items.Material;

namespace ArknightsMod.Content.Items.Armor.Supporter.Pramanix
{
	[AutoloadEquip(EquipType.Head)]
	public class PramanixHead : NeoArmorReforgeVanityHead
	{
		public override int Rarity => 5;

		public override NeoArmorReforgeSetProfile SetProfile => new() {
			Defense = 0,
			LifeBonus = 161,
			LocalizationPrefix = "Mods.ArknightsMod.ArmorSets.Pramanix",
			Materials = recipe => recipe
				.AddIngredient<Orundum>(50)
				.AddIngredient<KetonColloid>(7)
				.AddIngredient<Grindstone>(11),
			SetBonusKey = "Mods.ArknightsMod.ArmorSets.Pramanix.SetBonus",
		};
	}
}
