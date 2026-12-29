using System.Linq;
using ArknightsMod.Content;
using ArknightsMod.Content.Projectiles.Guard.BladeRoutes;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Items.Weapons.Guard.BladeRoutes;

// The two close-range hitboxes are deliberately independent: one blade hit and
// one aura hit per target per swing. Child slashes cannot trigger this attack again.
public abstract class OperatorBladeWeapon : ExpansionWeaponBase
{
    public abstract int Kind { get; }
    public bool IsLord => Kind >= 3;
    public override string Texture => BladeRouteRules.WeaponTexture(Kind);
    public override void SetDefaults()
    {
        Item.width = Item.height = 44;
        Item.DamageType = DamageClass.Melee;
        Item.useTime = Item.useAnimation = BladeRouteRules.UseTicks(Kind);
        Item.useStyle = ItemUseStyleID.Swing; Item.autoReuse = true;
        Item.noUseGraphic = Item.noMelee = true;
        Item.shootsEveryUse = true; Item.shootSpeed = 18;
        Item.shoot = ModContent.ProjectileType<OperatorBladeSwing>();
        Item.knockBack = 4 + Kind % 3; Item.UseSound = SoundID.Item1;
        Item.rare = Kind switch { 0 or 3 => ItemRarityID.Blue, 1 or 4 => ItemRarityID.Orange, _ => ItemRarityID.Pink };
        Item.value = Item.sellPrice(silver: 50 + Kind % 3 * 100);
    }
    public override bool AltFunctionUse(Player player) => Kind >= 3;
    public override bool CanUseItem(Player player) => !ArknightsKeybinds.SkillActivatePressed(player) && !BladeRouteCombat.Swinging(player);
    public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
    {
        if (player.whoAmI != Main.myPlayer) return false;
        if (Kind is 3 or 5) LordReworkCombat.Swing(player, source, Kind, damage, knockback);
        else BladeRouteCombat.Swing(player,source,Kind,damage,knockback);
        return false;
    }
    public override bool PreDrawInInventory(SpriteBatch spriteBatch, Vector2 position, Rectangle frame, Color drawColor, Color itemColor, Vector2 origin, float scale)
    {
        // Compensate for the inventory fitting the entire two-blade sheet into one slot.
        float size = Kind == 5 ? frame.Width * scale : 42 * scale;
        BladeRouteArt.Icon(spriteBatch, Kind, position, drawColor, size);
        return false;
    }
    public override bool PreDrawInWorld(SpriteBatch spriteBatch, Color lightColor, Color alphaColor, ref float rotation, ref float scale, int whoAmI)
    {
        BladeRouteArt.Icon(spriteBatch, Kind, Item.Center - Main.screenPosition, lightColor, 48 * scale, rotation); return false;
    }
}

public sealed class CutterBlades : OperatorBladeWeapon
{
    public override int Kind => 0;
    public override void SetDefaults()
    {
        base.SetDefaults();
        Item.damage = 27;
    }
    public override void AddRecipes() => CreateRecipe().AddRecipeGroup(OperatorWeaponRecipeGroups.IronOrLeadBar, 10)
        .AddIngredient(ItemID.Topaz, 2).AddIngredient(ItemID.Wood, 8).AddTile(TileID.Anvils).Register();
}
public sealed class BibeakSword : OperatorBladeWeapon
{
    public override int Kind => 1;
    public override void SetDefaults()
    {
        base.SetDefaults();
        Item.damage = 40;
    }
    public override void AddRecipes() => CreateRecipe().AddIngredient<CutterBlades>().AddIngredient(ItemID.HellstoneBar, 12)
        .AddIngredient(ItemID.Feather, 5).AddTile(TileID.Anvils).Register();
}
public sealed class IreneSaber : OperatorBladeWeapon
{
    public override int Kind => 2;
    public override void SetDefaults()
    {
        base.SetDefaults();
        Item.damage = 163;
    }
    public override void AddRecipes() => CreateRecipe().AddIngredient<BibeakSword>().AddIngredient(ItemID.HallowedBar, 12)
        .AddIngredient(ItemID.SoulofSight, 5).AddTile(TileID.MythrilAnvil).Register();
}
public sealed class MidnightSword : OperatorBladeWeapon
{
    public override int Kind => 3;
    public override void SetDefaults()
    {
        base.SetDefaults();
        Item.damage = 94;
    }
    public override void AddRecipes() => CreateRecipe().AddRecipeGroup(OperatorWeaponRecipeGroups.IronOrLeadBar, 8)
        .AddIngredient(ItemID.Amethyst, 2).AddIngredient(ItemID.Wood, 6).AddTile(TileID.Anvils).Register();
}
public sealed class AreneSword : OperatorBladeWeapon
{
    public override bool IsLoadingEnabled(Mod mod) => false;
    public override int Kind => 4;
    public override void SetDefaults()
    {
        base.SetDefaults();
        Item.damage = 29;
    }
    public override void AddRecipes() => CreateRecipe().AddIngredient<global::ArknightsMod.Content.Items.Weapons.Guard.Frostleaf.FrostleafAxe>()
        .AddIngredient(ItemID.HellstoneBar, 12).AddIngredient(ItemID.Emerald, 3).AddTile(TileID.Anvils).Register();
}
public sealed class LapplandSwords : OperatorBladeWeapon
{
    public override int Kind => 5;
    public override void SetDefaults()
    {
        base.SetDefaults();
        Item.damage = 234;
    }
    public override void AddRecipes() => CreateRecipe().AddIngredient<global::ArknightsMod.Content.Items.Weapons.Guard.Frostleaf.FrostleafAxe>()
        .AddRecipeGroup(OperatorWeaponRecipeGroups.CobaltOrPalladiumBar, 12).AddIngredient(ItemID.SoulofNight, 8)
        .AddIngredient(ItemID.CrystalShard, 10).AddTile(TileID.MythrilAnvil).Register();
}

// Each retained Lord weapon owns its progression recipe.
