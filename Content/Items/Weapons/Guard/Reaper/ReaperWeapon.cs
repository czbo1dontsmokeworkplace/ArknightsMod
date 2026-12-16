using ArknightsMod.Content;
using ArknightsMod.Content.Projectiles.Guard.Reaper;
using ArknightsMod.Players;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Items.Weapons.Guard.Reaper;

// ScytheWeapon also registers a persistent Entelechia blade. These two use their own timed swing.
public abstract class ReaperWeapon : ExpansionWeaponBase
{
    public override void SetStaticDefaults() => ItemID.Sets.ItemsThatAllowRepeatedRightClick[Type] = true;

    public override void SetDefaults()
    {
        Item.damage = EliteDamage[0];
        Item.DamageType = DamageClass.Melee;
        Item.width = Item.height = 64;
        Item.useTime = Item.useAnimation = 39;
        Item.crit = 4;
        Item.noUseGraphic = Item.noMelee = Item.autoReuse = true;
        Item.useStyle = ItemUseStyleID.Shoot;
        Item.shootSpeed = 1f;
        Item.shoot = ModContent.ProjectileType<ReaperSwing>();
    }

    public override bool AltFunctionUse(Player player) => true;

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

        var reaper = player.GetModPlayer<ReaperPlayer>();
        float power = reaper.BeginAttack();
        var move = power > 1f ? ScytheMove.Charged : reaper.Active ? ScytheMove.Reap : ScytheMove.Cut;
        Vector2 aim = velocity.SafeNormalize(Vector2.UnitX * player.direction);
        Projectile.NewProjectile(source, player.MountedCenter, Vector2.Zero, type, (int)(damage * power),
            knockback, player.whoAmI, aim.ToRotation(), player.itemAnimationMax, ReaperSwing.Encode(Item, move));
        return false;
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
    protected override int[] EliteDamage => [50, 61, 71];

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
    protected override int[] EliteDamage => [152, 156, 160];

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
