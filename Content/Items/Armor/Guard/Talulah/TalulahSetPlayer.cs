using ArknightsMod.Content.Items.Armor;
using ArknightsMod.Content.Items.Armor.NeoArmorReforge;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Items.Armor.Guard.Talulah;

internal sealed class TalulahSetPlayer : ArknightsArmorPlayer
{
    public override void PostUpdateEquips()
    {
        bool fullSet = Player.armor[0].type == NeoArmorReforgeSetLoader.GetSetType<TalulahHead>()
            && Player.armor[1].type == NeoArmorReforgeSetLoader.GetSetType<TalulahBody>()
            && Player.armor[2].type == NeoArmorReforgeSetLoader.GetSetType<TalulahLegs>();

        if (fullSet)
            Player.GetDamage(DamageClass.Melee) += 0.01f;
    }
}
