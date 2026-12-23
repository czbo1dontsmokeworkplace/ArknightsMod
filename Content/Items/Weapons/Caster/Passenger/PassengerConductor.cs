using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using ArknightsMod.Content.Items.Weapons.Caster.Leizi;

namespace ArknightsMod.Content.Items.Weapons.Caster.Passenger;

public sealed class PassengerConductor : ChainCasterStaff
{
    internal override ChainKind Kind => ChainKind.Passenger;
    protected override int[] EliteDamage => [47, 47, 47];

    public override void SetDefaults()
    {
        base.SetDefaults();
        Item.width = Item.height = 40;
        Item.mana = 12;
        Item.rare = ItemRarityID.Yellow;
        Item.value = Item.sellPrice(gold: 6);
    }

    public override void AddRecipes()
    {
        CreateRecipe()
            .AddIngredient<global::ArknightsMod.Content.Items.Material.BipolarNanoflake>(1)
            .AddIngredient<global::ArknightsMod.Content.Items.Material.OrironBlock>(2)
            .AddIngredient<LeiziStaff>()
            .AddIngredient(ItemID.MagnetSphere)
            .AddIngredient(ItemID.SpectreBar, 12)
            .AddIngredient(ItemID.CrystalShard, 15)
            .AddIngredient(ItemID.Wire, 40)
            .AddTile(ModContent.TileType<global::ArknightsMod.Content.Tiles.Infrastructure.FactoryTile>())
            .Register();
    }
}
