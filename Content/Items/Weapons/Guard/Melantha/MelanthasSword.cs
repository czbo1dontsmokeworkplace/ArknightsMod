using ArknightsMod.Content.Items.Weapons.Charged;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Items.Weapons.Guard.Melantha;

// Keep the original item identity, texture and existing inventory copies.
[LegacyName("MelanthaSword")]
public sealed class MelanthasSword : ChargedOperatorWeapon
{
    public override ChargedOperatorKind Kind => ChargedOperatorKind.Melantha;
    public override string Texture => "ArknightsMod/Content/Items/Weapons/Guard/Melantha/MelanthasSword";
    protected override int PlaceholderItem => ItemID.SilverBroadsword;
    protected override int Rarity => ItemRarityID.Blue;
    public override void SetDefaults()
    {
        base.SetDefaults();
        Item.damage = 75;
    }
    public override void AddRecipes() => CreateRecipe()
        .AddIngredient<global::ArknightsMod.Content.Items.Material.Oriron>()
        .AddIngredient<global::ArknightsMod.Content.Items.Material.Ester>(2)
        .AddIngredient(ItemID.Katana)
        .AddIngredient(ItemID.Wood, 15)
        .AddIngredient(ItemID.Gel, 5)
        .AddTile(TileID.Anvils).Register();
}
