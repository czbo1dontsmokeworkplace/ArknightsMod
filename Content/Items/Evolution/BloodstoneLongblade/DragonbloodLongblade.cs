using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using System.Collections.Generic;

namespace ArknightsMod.Content.Items.Evolution.BloodstoneLongblade;

public sealed class DragonbloodLongblade : ModItem
{
    internal const string Root = "ArknightsMod/Content/Items/Evolution/BloodstoneLongblade/";
    internal const int LeftTicks = 22, RightTicks = 30, BaseDamage = 68;
    public override void SetStaticDefaults() => Item.ResearchUnlockCount = 1;

    public override void SetDefaults()
    {
        Item.width = 44; Item.height = 50;
        Item.damage = BaseDamage;
        Item.DamageType = DamageClass.Melee;
        Item.useTime = Item.useAnimation = LeftTicks;
        Item.knockBack = 8.5f;
        Item.crit = 4;
        Item.useStyle = ItemUseStyleID.Shoot;
        Item.noMelee = Item.noUseGraphic = Item.autoReuse = Item.useTurn = true;
        Item.shoot = ModContent.ProjectileType<DragonbloodThrust>();
        Item.shootSpeed = 5f;
        Item.value = Item.sellPrice(gold: 7);
        Item.rare = ItemRarityID.Pink;
    }

    public override bool AltFunctionUse(Player player) => true;
    public override bool? CanAutoReuseItem(Player player) => player.altFunctionUse == 2 ? false : null;
    public override bool CanUseItem(Player player)
    {
        bool charge = player.altFunctionUse == 2;
        Item.useTime = Item.useAnimation = charge ? RightTicks : LeftTicks;
        Item.channel = charge;
        Item.useLimitPerAnimation = 1;
        if (player.ownedProjectileCounts[ModContent.ProjectileType<DragonbloodThrust>()] != 0)
            return false;
        foreach (Projectile p in Main.ActiveProjectiles)
            if (p.owner == player.whoAmI && p.ModProjectile is DragonbloodChargeToss toss && !toss.Thrown) return false;
        return true;
    }

    public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity,
        int type, int damage, float knockback)
    {
        if (player.whoAmI != Main.myPlayer) return false;
        Vector2 aim = (Main.MouseWorld - player.MountedCenter).SafeNormalize(Vector2.UnitX * player.direction);
        bool charge = player.altFunctionUse == 2;
        int useFrames = Math.Max(6, player.itemAnimationMax > 0 ? player.itemAnimationMax : LeftTicks);
        Projectile p = Projectile.NewProjectileDirect(source, player.MountedCenter, aim,
            charge ? ModContent.ProjectileType<DragonbloodChargeToss>() : ModContent.ProjectileType<DragonbloodThrust>(),
            damage, knockback, player.whoAmI, 0f, charge ? 0f : useFrames);
        p.CritChance = player.GetWeaponCrit(Item);
        p.ArmorPenetration = player.GetWeaponArmorPenetration(Item);
        if (!charge) SoundEngine.PlaySound(SoundID.Item1 with { Pitch = -.18f }, player.MountedCenter);
        return false;
    }

    public override void ModifyTooltips(List<TooltipLine> tooltips) =>
        tooltips.Add(new TooltipLine(Mod, "BossWeaponOrigin", Language.GetTextValue("Mods.ArknightsMod.BossWeaponOrigin",
            Mod.Find<ModNPC>("Evolution").DisplayName.Value)));
}
