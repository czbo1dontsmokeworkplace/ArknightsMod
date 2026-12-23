using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using ArknightsMod.Content.Items.Weapons.Caster.Pudding;

namespace ArknightsMod.Content.Items.Weapons.Caster.Leizi;

public sealed class LeiziStaff : ChainCasterStaff
{
    internal override ChainKind Kind => ChainKind.Leizi;
    protected override int[] EliteDamage => [58, 60, 62];

    public override void SetDefaults()
    {
        base.SetDefaults();
        Item.width = Item.height = 40;
        Item.mana = 10;
        Item.rare = ItemRarityID.LightRed;
        Item.value = Item.sellPrice(gold: 3);
    }

    public override void AddRecipes()
    {
        CreateRecipe()
            .AddIngredient<PuddingStaff>()
            .AddIngredient<global::ArknightsMod.Content.Items.Material.RMA7024>(1)
            .AddIngredient<global::ArknightsMod.Content.Items.Material.CoagulatingGel>(2)
            .AddIngredient(ItemID.ThunderStaff)
            .AddIngredient(ItemID.HallowedBar, 12)
            .AddIngredient(ItemID.SoulofLight, 8)
            .AddIngredient(ItemID.CrystalShard, 15)
            .AddIngredient(ItemID.Wire, 20)
            .AddTile(TileID.MythrilAnvil)
            .Register();
    }
}
