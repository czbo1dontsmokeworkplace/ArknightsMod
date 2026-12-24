using ArknightsMod.Content.Items.Armor;
using ArknightsMod.Content.Items.Armor.NeoArmorReforge;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Items.Armor.Supporter.Pramanix
{
	internal class PramanixSetPlayer : ArknightsArmorPlayer
	{
		public override void PostUpdateMiscEffects() {
			bool fullSet = Player.armor[0].type == NeoArmorReforgeSetLoader.GetSetType<PramanixHead>()
				&& Player.armor[1].type == NeoArmorReforgeSetLoader.GetSetType<PramanixBody>()
				&& Player.armor[2].type == NeoArmorReforgeSetLoader.GetSetType<PramanixLegs>();

			if (fullSet)
				Player.GetDamage(DamageClass.Magic) += 0.01f;
		}
	}
}
