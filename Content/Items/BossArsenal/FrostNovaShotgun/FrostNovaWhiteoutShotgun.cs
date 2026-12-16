using System;
using System.Collections.Generic;
using ArknightsMod.Content.Projectiles.Sniper.FrostNovaShotgun;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Items.BossArsenal.FrostNovaShotgun;

public sealed class FrostNovaWhiteoutShotgun : ModItem
{
    internal const string AssetRoot = "ArknightsMod/Content/Items/BossArsenal/FrostNovaShotgun/";
    internal const int LeftTicks = 75, RightTicks = 90, PelletCount = 40, DropDenominator = 4;
    internal const float MuzzleDistance = 48f, Spread = 15f, LeftSpeed = 18f;
    internal const int BaseDamage = 19;
    private static readonly SoundStyle Shot = SoundID.Item38;

    public override void SetStaticDefaults() => ItemID.Sets.ItemsThatAllowRepeatedRightClick[Type] = true;
    public override void SetDefaults()
    {
        Item.width = 76; Item.height = 32;
        Item.damage = BaseDamage;
        Item.DamageType = DamageClass.Ranged;
        Item.useAnimation = Item.useTime = LeftTicks;
        Item.knockBack = 2f;
        Item.shoot = ProjectileID.Bullet;
        Item.shootSpeed = LeftSpeed;
        Item.useAmmo = AmmoID.Bullet;
        Item.useStyle = ItemUseStyleID.Shoot;
        Item.UseSound = Shot;
        Item.noUseGraphic = Item.noMelee = Item.autoReuse = true;
        Item.rare = ItemRarityID.Pink;
        Item.value = Item.sellPrice(gold: 4);
    }

    public override bool AltFunctionUse(Player player) => true;
    public override bool NeedsAmmo(Player player) => player.altFunctionUse != 2;
    public override bool CanConsumeAmmo(Item ammo, Player player) => player.altFunctionUse != 2;
    public override bool CanUseItem(Player player)
    {
        bool alt = player.altFunctionUse == 2;
        Item.useTime = Item.useAnimation = alt ? RightTicks : LeftTicks;
        Item.UseSound = alt ? null : Shot;
        return !alt || player.ownedProjectileCounts[ModContent.ProjectileType<FrostNovaWhiteoutCloud>()] == 0;
    }

    internal static int PelletDamage(int damage) => Math.Max(1, (int)MathF.Round(damage * .46f));
    internal static int WhiteoutDamage(int weaponDamage) => Math.Max(1, weaponDamage * 2);

    public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity,
        int type, int damage, float knockback)
    {
        if (player.whoAmI != Main.myPlayer) return false;
        Vector2 aim = (Main.MouseWorld - player.MountedCenter).SafeNormalize(Vector2.UnitX * player.direction);
        Projectile.NewProjectile(source, player.MountedCenter, aim, ModContent.ProjectileType<FrostNovaWhiteoutHoldout>(),
            0, 0f, player.whoAmI, player.itemAnimationMax > 0 ? player.itemAnimationMax : Item.useAnimation, player.altFunctionUse);
        if (player.altFunctionUse == 2)
        {
            Projectile.NewProjectile(source, player.MountedCenter, aim * FrostNovaWhiteoutCloud.Speed,
                ModContent.ProjectileType<FrostNovaWhiteoutCloud>(), WhiteoutDamage(player.GetWeaponDamage(Item)), knockback, player.whoAmI);
            return false;
        }

        position = FrostNovaWhiteoutHoldout.Muzzle(player, aim);
        int pellet = ModContent.ProjectileType<FrostNovaCryogenicPellet>();
        for (int i = 0; i < PelletCount; i++)
        {
            Vector2 speed = velocity + new Vector2(Main.rand.NextFloat(-Spread, Spread), Main.rand.NextFloat(-Spread, Spread));
            // A near-cancelled random offset must still reach the same range within the pellet's lifetime.
            if (speed.LengthSquared() < 36f) speed = speed.SafeNormalize(aim) * 6f;
            int index = Projectile.NewProjectile(source, position, speed, pellet, PelletDamage(damage), knockback * .20f, player.whoAmI);
            if (!Main.projectile.IndexInRange(index)) break;
            Projectile p = Main.projectile[index];
            p.CritChance = player.GetWeaponCrit(Item);
            p.ArmorPenetration = player.GetWeaponArmorPenetration(Item) + 4;
        }
        return false;
    }

    public override void ModifyTooltips(List<TooltipLine> tooltips) =>
        tooltips.Add(new TooltipLine(Mod, "BossWeaponOrigin", Language.GetTextValue("Mods.ArknightsMod.BossWeaponOrigin",
            Mod.Find<ModNPC>("FrostNova").DisplayName.Value)));
}
