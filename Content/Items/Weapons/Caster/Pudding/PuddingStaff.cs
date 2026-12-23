using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Items.Weapons.Caster.Pudding;

public sealed class PuddingStaff : ChainCasterStaff
{
    internal override ChainKind Kind => ChainKind.Pudding;
    protected override int[] EliteDamage => [30, 33, 36];

    public override void SetDefaults()
    {
        base.SetDefaults();
        Item.width = Item.height = 64;
        Item.mana = 7;
        Item.rare = ItemRarityID.Orange;
        Item.value = Item.sellPrice(silver: 75);
    }

    public override void AddRecipes() => CreateRecipe()
        .AddIngredient(ItemID.MagicMissile)
        .AddIngredient(ItemID.Bone, 25)
        .AddIngredient(ItemID.Wire, 20)
        .AddIngredient(ItemID.MeteoriteBar, 12)
        .AddIngredient(ItemID.Sapphire, 8)
        .AddTile(TileID.Anvils)
        .Register();
}
