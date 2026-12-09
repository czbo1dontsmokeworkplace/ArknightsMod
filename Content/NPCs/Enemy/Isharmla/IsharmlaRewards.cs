using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.NPCs.Enemy.Isharmla;

public static class IsharmlaRewards
{
    internal static IItemDropRule[] GuaranteedAccessories() => new[]
    {
        ItemDropRule.Common(ModContent.ItemType<HeartOfTheTides>())
    };
    internal static IItemDropRule[] GuaranteedWeapons() => new[]
    {
        ItemDropRule.Common(ModContent.ItemType<AbyssalSpine>())
    };
}

public abstract class TideItem : ModItem
{
    public override string Texture => Isharmla.Root + IconArt;
    protected virtual string IconArt => "Head";
    protected virtual Rectangle? IconCrop => null;
    protected virtual float IconRotation => 0;
    protected virtual Texture2D IconTexture() => IsharmlaVisuals.Art(IconArt);
    public override void SetStaticDefaults() => Item.ResearchUnlockCount = 1;
    public override bool PreDrawInInventory(SpriteBatch batch, Vector2 position, Rectangle frame, Color drawColor, Color itemColor, Vector2 origin, float scale)
    {
        Texture2D art = IconTexture(); Rectangle area = IconCrop ?? art.Bounds;
        batch.Draw(art, position, area, Color.White, IconRotation, area.Size() * .5f,
            42f / System.Math.Max(area.Width, area.Height), SpriteEffects.None, 0); return false;
    }
    public override bool PreDrawInWorld(SpriteBatch batch, Color lightColor, Color alphaColor, ref float rotation, ref float scale, int whoAmI)
    {
        Texture2D art = IconTexture(); Rectangle area = IconCrop ?? art.Bounds;
        batch.Draw(art, Item.Center - Main.screenPosition, area, lightColor, IconRotation + rotation, area.Size() * .5f,
            38f / System.Math.Max(area.Width, area.Height), SpriteEffects.None, 0); return false;
    }
    protected void Weapon(int damage, DamageClass damageClass, int ticks)
    {
        Item.width = Item.height = 40; Item.damage = damage; Item.DamageType = damageClass;
        Item.useTime = Item.useAnimation = ticks; Item.useStyle = ItemUseStyleID.Shoot;
        Item.noMelee = true; Item.autoReuse = true; Item.knockBack = 4;
        Item.rare = ItemRarityID.Red; Item.value = Item.sellPrice(gold: 14);
    }
}

public sealed class CallOfTheTides : TideItem
{
    protected override string IconArt => "TideSeed";
    public override void SetStaticDefaults() { base.SetStaticDefaults(); ItemID.Sets.SortingPriorityBossSpawns[Type] = 21; }
    public override void SetDefaults()
    {
        Item.width = 32; Item.height = 26; Item.maxStack = 1; Item.rare = ItemRarityID.Red;
        Item.scale = .62f; // Hold up the same compact pearl used by the TideSeed projectile.
        Item.useTime = Item.useAnimation = 45; Item.useStyle = ItemUseStyleID.HoldUp; Item.consumable = false;
    }
    internal static bool MeetsSummonConditions(bool ocean, bool cultistDefeated, bool encounterActive, bool moonLordActive)
        => ocean && cultistDefeated && !encounterActive && !moonLordActive;
    public override bool CanUseItem(Player player) => MeetsSummonConditions(player.ZoneBeach, NPC.downedAncientCultist,
        NPC.AnyNPCs(ModContent.NPCType<Isharmla>()), NPC.AnyNPCs(NPCID.MoonLordCore));
    public override bool? UseItem(Player player)
    {
        if (player.whoAmI != Main.myPlayer) return true;
        SoundEngine.PlaySound(SoundID.Item29, player.Center);
        if (Main.netMode == NetmodeID.MultiplayerClient)
            NetMessage.SendData(MessageID.SpawnBossUseLicenseStartEvent, number: player.whoAmI, number2: ModContent.NPCType<Isharmla>());
        else NPC.SpawnOnPlayer(player.whoAmI, ModContent.NPCType<Isharmla>());
        return true;
    }
    public override void AddRecipes() => CreateRecipe().AddIngredient(ItemID.FragmentSolar, 5).AddIngredient(ItemID.FragmentVortex, 5)
        .AddIngredient(ItemID.FragmentNebula, 5).AddIngredient(ItemID.FragmentStardust, 5)
        .AddTile(TileID.LunarCraftingStation).AddCondition(Condition.DownedCultist).Register();
}

public sealed class AbyssalSpine : TideItem
{
    protected override string IconArt => "AbyssalGreatsword";
    public override void SetDefaults()
    {
        Weapon(132, DamageClass.Melee, 28);
        Item.width = Item.height = 64; Item.useStyle = ItemUseStyleID.Swing; Item.noMelee = false;
        Item.knockBack = 7.5f; Item.UseSound = SoundID.Item1;
        Item.shoot = ModContent.ProjectileType<TideCutterDisk>(); Item.shootSpeed = 15.5f;
    }

    public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position,
        Vector2 velocity, int type, int damage, float knockback)
    {
        if (player.whoAmI != Main.myPlayer) return false;
        Vector2 axis = velocity.SafeNormalize(new Vector2(player.direction, 0));
        Projectile.NewProjectile(source, player.MountedCenter + axis * 38f, velocity, type,
            System.Math.Max(1, (int)(damage * .72f)), knockback * .7f, player.whoAmI);
        Projectile.NewProjectile(source, player.MountedCenter, Vector2.Zero, ModContent.ProjectileType<TideGreatswordArc>(),
            0, 0, player.whoAmI, player.direction, System.Math.Max(1, player.itemAnimationMax));
        return false;
    }
}

public sealed class HeavensDeluge : TideItem
{
    public override bool IsLoadingEnabled(Mod mod) => false;
    public override string Texture => $"Terraria/Images/Item_{ItemID.AquaScepter}";
    protected override Texture2D IconTexture() => ModContent.Request<Texture2D>(Texture).Value;
    public override void SetDefaults()
    {
        Weapon(113, DamageClass.Ranged, 19); Item.useAmmo = AmmoID.Gel; Item.shootSpeed = 20;
        Item.shoot = ModContent.ProjectileType<TideBolt>(); Item.UseSound = SoundID.Item85;
    }
    public override Vector2? HoldoutOffset() => new Vector2(-8, 0);
    public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
    {
        if (player.whoAmI == Main.myPlayer)
            Projectile.NewProjectile(source, player.MountedCenter + velocity.SafeNormalize(Vector2.UnitX) * 48, velocity,
                ModContent.ProjectileType<TideBolt>(), damage, knockback, player.whoAmI);
        return false;
    }
}

public sealed class FinalTideFlute : TideItem
{
    public override bool IsLoadingEnabled(Mod mod) => false;
    public override string Texture => $"Terraria/Images/Item_{ItemID.MagicalHarp}";
    protected override Texture2D IconTexture() => ModContent.Request<Texture2D>(Texture).Value;
    public override void SetDefaults()
    {
        Weapon(75, DamageClass.Magic, 32); Item.mana = 14; Item.shootSpeed = 15; Item.UseSound = SoundID.Item26;
        Item.shoot = ModContent.ProjectileType<TideBolt>();
    }
    public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
    {
        if (player.whoAmI == Main.myPlayer)
            for (int i = 0; i < 3; i++) Projectile.NewProjectile(source, position, velocity, type, damage, knockback, player.whoAmI, 1, i * MathHelper.TwoPi / 3);
        return false;
    }
}

public sealed class TidebornStaff : TideItem
{
    public override bool IsLoadingEnabled(Mod mod) => false;
    public override string Texture => $"Terraria/Images/Item_{ItemID.MagicConch}";
    protected override Texture2D IconTexture() => ModContent.Request<Texture2D>(Texture).Value;
    public override void SetStaticDefaults()
    {
        base.SetStaticDefaults(); ItemID.Sets.StaffMinionSlotsRequired[Type] = 1;
        ItemID.Sets.GamepadWholeScreenUseRange[Type] = true; ItemID.Sets.LockOnIgnoresCollision[Type] = true;
    }
    public override void SetDefaults()
    {
        Weapon(62, DamageClass.Summon, 30); Item.mana = 10; Item.useStyle = ItemUseStyleID.Swing;
        Item.shoot = ModContent.ProjectileType<TidebornMinion>(); Item.buffType = ModContent.BuffType<TidebornBuff>(); Item.shootSpeed = 1;
        Item.UseSound = SoundID.Item44;
    }
    public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
    {
        player.AddBuff(Item.buffType, 18000);
        if (player.whoAmI == Main.myPlayer)
        {
            int slot = Projectile.NewProjectile(source, Main.MouseWorld, Vector2.Zero, type, damage, knockback, player.whoAmI);
            if (slot < Main.maxProjectiles) Main.projectile[slot].originalDamage = Item.damage;
        }
        return false;
    }
}

public sealed class HeartOfTheTides : TideItem
{
    public override string Texture => $"Terraria/Images/Projectile_{ProjectileID.Bubble}";
    protected override Texture2D IconTexture() => ModContent.Request<Texture2D>(Texture).Value;
    public override void SetDefaults()
    { Item.width = Item.height = 30; Item.accessory = true; Item.rare = ItemRarityID.Red; Item.value = Item.sellPrice(gold: 12); }
    public override void UpdateAccessory(Player player, bool hideVisual)
    {
        var tide = player.GetModPlayer<IsharmlaPlayer>();
        tide.HeartEquipped = true;
        tide.HeartVisual |= !hideVisual;
    }
}

public sealed class IsharmlaTreasureBag : ModItem
{
    // Borrow only the sprite. Opening this item still uses the Isharmla loot table.
    public override string Texture => $"Terraria/Images/Item_{ItemID.KingSlimeBossBag}";
    public override void SetStaticDefaults() { Item.ResearchUnlockCount = 3; ItemID.Sets.BossBag[Type] = true; }
    public override void SetDefaults()
    {
        Item.width = Item.height = 32; Item.maxStack = Item.CommonMaxStack; Item.consumable = true;
        Item.expert = true; Item.rare = ItemRarityID.Expert;
    }
    public override bool CanRightClick() => true;
    public override void ModifyItemLoot(ItemLoot loot)
    {
        foreach (IItemDropRule weapon in IsharmlaRewards.GuaranteedWeapons())
            loot.Add(weapon);
        foreach (IItemDropRule accessory in IsharmlaRewards.GuaranteedAccessories())
            loot.Add(accessory);
        loot.Add(ItemDropRule.CoinsBasedOnNPCValue(ModContent.NPCType<Isharmla>()));
    }
}
