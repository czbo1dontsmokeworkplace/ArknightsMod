using Terraria.ModLoader;
using ArknightsMod.Content.Items.Armor.NeoArmorReforge;
using ArknightsMod.Content.Items.Material;

namespace ArknightsMod.Content.Items.Armor.Guard.Talulah
{
	[AutoloadEquip(EquipType.Head)]
	public class TalulahHead : NeoArmorReforgeVanityHead
	{
		public override int Rarity => 6;

		public override NeoArmorReforgeSetProfile SetProfile => new() {
			Defense = 0,
			LifeBonus = 291,
			LocalizationPrefix = "Mods.ArknightsMod.ArmorSets.Talulah",
			Materials = recipe => recipe
				.AddIngredient<Orundum>(60)
				.AddIngredient<CrystallineElectronicUnit>(6)
				.AddIngredient<SolidifiedFiberBoard>(1),
			SetBonusKey = "Mods.ArknightsMod.ArmorSets.Talulah.SetBonus",
		};
	}
}