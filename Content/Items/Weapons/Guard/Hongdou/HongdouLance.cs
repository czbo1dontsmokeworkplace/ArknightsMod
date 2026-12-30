using ArknightsMod.Content.Items.Weapons.Vanguard;
using Terraria;
using Terraria.ID;

namespace ArknightsMod.Content.Items.Weapons.Guard.Hongdou;

// Keep the existing internal name so saved Vigna weapons receive the rework.
public class HongdouLance : VanguardSpearWeapon
{
    public override VanguardSpearKind Kind => VanguardSpearKind.Vigna;
    protected override int Rarity => ItemRarityID.Green;
    public override void SetDefaults()
    {
        base.SetDefaults();
        Item.damage = 16;
    }
    public override void AddRecipes() => CreateRecipe()
        .AddIngredient<global::ArknightsMod.Content.Items.Material.OrironCluster>()
        .AddIngredient<global::ArknightsMod.Content.Items.Material.Device>(2)
        .AddIngredient(ItemID.SoulofNight, 5)
        .AddIngredient(ItemID.Ichor, 3)
        .AddTile(TileID.Anvils).Register();
}
