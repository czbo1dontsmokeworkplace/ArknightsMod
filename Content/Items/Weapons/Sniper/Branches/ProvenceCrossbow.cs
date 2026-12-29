using ArknightsMod.Content.Projectiles.Sniper.Crossbows;
using Terraria;
using Terraria.ID;

namespace ArknightsMod.Content.Items.Weapons.Sniper.Branches;

public sealed class ProvenceCrossbow : BranchCrossbowWeapon
{
    public override string Texture => "ArknightsMod/Content/Items/Weapons/Sniper/Branches/ProvenceCrossbow";
    public override CrossbowKind Kind => CrossbowKind.Provence;
    protected override int PlaceholderItem => ItemID.AdamantiteRepeater;
    protected override int Rarity => ItemRarityID.LightPurple;
    public override void SetDefaults()
    {
        base.SetDefaults();
        Item.damage = 1601;
    }
    public override void AddRecipes() => CreateRecipe()
        .AddIngredient<global::ArknightsMod.Content.Items.Weapons.Sniper.Branches.MelaniteCrossbow>()
        .AddIngredient(ItemID.ChlorophyteBar, 12).AddIngredient(ItemID.ShroomiteBar, 8)
        .AddIngredient(ItemID.Ectoplasm, 10).AddTile(TileID.MythrilAnvil).Register();
}

