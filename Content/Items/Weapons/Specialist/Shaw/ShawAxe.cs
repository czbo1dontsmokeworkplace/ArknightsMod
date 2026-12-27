using ArknightsMod.Content.Items.Material;
using ArknightsMod.Content.Projectiles.Specialist.Shaw;
using ArknightsMod.Content.Tiles.Infrastructure;
using ArknightsMod.Players;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Items.Weapons.Specialist.Shaw;

// Both old item IDs now resolve to the upgradeable axe. Keep the cannon PNG as the alternate held sprite.
[LegacyName("ShawWaterCannon")]
public sealed class ShawAxe : ExpansionWeaponBase
{
    protected override int[] EliteDamage => [39, 47, 57];
    internal const int SwingTime = 45, SprayTime = 80;
    internal const string Art = "ArknightsMod/Content/Items/Weapons/Specialist/Shaw/";

    public override void SetDefaults()
    {
        Item.damage = EliteDamage[0];
        Item.DamageType = DamageClass.MeleeNoSpeed;
        Item.width = Item.height = 52;
        Item.knockBack = 6f;
        Item.crit = 4;
        Item.value = Item.sellPrice(silver: 35);
        Item.rare = ItemRarityID.Green;
        Item.useTime = Item.useAnimation = SwingTime;
        Item.useStyle = ItemUseStyleID.Swing;
        Item.noMelee = Item.noUseGraphic = false; Item.autoReuse = true;
        Item.shoot = ModContent.ProjectileType<ShawPose>();
        Item.shootSpeed = 1f;
    }

    public override bool AltFunctionUse(Player player) => true;

    internal static bool Ready(Player player, WeaponPlayer skills) =>
        skills.CurrentSkill != null && skills.StockCount > 0 && !skills.SkillActive && !NecrosisPlayer.BlocksSkill(player);

    public override bool CanUseItem(Player player)
    {
        if (player.ownedProjectileCounts[Item.shoot] > 0 ||
            player.ownedProjectileCounts[ModContent.ProjectileType<ShawSkillWater>()] > 0)
            return false;

        bool right = player.altFunctionUse == 2;
        if (right && player.controlDown && player.GetModPlayer<ShawPlayer>().SwitchHeld) return false;
        bool hotkey = ArknightsKeybinds.SkillActivatePressed(player);
        // The shared activation key simulates a left click. Never turn an unready skill into an axe swing.
        if (hotkey && !right && !Ready(player, player.GetModPlayer<WeaponPlayer>()))
            return false;
        Item.useStyle = right || hotkey ? ItemUseStyleID.Shoot : ItemUseStyleID.Swing;
        Item.noMelee = Item.noUseGraphic = right || hotkey;
        Item.useTime = Item.useAnimation = right && player.controlDown ? 12 : right || hotkey ? SprayTime : SwingTime;
        return true;
    }

    public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position,
        Vector2 velocity, int type, int damage, float knockback)
    {
        if (player.whoAmI != Main.myPlayer) return false;
        var skills = player.GetModPlayer<WeaponPlayer>();
        bool right = player.altFunctionUse == 2;
        if (right && player.controlDown)
        {
            player.GetModPlayer<ShawPlayer>().SwitchHeld = true;
            if (skills.TrySelectSkill(this, 1 - skills.Skill) && !Main.dedServ)
                Main.NewText(skills.CurrentSkill.Label.Value, new Color(112, 218, 255));
            return false;
        }

        if (!right && !ArknightsKeybinds.SkillActivatePressed(player)) return false;
        
            ShawAction action = !Ready(player, skills) ? ShawAction.Spray : skills.Skill == 1 ? ShawAction.HighPressure : ShawAction.Steam;
        float angle = velocity.SafeNormalize(Vector2.UnitX * player.direction).ToRotation();
        Projectile.NewProjectile(source, player.MountedCenter, Vector2.Zero, type, damage, knockback,
            player.whoAmI, angle, (int)action, right ? 1f : 0f);
        return false;
    }

    public override void OnHitNPC(Player player, NPC target, NPC.HitInfo hit, int damageDone)
    {
        if (damageDone > 0)
            ShawCombat.Push(player, target, Vector2.UnitX * player.direction, 1f);
    }

    public override void AddRecipes()
    {
        CreateRecipe()
            .AddIngredient<IntegratedDevice>()
            .AddIngredient<Polyester>(2)
            .AddIngredient(ItemID.AquaScepter)
            .AddIngredient(ItemID.Gel, 25)
            .AddRecipeGroup(OperatorWeaponRecipeGroups.IronOrLeadBar, 5)
            .AddIngredient(ItemID.Switch)
            .AddIngredient(ItemID.Wire, 25)
            .AddTile<FactoryTile>()
            .Register();

        if (ModContent.TryFind<ModItem>(ShawCompatibility.PreviousItem, out var previous))
            CreateRecipe().AddIngredient(previous.Type).AddTile(TileID.WorkBenches).Register();
    }
}

internal sealed class ShawCompatibility : ModSystem
{
    internal const string PreviousItem = "ArknightsLostAndFound/ShawAxeMotionReview";

    public override void PostAddRecipes()
    {
        // Retire only the old one-way preview recipe when the companion is installed.
        if (!ModContent.TryFind<ModItem>(PreviousItem, out var previous)) return;
        int axe = ModContent.ItemType<ShawAxe>();
        for (int i = 0; i < Recipe.numRecipes; i++)
        {
            Recipe recipe = Main.recipe[i];
            if (recipe.Mod == previous.Mod && recipe.createItem.type == previous.Type &&
                recipe.requiredItem.Count == 1 && recipe.HasIngredient(axe))
                recipe.DisableRecipe();
        }
    }
}

internal sealed class ShawPlayer : ModPlayer
{
    internal bool SwitchHeld;
    public override void ResetEffects()
    {
        if (!Main.mouseRight || !Player.controlDown || Player.HeldItem.ModItem is not ShawAxe) SwitchHeld = false;
    }

    public override void ModifyHitByProjectile(Projectile proj, ref Player.HurtModifiers modifiers)
    {
        if (Player.HeldItem.ModItem is ShawAxe && proj.hostile &&
            (proj.DamageType.CountsAsClass(DamageClass.Magic) ||
             proj.type is ProjectileID.ShadowBeamHostile or ProjectileID.InfernoHostileBolt
                or ProjectileID.InfernoHostileBlast or ProjectileID.CultistBossIceMist))
            modifiers.FinalDamage *= .93f;
    }
}
