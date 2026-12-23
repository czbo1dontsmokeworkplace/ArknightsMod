using ArknightsMod.Content.Items.Weapons.Caster;
using ArknightsMod.Content.Items.Weapons.Caster.Click;
using Terraria;
using Terraria.ID;

namespace ArknightsMod.Content.Items.Weapons.Caster.Rockrock;

public sealed class RockrockStaff : MechAccordStaffBase
{
    protected override int[] EliteDamage => [50, 52, 54];
    internal override UnitKind Kind => UnitKind.Rockrock;
    internal override float Reach => 1200f;

    public override void SetDefaults()
    {
        base.SetDefaults();
        Item.rare = ItemRarityID.LightRed;
        Item.value = Item.sellPrice(gold: 6);
    }

    public override void AddRecipes() => CreateRecipe()
        .AddIngredient<ClickStaff>()
        .AddIngredient(ItemID.HallowedBar, 12)
        .AddIngredient(ItemID.SoulofMight, 8)
        .AddIngredient(ItemID.Wire, 30)
        .AddIngredient(ItemID.CrystalShard, 16)
        .AddTile(TileID.MythrilAnvil)
        .Register();
}
