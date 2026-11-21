using ArknightsMod.Content.Projectiles.Guard.Entelechia;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Items.Weapons.Guard.Reaper;

public abstract class ScytheWeapon : ExpansionWeaponBase
{
    internal virtual string HeldBladeTexture => Texture;

    public override void SetDefaults()
    {
        Item.damage = EliteDamage[0];
        Item.DamageType = DamageClass.Melee;
        Item.width = Item.height = 64;
        Item.knockBack = 4f;
        Item.useTime = Item.useAnimation = 30;
        Item.value = Item.sellPrice(gold: 2);
        Item.rare = ItemRarityID.Pink;
        Item.crit = 4;
        Item.noUseGraphic = Item.noMelee = true;
        Item.useStyle = ItemUseStyleID.Shoot;
        Item.useTurn = Item.channel = Item.autoReuse = true;
        Item.shootSpeed = 14f;
        Item.shoot = ModContent.ProjectileType<EntelechiaScytheBladeWaveProjectile>();
    }

    protected void Swing(Player player, Vector2 velocity, int damage, float knockback)
    {
        var blade = player.GetModPlayer<EntelechiaScythe_Player>().GetOrSpawnBlade(Item);
        blade?.BeginSwing(player, velocity, damage, knockback);
    }

    public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity,
        int type, int damage, float knockback)
    {
        if (player.whoAmI != Main.myPlayer)
            return false;

        Swing(player, velocity, damage, knockback);
        Projectile.NewProjectile(source, position, velocity, type, damage, knockback, player.whoAmI);
        return false;
    }
}
