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
        ItemDropRule.Common(ModContent.ItemType<AbyssalSpine>()),
        ItemDropRule.Common(ModContent.ItemType<HeavensDeluge>()),
        ItemDropRule.Common(ModContent.ItemType<FinalTideFlute>()),
        ItemDropRule.Common(ModContent.ItemType<TidebornStaff>()),
        ItemDropRule.Common(ModContent.ItemType<TideIncarnation>())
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
    protected void Weapon(DamageClass damageClass, int ticks)
    {
        Item.width = Item.height = 40; Item.DamageType = damageClass;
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
    internal static bool MeetsSummonConditions(bool ocean, bool moonLordDefeated, bool encounterActive, bool moonLordActive)
        => ocean && moonLordDefeated && !encounterActive && !moonLordActive;
    public override bool CanUseItem(Player player) => MeetsSummonConditions(player.ZoneBeach, NPC.downedMoonlord,
        NPC.AnyNPCs(ModContent.NPCType<Isharmla>()), NPC.AnyNPCs(NPCID.MoonLordCore));
    public override bool? UseItem(Player player)
    {
        if (!CanUseItem(player)) return false;
        if (player.whoAmI != Main.myPlayer) return true;
        SoundEngine.PlaySound(SoundID.Item29, player.Center);
        if (Main.netMode == NetmodeID.MultiplayerClient)
            NetMessage.SendData(MessageID.SpawnBossUseLicenseStartEvent, number: player.whoAmI, number2: ModContent.NPCType<Isharmla>());
        else NPC.SpawnOnPlayer(player.whoAmI, ModContent.NPCType<Isharmla>());
        return true;
    }
    public override void AddRecipes() => CreateRecipe().AddIngredient(ItemID.FragmentSolar, 5).AddIngredient(ItemID.FragmentVortex, 5)
        .AddIngredient(ItemID.FragmentNebula, 5).AddIngredient(ItemID.FragmentStardust, 5)
        .AddTile(TileID.LunarCraftingStation).AddCondition(Condition.DownedMoonLord).Register();
}

public sealed class AbyssalSpine : TideItem
{
    protected override string IconArt => "AbyssalGreatsword";
    public override bool PreDrawInInventory(SpriteBatch batch, Vector2 position, Rectangle frame, Color drawColor,
        Color itemColor, Vector2 origin, float scale) => true;
    public override void SetDefaults()
    {
        Item.damage = 1201;
        Weapon(DamageClass.Melee, 28);
        Item.width = Item.height = 64; Item.useStyle = ItemUseStyleID.Swing; Item.noMelee = false;
        Item.knockBack = 7.5f; Item.UseSound = SoundID.Item1;
        Item.shoot = ModContent.ProjectileType<TideCutterDisk>(); Item.shootSpeed = 15.5f;
    }

    public override void OnHitNPC(Player player, NPC target, NPC.HitInfo hit, int damageDone)
    {
        if (damageDone > 0)
            TideBladeLight.Hit(target, player.MountedCenter, target.Center - player.MountedCenter, true, hit.Crit);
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

// Keep the existing item IDs for migration from older test builds.
public abstract class IsharmlaArsenalItem : TideItem
{
    protected abstract int Placeholder { get; }

    public override string Texture
    {
        get
        {
            string path = Isharmla.Root + Name;
            return ModContent.HasAsset(path) ? path : $"Terraria/Images/Item_{Placeholder}";
        }
    }

    // Keep the generated sprite's native alignment and scale; don't resize to
    // the legacy boss-icon framing used by the summoning item.
    public override bool PreDrawInInventory(SpriteBatch batch, Vector2 position, Rectangle frame, Color drawColor,
        Color itemColor, Vector2 origin, float scale) => true;
    public override bool PreDrawInWorld(SpriteBatch batch, Color lightColor, Color alphaColor,
        ref float rotation, ref float scale, int whoAmI) => true;
}

public sealed class FinalTideFlute : IsharmlaArsenalItem
{
    private const int WavesPerCast = 4;
    private const int WaveInterval = 4;
    protected override int Placeholder => ItemID.DemonScythe;

    public override void SetStaticDefaults()
    {
        base.SetStaticDefaults();
        ItemID.Sets.GamepadWholeScreenUseRange[Type] = true;
    }

    public override void SetDefaults()
    {
        Item.damage = 255;
        Weapon(DamageClass.Magic, WaveInterval * WavesPerCast);
        Item.useTime = WaveInterval;
        Item.useLimitPerAnimation = WavesPerCast;
        Item.reuseDelay = 12;
        Item.width = 36; Item.height = 40; Item.mana = 4;
        Item.shootSpeed = 9f; Item.UseSound = SoundID.Item21;
        Item.shoot = ModContent.ProjectileType<TideOrbitWyrm>();
    }

    public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position,
        Vector2 velocity, int type, int damage, float knockback)
    {
        if (player.whoAmI != Main.myPlayer)
            return false;
        Vector2 aim = velocity.SafeNormalize(new Vector2(player.direction, 0f));
        float launchSpeed = velocity == Vector2.Zero ? Item.shootSpeed : velocity.Length();
        Projectile first = LaunchWyrm(-1, 0f);
        Projectile second = LaunchWyrm(1, first.projUUID + 1f);
        if (first.whoAmI != second.whoAmI)
        {
            first.ai[1] = second.projUUID + 1f;
            first.netUpdate = true;
        }
        return false;

        Projectile LaunchWyrm(int side, float partner)
        {
            float spawnAngle = side * Main.rand.NextFloat(.30f, 1.15f);
            Vector2 spawn = player.MountedCenter - aim.RotatedBy(spawnAngle) * Main.rand.NextFloat(40f, 140f);
            float speed = launchSpeed * Main.rand.NextFloat(.92f, 1.08f);
            Vector2 heading = aim.RotatedByRandom(.05f);
            return Projectile.NewProjectileDirect(source, spawn, heading * speed, type, damage, knockback,
                player.whoAmI, speed, partner);
        }
    }
}

public sealed class TidebornStaff : IsharmlaArsenalItem
{
    protected override int Placeholder => ItemID.MagicalHarp;

    public override void SetStaticDefaults()
    {
        base.SetStaticDefaults();
        ItemID.Sets.StaffMinionSlotsRequired[Type] = 1;
        ItemID.Sets.GamepadWholeScreenUseRange[Type] = true;
        ItemID.Sets.LockOnIgnoresCollision[Type] = true;
    }

    public override void SetDefaults()
    {
        Item.damage = 190;
        Weapon(DamageClass.Summon, 28);
        Item.width = 28; Item.height = 36; Item.mana = 10;
        Item.useStyle = ItemUseStyleID.Swing;
        Item.shoot = ModContent.ProjectileType<TidebornMinion>();
        Item.buffType = ModContent.BuffType<TidebornBuff>();
        Item.shootSpeed = 1f; Item.UseSound = SoundID.Item26;
    }

    public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position,
        Vector2 velocity, int type, int damage, float knockback)
    {
        player.AddBuff(Item.buffType, 2);
        if (player.whoAmI == Main.myPlayer)
        {
            Vector2 cast = Main.MouseWorld;
            Vector2 delta = cast - player.MountedCenter;
            if (delta.LengthSquared() > 700f * 700f)
                cast = player.MountedCenter + delta.SafeNormalize(Vector2.UnitX) * 700f;
            int slot = Projectile.NewProjectile(source, cast, Vector2.Zero, type, damage, knockback, player.whoAmI);
            if (slot < Main.maxProjectiles)
                Main.projectile[slot].originalDamage = Item.damage;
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
