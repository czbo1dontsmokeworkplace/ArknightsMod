using ArknightsMod.Content;
using ArknightsMod.Players;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Items.Weapons.Guard.Reaper;

public abstract class ReaperWeapon : ScytheWeapon
{
    public override bool CanUseItem(Player player)
    {
        if (ArknightsKeybinds.SkillActivatePressed(player)) {
            player.GetModPlayer<ReaperPlayer>().TryActivate();
            return false;
        }
        return base.CanUseItem(player);
    }

    public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity,
        int type, int damage, float knockback)
    {
        if (player.whoAmI != Main.myPlayer)
            return false;

        float power = player.GetModPlayer<ReaperPlayer>().BeginAttack();
        return base.Shoot(player, source, position, velocity, type, (int)(damage * power), knockback);
    }

    public override float UseSpeedMultiplier(Player player) => player.GetModPlayer<ReaperPlayer>().AttackSpeed;

    public override void ModifyWeaponDamage(Player player, ref StatModifier damage)
    {
        base.ModifyWeaponDamage(player, ref damage);
        damage *= player.GetModPlayer<ReaperPlayer>().DamageMultiplier;
    }
}

public sealed class HumusScythe : ReaperWeapon
{
    public override string Texture => "Terraria/Images/Item_" + ItemID.Sickle;
    protected override int[] EliteDamage => [42, 51, 60];

    public override void SetDefaults()
    {
        base.SetDefaults();
        Item.knockBack = 5;
        Item.value = Item.sellPrice(silver: 300);
        Item.rare = ItemRarityID.LightRed;
    }

    public override void AddRecipes() => CreateRecipe().AddIngredient(ItemID.Sickle)
        .AddRecipeGroup(OperatorWeaponRecipeGroups.CobaltOrPalladiumBar, 14).AddIngredient(ItemID.SoulofLight, 6)
        .AddIngredient(ItemID.Chain, 3).AddTile(TileID.Anvils).Register();
}

public sealed class LaPlumaScythe : ReaperWeapon
{
    protected override int[] EliteDamage => [60, 75, 90];

    public override void SetDefaults()
    {
        base.SetDefaults();
        Item.knockBack = 6;
        Item.value = Item.sellPrice(silver: 550);
        Item.rare = ItemRarityID.Lime;
    }

    public override void AddRecipes() => CreateRecipe().AddIngredient<HumusScythe>()
        .AddIngredient(ItemID.ChlorophyteBar, 14).AddIngredient(ItemID.Ectoplasm, 6).AddTile(TileID.MythrilAnvil).Register();
}
