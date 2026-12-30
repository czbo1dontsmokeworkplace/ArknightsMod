using ArknightsMod.Content.Items.Weapons.Caster;
using Terraria;
using Terraria.ID;

namespace ArknightsMod.Content.Items.Weapons.Caster.Click;

public sealed class ClickStaff : MechAccordStaffBase
{
    internal override UnitKind Kind => UnitKind.Click;
    public override string Texture => "ArknightsMod/Content/Projectiles/Caster/MechAccord/Assets/Click/Staff";

    public override void SetDefaults()
    {
        base.SetDefaults();
        Item.damage = 32;
        Item.rare = ItemRarityID.Orange;
        Item.value = Item.sellPrice(gold: 2);
    }

    public override void AddRecipes() => CreateRecipe()
        .AddIngredient(ItemID.MagicMissile)
        .AddIngredient(ItemID.Bone, 28)
        .AddIngredient(ItemID.Lens, 5)
        .AddIngredient(ItemID.Wire, 18)
        .AddIngredient(ItemID.Sapphire, 6)
        .AddTile(TileID.Anvils)
        .Register();
}
