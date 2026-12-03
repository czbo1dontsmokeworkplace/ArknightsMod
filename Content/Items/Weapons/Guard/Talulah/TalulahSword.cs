using ArknightsMod.Content.Items.Material;
using ArknightsMod.Content.Projectiles.Charged;
using ArknightsMod.Content.Projectiles.Guard.Talulah;
using ArknightsMod.Content.Tiles.Infrastructure;
using ArknightsMod.Players;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Items.Weapons.Guard.Talulah;

public sealed class TalulahSword : ExpansionWeaponBase
{
    internal const float IdleReach = 85f;
    protected override int[] EliteDamage => [184, 218, 254];

    public override void SetDefaults()
    {
        Item.damage = EliteDamage[0];
        Item.DamageType = DamageClass.Melee;
        Item.width = Item.height = 64;
        Item.useTime = Item.useAnimation = 27;
        Item.useStyle = ItemUseStyleID.Shoot;
        Item.shoot = ModContent.ProjectileType<TalulahSwing>();
        Item.shootSpeed = 1f;
        Item.value = Item.sellPrice(gold: 14);
        Item.rare = ItemRarityID.Yellow;
        Item.knockBack = 5.5f;
        Item.crit = 6;
        Item.noMelee = Item.noUseGraphic = true;
        Item.autoReuse = true;
    }

    public override bool CanUseItem(Player player) => player.altFunctionUse != 2
        && !player.GetModPlayer<TalulahCombatPlayer>().CoronaActive && !ArknightsKeybinds.SkillActivatePressed(player);

    internal static bool IdleBlade(Player player) =>
        player.HeldItem.ModItem is TalulahSword && !player.dead && !player.CCed && player.itemAnimation == 0
        && player.ownedProjectileCounts[ModContent.ProjectileType<TalulahSwing>()] == 0;

    internal static float IdleAngle(Player player) =>
        (player.direction < 0 ? MathHelper.Pi : 0f) + .64f * player.direction * player.gravDir;

    public override void HoldItem(Player player)
    {
        base.HoldItem(player);
        if (IdleBlade(player) && !player.GetModPlayer<TalulahCombatPlayer>().CoronaChanneling)
            BladeSwingTemplate.Pose(player, IdleAngle(player));
    }

    public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position,
        Vector2 velocity, int type, int damage, float knockback)
    {
        if (player.whoAmI != Main.myPlayer || player.GetModPlayer<TalulahCombatPlayer>().CoronaActive || player.altFunctionUse == 2)
            return false;

        var combat = player.GetModPlayer<TalulahCombatPlayer>();
        Vector2 aim = (Main.MouseWorld - player.MountedCenter).SafeNormalize(Vector2.UnitX * player.direction);
        damage = (int)(damage * combat.CounterPower);
        var skills = player.GetModPlayer<WeaponPlayer>();
        bool whiteNight = skills.Skill == 0 && !skills.SkillActive && skills.StockCount > 0 && !skills.SkillRecoveryBlocked;
        float duration = MathHelper.Clamp(player.itemAnimationMax, 12, 100);
        Projectile.NewProjectile(source, player.MountedCenter, aim, type,
            damage, knockback, player.whoAmI, whiteNight ? 1f : 0f, duration);
        return false;
    }

    public override string GetSkillActivateKeyHint() =>
        Language.GetTextValue("Mods.ArknightsMod.Talulah.SkillHint", ArknightsKeybinds.SkillActivateKeyDisplay);

    public override void AddRecipes() => CreateRecipe()
        .AddIngredient(ItemID.BrokenHeroSword)
        .AddIngredient(ItemID.BeetleHusk, 8)
        .AddIngredient(ItemID.HellstoneBar, 16)
        .AddIngredient<KetonColloid>(2)
        .AddTile(ModContent.TileType<FactoryTile>())
        .Register();
}
