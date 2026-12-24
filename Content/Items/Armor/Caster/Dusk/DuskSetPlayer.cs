using ArknightsMod.Content.Items.Armor;
using ArknightsMod.Content.Items.Armor.NeoArmorReforge;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Items.Armor.Caster.Dusk
{
	internal class DuskSetPlayer : ArknightsArmorPlayer
	{
		public override void PostUpdateMiscEffects() {
			bool fullSet = Player.armor[0].type == NeoArmorReforgeSetLoader.GetSetType<DuskHead>()
				&& Player.armor[1].type == NeoArmorReforgeSetLoader.GetSetType<DuskBody>()
				&& Player.armor[2].type == NeoArmorReforgeSetLoader.GetSetType<DuskLegs>();

			if (fullSet)
				Player.GetDamage(DamageClass.Magic) += 0.01f;
		}
	}
}
