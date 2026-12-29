using ArknightsMod.Content.Items.Weapons.Guard.Matoimaru;
using Terraria;
using Terraria.ID;

namespace ArknightsMod.Content.Items.Weapons.Charged;

public sealed class FrankaRapier : ChargedOperatorWeapon
{
    public override ChargedOperatorKind Kind => ChargedOperatorKind.Franka;
    protected override int PlaceholderItem => ItemID.Cutlass;
    protected override int Rarity => ItemRarityID.Lime;
    public override void SetDefaults()
    {
        base.SetDefaults();
        Item.damage = 531;
    }
    public override void AddRecipes() => CreateRecipe().AddIngredient<MataimaruGlaive>().AddIngredient(ItemID.ChlorophyteBar, 16).AddIngredient(ItemID.HellstoneBar, 12).AddIngredient(ItemID.Ectoplasm, 6).AddTile(TileID.MythrilAnvil).Register();
}
