using System;
using ArknightsMod.Content.Projectiles.Guard.Earthshaker;
using ArknightsMod.Content.Items.Weapons.Charged;
using ArknightsMod.Players;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Items.Weapons.Guard.Earthshaker;

public abstract class EarthshakerWeapon : ExpansionWeaponBase
{
    public abstract EarthshakerKind Kind { get; }
    public override string Texture => EarthshakerRules.Art(Kind);
    public override void SetStaticDefaults() => ItemID.Sets.ItemsThatAllowRepeatedRightClick[Type] = true;
    public override void SetDefaults()
    {
        Item.width = Item.height = 54; Item.DamageType = DamageClass.Melee;
        Item.knockBack = 9 + (int)Kind; Item.shootSpeed = 1;
        Item.shoot = ModContent.ProjectileType<EarthshakerHeldHammer>();
        Item.rare = Kind switch { EarthshakerKind.Odda => ItemRarityID.Orange, EarthshakerKind.Zima => ItemRarityID.Lime, _ => ItemRarityID.Red };
        Item.value = Item.sellPrice(gold: 2 + (int)Kind * 5); Configure(false);
    }
    internal void Configure(bool throwing)
    {
        Item.hammer = 0;
        Item.shoot = throwing ? ModContent.ProjectileType<EarthshakerReturningHammer>() : ModContent.ProjectileType<EarthshakerHeldHammer>();
        Item.shootSpeed = throwing ? EarthshakerReturningHammer.ThrowSpeed : 1f;
        Item.knockBack = throwing ? 9f : 9 + (int)Kind;
        Item.useStyle = ItemUseStyleID.Swing;
        Item.noMelee = true; Item.noUseGraphic = throwing; Item.channel = !throwing;
        Item.useTurn = !throwing; Item.autoReuse = true;
        Item.useTime = Item.useAnimation = 15;
        Item.UseSound = throwing ? SoundID.Item1 with { Pitch = -.5f } : SoundID.Item1;
    }
    public override bool AltFunctionUse(Player player) => true;
    public override bool CanUseItem(Player player)
    {
        var state = player.GetModPlayer<EarthshakerPlayer>();
        if (ArknightsKeybinds.SkillActivatePressed(player)) { state.TryActivate(); return false; }
        if (!ChargedOperatorWeapon.WorldInputAllowed(player) || state.Busy || state.Throwing) return false;
        // At CanUseItem Terraria has already selected the action. Do not re-read the
        // previous SetControls state, which may belong to another slot or user interface.
        Configure(player.altFunctionUse == 2);
        return base.CanUseItem(player);
    }
    public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
    {
        var state = player.GetModPlayer<EarthshakerPlayer>();
        if (player.whoAmI != Main.myPlayer) return false;
        if (player.altFunctionUse == 2)
        {
            Vector2 aim = velocity.SafeNormalize(Vector2.UnitX * player.direction);
            float distance = global::ArknightsMod.Content.OperatorSupport.OperatorWeaponRuntime.IsSurrogate(player)
                ? 280f : Vector2.Distance(player.MountedCenter, Main.MouseWorld);
            // Lift the arc just enough to meet a horizontal cursor, without
            // overriding downward throws, gamepad aim or a surrogate's heading.
            float flight = MathHelper.Clamp(distance / EarthshakerReturningHammer.ThrowSpeed, 0f, 26f);
            Vector2 launch = aim * EarthshakerReturningHammer.ThrowSpeed;
            launch.Y -= player.gravDir * EarthshakerReturningHammer.Gravity * .5f * flight * Math.Abs(aim.X);
            Projectile.NewProjectile(source, player.MountedCenter, launch, ModContent.ProjectileType<EarthshakerReturningHammer>(),
                damage, knockback, player.whoAmI, 0f, 0f, (int)Kind);
            return false;
        }
        state.BeginCharge(damage, knockback);
        return false;
    }
    public override void OnHitNPC(Player player, NPC target, NPC.HitInfo hit, int damageDone) => player.GetModPlayer<EarthshakerPlayer>().CreditAttack();
}

public sealed class OddaHammer : EarthshakerWeapon
{
    public override EarthshakerKind Kind => EarthshakerKind.Odda;
    public override void SetDefaults()
    {
        base.SetDefaults();
        Item.damage = 173;
    }
    public override void AddRecipes() => CreateRecipe().AddIngredient(ItemID.HellstoneBar, 12)
        .AddRecipeGroup(OperatorWeaponRecipeGroups.GoldOrPlatinumBar, 8).AddIngredient(ItemID.StoneBlock, 35).AddTile(TileID.Anvils).Register();
}
public sealed class ZimaFuryHammer : EarthshakerWeapon
{
    public override EarthshakerKind Kind => EarthshakerKind.Zima;
    public override void SetDefaults()
    {
        base.SetDefaults();
        Item.damage = 252;
    }
    public override void AddRecipes() => CreateRecipe().AddIngredient<OddaHammer>()
        .AddRecipeGroup("ArknightsMod:CobaltOrPalladiumBar", 16)
        .AddIngredient(ItemID.SoulofLight, 8).AddTile(TileID.Anvils).Register();
}
public sealed class PepeHammer : EarthshakerWeapon
{
    public override EarthshakerKind Kind => EarthshakerKind.Pepe;
    public override void SetDefaults()
    {
        base.SetDefaults();
        Item.damage = 258;
    }
    public override void AddRecipes() => CreateRecipe().AddIngredient<ZimaFuryHammer>().AddIngredient(ItemID.FragmentSolar, 12)
        .AddIngredient(ItemID.FragmentStardust, 12).AddIngredient(ItemID.Amber, 8).AddTile(TileID.LunarCraftingStation).Register();
}
