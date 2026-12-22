using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Items.BossArsenal.Vector;

public sealed class VectorLoot : ModSystem
{
    internal static int[] Weapons() => new[] {
        ModContent.ItemType<AegisRam>(), ModContent.ItemType<SwarmHalo>(),
        ModContent.ItemType<PulsePack>(), ModContent.ItemType<PlateRelay>()
    };

    public override void PostSetupContent()
    {
        int[] weapons = Weapons();
        for (int i = 0; i < weapons.Length; ++i)
            ItemID.Sets.ShimmerTransformToItem[weapons[i]] = weapons[(i + 1) % weapons.Length];
    }
}

public abstract class VectorWeapon : ModItem
{
    public override void SetStaticDefaults() => Item.ResearchUnlockCount = 1;

    protected void Configure<T>(DamageClass category, int damage, int time, float knockback) where T : ModProjectile
    {
        Item.width = 42;
        Item.height = 42;
        Item.rare = ItemRarityID.Yellow;
        Item.value = Item.sellPrice(gold: 8);
        Item.DamageType = category;
        Item.damage = damage;
        Item.knockBack = knockback;
        Item.useStyle = ItemUseStyleID.Shoot;
        Item.useTime = Item.useAnimation = time;
        Item.noUseGraphic = Item.noMelee = Item.autoReuse = true;
        Item.shootSpeed = 1f;
        Item.shoot = ModContent.ProjectileType<T>();
    }

    protected static Vector2 Aim(Player player) =>
        (Main.MouseWorld - player.MountedCenter).SafeNormalize(Vector2.UnitX * player.direction);
}

public sealed class PlateRelay : VectorWeapon
{
    public override void SetStaticDefaults()
    {
        base.SetStaticDefaults();
        ItemID.Sets.StaffMinionSlotsRequired[Type] = 1f;
        ItemID.Sets.GamepadWholeScreenUseRange[Type] = true;
        ItemID.Sets.LockOnIgnoresCollision[Type] = true;
    }
    public override void SetDefaults()
    {
        Configure<TacticalPlate>(DamageClass.Summon, 120, 26, 3f);
        Item.buffType = ModContent.BuffType<PlateFormation>();
        Item.mana = 10;
        Item.noUseGraphic = false;
        Item.useStyle = ItemUseStyleID.Swing;
        Item.UseSound = SoundID.Item44;
    }
    public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position,
        Vector2 velocity, int type, int damage, float knockback)
    {
        player.AddBuff(Item.buffType, 2);
        Projectile plate = Projectile.NewProjectileDirect(source, player.MountedCenter - new Vector2(player.direction * 32, 30),
            Vector2.Zero, type, damage, knockback, player.whoAmI);
        plate.originalDamage = Item.damage;
        return false;
    }
}

