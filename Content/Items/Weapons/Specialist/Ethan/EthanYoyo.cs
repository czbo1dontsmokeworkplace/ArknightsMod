using ArknightsMod.Content.Projectiles.Specialist.Ethan;
using Terraria;
using Terraria.DataStructures;
using Microsoft.Xna.Framework;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Items.Weapons.Specialist.Ethan;

// By T
public sealed class EthanYoyo : ExpansionWeaponBase
{
    protected override int[] EliteDamage => [47, 56, 67]; // 原面板降低 10%，取整。
    public override string Texture => "Terraria/Images/Item_" + ItemID.Chik;
    public override void SetStaticDefaults()
    {
        ItemID.Sets.Yoyo[Type] = true;
        ItemID.Sets.GamepadExtraRange[Type] = 15;
        ItemID.Sets.GamepadSmartQuickReach[Type] = true;
    }
    public override void SetDefaults()
    {
        Item.width = Item.height = 28;
        Item.damage = EliteDamage[0];
        Item.DamageType = DamageClass.MeleeNoSpeed;
        Item.useStyle = ItemUseStyleID.Shoot;
        Item.useTime = Item.useAnimation = 22;
        Item.autoReuse = Item.noMelee = Item.noUseGraphic = true;
        Item.knockBack = 1f;
        Item.shoot = ModContent.ProjectileType<EthanSpinningYoyo>();
        Item.shootSpeed = 24f;
        Item.rare = ItemRarityID.Pink;
        Item.value = Item.sellPrice(gold: 4);
        Item.UseSound = SoundID.Item1;
    }
    public override bool AltFunctionUse(Player player) => true;
    public override bool CanUseItem(Player player)
    {
        if (ArknightsKeybinds.SkillActivatePressed(player))
        {
            player.GetModPlayer<EthanYoyoPlayer>().TryActivate();
            return false;
        }
        bool normal = player.altFunctionUse == 2;
        Item.channel = normal;
        Item.useTime = Item.useAnimation = normal ? 22 : 10;
        Item.shoot = normal ? ModContent.ProjectileType<EthanSpinningYoyo>() : ModContent.ProjectileType<EthanOrbit>();
        if (player.ownedProjectileCounts[ModContent.ProjectileType<EthanSpinningYoyo>()] > 0 ||
            player.ownedProjectileCounts[ModContent.ProjectileType<EthanOrbit>()] > 0) return false;
        return (normal || player.GetModPlayer<EthanOrbitDelay>().Remaining == 0) && base.CanUseItem(player);
    }

    public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position,
        Vector2 velocity, int type, int damage, float knockback)
    {
        if (player.altFunctionUse == 2) return true;
        if (player.whoAmI == Main.myPlayer)
            Projectile.NewProjectile(source, player.MountedCenter, Vector2.Zero, ModContent.ProjectileType<EthanOrbit>(),
                damage * 3, knockback, player.whoAmI, velocity.SafeNormalize(Vector2.UnitX * player.direction).ToRotation());
        return false;
    }
    public override void AddRecipes() => CreateRecipe()
     .AddIngredient<global::ArknightsMod.Content.Items.Material.Sugar>(1)
     .AddIngredient<global::ArknightsMod.Content.Items.Material.SugarSubstitute>(2).AddIngredient(ItemID.WoodYoyo)
        .AddIngredient(ItemID.JungleSpores, 12)
        .AddIngredient(ItemID.GreenDye)
        .AddTile(ModContent.TileType<global::ArknightsMod.Content.Tiles.Infrastructure.FactoryTile>()).Register();
}
