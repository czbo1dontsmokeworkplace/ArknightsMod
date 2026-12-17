using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.GameContent;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Items.BossArsenal.Crazelyseon;

public abstract class CrazelyseonLootWeapon : ModItem
{
    internal const string AssetRoot = "ArknightsMod/Content/Items/BossArsenal/Crazelyseon/";

    // Standard early Hardmode inventory hit box; all four rendered textures are independent.
    protected void Defaults(DamageClass damageClass, int damage, int useTicks, float knockback)
    {
        Item.width = Item.height = 34;
        Item.damage = damage;
        Item.DamageType = damageClass;
        Item.useStyle = ItemUseStyleID.Shoot;
        Item.useTime = Item.useAnimation = useTicks;
        Item.knockBack = knockback;
        Item.autoReuse = true;
        Item.noMelee = true;
        Item.rare = ItemRarityID.LightPurple;
        Item.value = Item.sellPrice(gold: 3);
    }

    // Clamp the intended target; the server never reads another player's mouse.
    protected static Vector2 Cursor(Player player, float range)
    {
        Vector2 delta = Main.MouseWorld - player.MountedCenter;
        delta = delta.LengthSquared() > range * range ? delta.SafeNormalize(Vector2.UnitX) * range : delta;
        return player.MountedCenter + delta;
    }
}

public sealed class CrazelyseonReaver : CrazelyseonLootWeapon
{
    public override void SetDefaults()
    {
        Defaults(DamageClass.Melee, 39, 32, 3f);
        Item.noUseGraphic = true;
        Item.UseSound = SoundID.Item1;
        Item.shoot = ModContent.ProjectileType<CrazelyseonReturningBlade>();
        Item.shootSpeed = 1f;
    }

    public override bool CanUseItem(Player player)
    {
        CrazelyseonReaverPlayer state = player.GetModPlayer<CrazelyseonReaverPlayer>();
        return !state.Locked && !state.Guarding && !CrazelyseonReaverPlayer.WantsRight(player);
    }

    public override void PostDrawInInventory(SpriteBatch spriteBatch, Vector2 position, Rectangle frame,
        Color drawColor, Color itemColor, Vector2 origin, float scale)
    {
        var state = Main.LocalPlayer.GetModPlayer<CrazelyseonReaverPlayer>();
        if (!state.Locked) return;
        // Terraria's potion-delay cross, with cooldown-progress opacity.
        Texture2D mark = TextureAssets.Cd.Value;
        float progress = state.Remaining / (float)CrazelyseonReaverPlayer.ShatterTicks;
        spriteBatch.Draw(mark, position, null, new Color(255, 145, 165) * (.48f + .52f * progress), 0f,
            mark.Size() * .5f, MathHelper.Clamp(scale * 1.35f, .48f, .83f), SpriteEffects.None, 0f);
    }

    public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position,
        Vector2 velocity, int type, int damage, float knockback)
    {
        if (player.whoAmI != Main.myPlayer || !CanUseItem(player)) return false;
        Vector2 aim = Cursor(player, 470f);
        if (Vector2.DistanceSquared(aim, player.MountedCenter) < 65f * 65f)
            aim = player.MountedCenter + (aim - player.MountedCenter).SafeNormalize(new Vector2(player.direction, 0f)) * 65f;
        int target = CrazelyseonReturningBlade.PickTarget(aim, player.MountedCenter);
        // Keep nominal blade damage near the former five-blade attack.
        int bladeDamage = Math.Max(1, (int)MathF.Round(damage * 5f / CrazelyseonReaverPlayer.BladeCount));
        for (int i = 0; i < CrazelyseonReaverPlayer.BladeCount; i++)
            Projectile.NewProjectile(source, player.MountedCenter, Vector2.Zero, type, bladeDamage, knockback,
                player.whoAmI, aim.X, aim.Y, CrazelyseonReturningBlade.Encode(target, i));
        return false;
    }
}

public sealed class CrazelyseonSingularity : CrazelyseonLootWeapon
{
    public override void SetDefaults()
    {
        Defaults(DamageClass.Magic, 35, 20, 1.4f);
        Item.mana = 13;
        Item.useStyle = ItemUseStyleID.Swing;
        Item.autoReuse = false;
        Item.UseSound = SoundID.Item8;
        Item.shoot = ModContent.ProjectileType<CrazelyseonGravityWell>();
        Item.shootSpeed = 1f;
    }

    public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position,
        Vector2 velocity, int type, int damage, float knockback)
    {
        if (player.whoAmI != Main.myPlayer) return false;
        Vector2 aim = Cursor(player, CrazelyseonGravityWell.AimRange);
        Vector2 heading = (aim - player.MountedCenter).SafeNormalize(new Vector2(player.direction, 0f));
        Vector2 tip = CrazelyseonGravityWell.LegalAim(player.MountedCenter, player.MountedCenter + heading * 44f);
        Projectile.NewProjectile(source, tip, heading * 10f, type, damage, knockback, player.whoAmI, aim.X, aim.Y);
        return false;
    }
}

public sealed class CrazelyseonVortex : CrazelyseonLootWeapon
{
    public override void SetStaticDefaults()
    {
        ItemID.Sets.GamepadWholeScreenUseRange[Type] = true;
        ItemID.Sets.StaffMinionSlotsRequired[Type] = 1f;
        ItemID.Sets.LockOnIgnoresCollision[Type] = true;
    }

    public override void SetDefaults()
    {
        Defaults(DamageClass.Summon, 34, 34, 1.8f);
        Item.mana = 10;
        Item.UseSound = SoundID.Item8;
        Item.buffType = ModContent.BuffType<CrazelyseonVortexBlessing>();
        Item.shoot = ModContent.ProjectileType<CrazelyseonBoundVortex>();
        Item.shootSpeed = 1f;
    }

    public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position,
        Vector2 velocity, int type, int damage, float knockback)
    {
        if (player.whoAmI != Main.myPlayer) return false;
        player.AddBuff(Item.buffType, 3600);
        int index = Projectile.NewProjectile(source, player.Center, Vector2.Zero, type, damage, knockback, player.whoAmI);
        if ((uint)index < (uint)Main.maxProjectiles) Main.projectile[index].originalDamage = Item.damage;
        return false;
    }
}

public sealed class CrazelyseonVortexBlessing : ModBuff
{
    public override string Texture => CrazelyseonLootWeapon.AssetRoot + nameof(CrazelyseonVortex);
    public override void SetStaticDefaults() { Main.buffNoSave[Type] = true; Main.buffNoTimeDisplay[Type] = true; }

    public override void Update(Player player, ref int buffIndex)
    {
        if (player.ownedProjectileCounts[ModContent.ProjectileType<CrazelyseonBoundVortex>()] > 0)
            player.buffTime[buffIndex] = 18000;
        else
            player.DelBuff(buffIndex--);
    }
}
