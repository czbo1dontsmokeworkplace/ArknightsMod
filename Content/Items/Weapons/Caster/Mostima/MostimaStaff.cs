using ArknightsMod.Content.Items.Weapons.Charged;
using System;
using System.Collections.Generic;
using ArknightsMod.Content.Items.Weapons.Caster.Skyfire;
using ArknightsMod.Content.Projectiles.Caster.Mostima;
using ArknightsMod.Players;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Items.Weapons.Caster.Mostima;

public sealed class MostimaStaff : ExpansionWeaponBase
{
    protected override int[] EliteDamage => [225, 257, 297];
    public override void SetStaticDefaults() => Item.staff[Type] = true;
    public override void HoldItem(Player player)
    {
        base.HoldItem(player);
        if (player.whoAmI == Main.myPlayer && player.altFunctionUse == 2 && player.ownedProjectileCounts[Item.shoot] > 0)
            player.channel = ChargedOperatorWeapon.SecondaryHeld(player) && ChargedOperatorWeapon.WorldInputAllowed(player);
    }

    public override bool AltFunctionUse(Player player) => true;

    public override void SetDefaults()
    {
        Item.width = Item.height = 48;
        Item.damage = EliteDamage[0];
        Item.DamageType = DamageClass.Magic;
        Item.mana = 0; // The clock pays once per hand step, with no up-front/double charge.
        Item.useTime = Item.useAnimation = MostimaClockwork.BeatTicks;
        Item.useStyle = ItemUseStyleID.Shoot;
        Item.channel = Item.autoReuse = Item.noMelee = Item.noUseGraphic = true;
        Item.knockBack = 7f;
        Item.shoot = ModContent.ProjectileType<MostimaFocus>();
        Item.shootSpeed = 1f;
        Item.rare = ItemRarityID.Red;
        Item.value = Item.sellPrice(gold: 12);
    }
    private const int CastMana = 30;

    private static Item ManaCostItem(Item staff)
    {
        // Use normal mana reductions, item hooks and mana-flower handling for each
        // paid clock beat, without charging vanilla ItemCheck on initial channel.
        Item cost = staff.Clone();
        cost.mana = CastMana;
        return cost;
    }

    internal static bool PayCastMana(Player player) =>
        player.CheckMana(ManaCostItem(player.HeldItem), -1, true, false);

    public override void ModifyTooltips(List<TooltipLine> tooltips)
    {
        base.ModifyTooltips(tooltips);
        int mana = Main.LocalPlayer.GetManaCost(ManaCostItem(Item));
        string key = $"Mods.ArknightsMod.Items.{nameof(MostimaStaff)}.ManaPerCast";
        tooltips.Add(new TooltipLine(Mod, "MostimaMana", Language.GetTextValue(key, mana)));
    }
    internal static bool SkillActive(Player player, int index)
    {
        WeaponPlayer s = player.GetModPlayer<WeaponPlayer>();
        return s.SkillActive && s.Skill == index && s.CurrentSkill?.Key.Item == nameof(MostimaStaff);
    }
    private static readonly float[] AttackUp = { .3f,.35f,.4f,.45f,.5f,.55f,.6f,.75f,.9f,1f };
    private static readonly float[] KeyUp = { .6f,.7f,.8f,.9f,1f,1.1f,1.2f,1.35f,1.5f,1.7f };
    internal static Vector2 Aim(Player player) =>
        (Target(player) - player.MountedCenter).SafeNormalize(new Vector2(player.direction, 0));
    private static int Rank(Player player)
    {
        var s = player.GetModPlayer<WeaponPlayer>().CurrentSkill;
        return Math.Clamp((s?.ForceReplaceLevel ?? s?.Level ?? 1) - 1, 0, 9);
    }
    internal static Vector2 Target(Player player)
    {
        Vector2 offset = Main.MouseWorld - player.MountedCenter;
        if (!float.IsFinite(offset.X) || !float.IsFinite(offset.Y)) return player.MountedCenter;
        return player.MountedCenter + offset.SafeNormalize(Vector2.UnitX) * Math.Min(offset.Length(), 1000f);
    }
    public override bool CanUseItem(Player player)
    {
        if (ArknightsKeybinds.SkillActivatePressed(player))
        {
            player.GetModPlayer<MostimaStaffPlayer>().TryActivate();
            return false;
        }
        if (SkillActive(player, 1) || !player.GetModPlayer<MostimaStaffPlayer>().CanWindUp ||
            player.ownedProjectileCounts[ModContent.ProjectileType<MostimaCrossBurst>()] > 0) return false;
        Item.channel = true;
        Item.useTime = Item.useAnimation = MostimaClockwork.BeatTicks;
        return player.ownedProjectileCounts[ModContent.ProjectileType<MostimaFocus>()] == 0
            && player.ownedProjectileCounts[ModContent.ProjectileType<MostimaSwing>()] == 0
            && base.CanUseItem(player);
    }
    public override void ModifyWeaponDamage(Player player, ref StatModifier damage)
    {
        base.ModifyWeaponDamage(player, ref damage);
        if (SkillActive(player, 0)) damage *= 1f + AttackUp[Rank(player)];
        else if (SkillActive(player, 2)) damage *= 1f + KeyUp[Rank(player)];
    }
    public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position,
        Vector2 velocity, int type, int damage, float knockback)
    {
        if (player.whoAmI == Main.myPlayer)
        {
            int p = Projectile.NewProjectile(source, player.MountedCenter,
                (Main.MouseWorld - player.MountedCenter).SafeNormalize(Vector2.UnitX),
                ModContent.ProjectileType<MostimaFocus>(),
                damage, knockback, player.whoAmI);
            if (Main.projectile.IndexInRange(p)) Main.projectile[p].CritChance = player.GetWeaponCrit(Item);
        }
        return false;
    }
    public override void AddRecipes() => CreateRecipe().AddIngredient<SkyfireStaff>()
        .AddIngredient(ItemID.FragmentNebula, 18).AddIngredient(ItemID.FragmentStardust, 8)
        .AddTile(TileID.LunarCraftingStation).Register();
}
