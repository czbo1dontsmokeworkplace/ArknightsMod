using ArknightsMod.Content.Items.Weapons.Charged;
using ArknightsMod.Content.Items.Weapons.Guard.Melantha;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Items.Weapons.Guard.Matoimaru;

[LegacyName("MatoimaruNaginata")]
public sealed class MataimaruGlaive : ChargedOperatorWeapon
{
    public override ChargedOperatorKind Kind => ChargedOperatorKind.Matoimaru;
    public override string Texture => "ArknightsMod/Content/Items/Weapons/Guard/Matoimaru/MataimaruGlaive";
    protected override int PlaceholderItem => ItemID.Muramasa;
    protected override int Rarity => ItemRarityID.Pink;
    public override void SetDefaults()
    {
        base.SetDefaults();
        Item.damage = 135;
    }
    public override void AddRecipes() => CreateRecipe().AddIngredient<MelanthasSword>()
        .AddRecipeGroup(OperatorWeaponRecipeGroups.CobaltOrPalladiumBar, 14).AddIngredient(ItemID.SoulofNight, 8)
        .AddTile(TileID.MythrilAnvil).Register();
}
