using ArknightsMod.Players;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Items.Weapons.Charged;

public sealed class FartoothRifle : ChargedOperatorWeapon
{
    public override string Texture => "ArknightsMod/Content/Items/Weapons/Sniper/Fartooth/FartoothRifle";
    public override ChargedOperatorKind Kind => ChargedOperatorKind.Fartooth;
    protected override int PlaceholderItem => ItemID.SniperRifle;
    protected override int Rarity => ItemRarityID.Red;
    protected override int[] EliteDamage => [385, 410, 435];

    public override void SetDefaults()
    {
        base.SetDefaults();
        Item.width = 42;
        Item.height = 18;
        Item.scale = 1.65f;
        Item.useTime = Item.useAnimation = 81; // 2.7 seconds at double speed.
        Item.knockBack = 5f;
    }

    public override float UseSpeedMultiplier(Player player) => ChargedOperatorPlayer.ActiveSkill(player) switch
    {
        1 => 1.45f,
        2 => 2.10f,
        _ => 1f
    };

    public override void ModifyWeaponDamage(Player player, ref StatModifier damage)
    {
        base.ModifyWeaponDamage(player, ref damage);
        if (player.GetModPlayer<ChargedOperatorPlayer>().UnhurtTicks >= 300) damage *= 1.2f;
    }

    public override void AddRecipes() => CreateRecipe()
        .AddIngredient<FirewatchRifle>()
        .AddIngredient(ItemID.FragmentVortex, 12)
        .AddIngredient(ItemID.ShroomiteBar, 8)
        .AddTile(TileID.LunarCraftingStation)
        .Register();
}
