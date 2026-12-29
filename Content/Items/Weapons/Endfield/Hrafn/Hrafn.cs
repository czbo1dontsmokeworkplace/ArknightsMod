using ArknightsMod.Content.Items.Weapons.Endfield.Arsenal;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Items.Weapons.Endfield.Hrafn;

// Both original item IDs load the same sword, including prefixes and favorites.
[LegacyName("Khravengger")]
public sealed class Hrafn : FieldBlade {
    public override void SetDefaults()
    {
        base.SetDefaults();
        Item.damage = 190;
    }
}
