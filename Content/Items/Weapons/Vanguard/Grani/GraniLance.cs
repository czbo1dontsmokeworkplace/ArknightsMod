using ArknightsMod.Content.Items.Weapons.Guard.Hongdou;
using Terraria;
using Terraria.ID;

namespace ArknightsMod.Content.Items.Weapons.Vanguard.Grani;

public sealed class GraniLance : VanguardSpearWeapon
{
    public override VanguardSpearKind Kind => VanguardSpearKind.Grani;
    protected override int Rarity => ItemRarityID.LightRed;
    protected override int[] EliteDamage => [48, 57, 67];
    public override void AddRecipes() => CreateRecipe().AddIngredient<HongdouLance>()
        .AddRecipeGroup(OperatorWeaponRecipeGroups.CobaltOrPalladiumBar, 14)
        .AddIngredient(ItemID.SoulofLight, 8).AddIngredient(ItemID.CrystalShard, 12)
        .AddTile(TileID.Anvils).Register();
}
