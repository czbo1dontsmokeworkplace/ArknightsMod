using ArknightsMod.Content;
using ArknightsMod.Content.Projectiles.Caster.Goldenglow;
using Terraria;
using Terraria.ID;

namespace ArknightsMod.Content.Items.Weapons.Caster.Goldenglow;

public class GoldenglowWand : MechAccordStaffBase
{
    internal override UnitKind Kind => UnitKind.Goldenglow;

    public override void SetDefaults()
    {
        base.SetDefaults();
        Item.damage = 231;
        Item.value = Item.sellPrice(gold: 15);
        Item.rare = ItemRarityID.Red;
    }

    public override void AddRecipes() => CreateRecipe()
        .AddIngredient<global::ArknightsMod.Content.Items.Material.BipolarNanoflake>(1)
        .AddIngredient<global::ArknightsMod.Content.Items.Material.ManganeseTrihydrate>(2)
        .AddIngredient(ItemID.FragmentNebula, 10)
        .AddTile(TileID.LunarCraftingStation)
        .Register();
}
