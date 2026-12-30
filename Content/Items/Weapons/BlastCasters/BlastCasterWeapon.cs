using System;
using System.IO;
using Terraria.ModLoader.IO;
using System.Collections.Generic;
using ArknightsMod.Content;
using ArknightsMod.Content.Projectiles.BlastCasters;
using ArknightsMod.Players;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.GameContent;
using Terraria.Localization;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Items.Weapons.BlastCasters;

public abstract class BlastCasterWeapon : ExpansionWeaponBase
{
    public abstract BlastCasterKind Kind { get; }
    public override string Texture => BlastCasterRules.GunTexture;
    private bool pickingAmmo;
    private const int EnergyCooldownTicks = 600;
    private ulong energyReadyAt;
    private int energyCooldownDuration;
    internal int EnergyCooldown => energyReadyAt > Main.GameUpdateCount
        ? (int)Math.Min((ulong)EnergyCooldownTicks, energyReadyAt - Main.GameUpdateCount) : 0;
    internal float EnergyCooldownProgress => energyCooldownDuration > 0
        ? 1f - EnergyCooldown / (float)energyCooldownDuration : 1f;

    internal void StartEnergyCooldown() => RestoreEnergyCooldown(EnergyCooldownTicks, EnergyCooldownTicks);

    private void RestoreEnergyCooldown(int remaining, int duration)
    {
        energyCooldownDuration = Math.Clamp(duration, 0, EnergyCooldownTicks);
        remaining = Math.Clamp(remaining, 0, energyCooldownDuration);
        energyReadyAt = remaining > 0 ? Main.GameUpdateCount + (ulong)remaining : 0UL;
    }
    public override void SaveData(TagCompound tag)
    {
        base.SaveData(tag);
        if (EnergyCooldown <= 0) return;
        tag["energyCooldown"] = EnergyCooldown;
        tag["energyCooldownDuration"] = energyCooldownDuration;
    }
    public override void LoadData(TagCompound tag)
    {
        base.LoadData(tag);
        RestoreEnergyCooldown(tag.GetInt("energyCooldown"), tag.GetInt("energyCooldownDuration"));
    }
    public override void NetSend(BinaryWriter writer)
    {
        base.NetSend(writer);
        writer.Write((ushort)EnergyCooldown);
        writer.Write((ushort)energyCooldownDuration);
    }
    public override void NetReceive(BinaryReader reader)
    {
        base.NetReceive(reader);
        RestoreEnergyCooldown(reader.ReadUInt16(), reader.ReadUInt16());
    }
    public override ModItem Clone(Item newEntity)
    { var copy = (BlastCasterWeapon)base.Clone(newEntity); copy.pickingAmmo = false; return copy; }
    public override void SetDefaults()
    {
        Item.width = 58; Item.height = 26;
        Item.DamageType = DamageClass.Ranged;
        Item.useTime = Item.useAnimation = BlastCasterRules.Interval(Kind);
        Item.useStyle = ItemUseStyleID.Shoot;
        Item.noMelee = Item.noUseGraphic = Item.channel = Item.autoReuse = true;
        Item.useAmmo = AmmoID.Gel;
        Item.shoot = ModContent.ProjectileType<BlastCasterHoldout>();
        Item.shootSpeed = BlastCasterRules.FlameSpeed(Kind);
        Item.knockBack = Kind == BlastCasterKind.Corroserum ? .8f : 1.5f;
        Item.rare = Kind == BlastCasterKind.Corroserum ? ItemRarityID.LightRed : Kind == BlastCasterKind.Ifrit ? ItemRarityID.Yellow : ItemRarityID.Red;
        Item.value = Item.sellPrice(gold: 3 + (int)Kind * 5);
    }
    public override bool AltFunctionUse(Player player) => false;
    public override bool CanConsumeAmmo(Item ammo, Player player) => pickingAmmo;
    internal bool PickGel(Player player, bool consume, out int damage, out float knockback, out int ammo)
    {
        pickingAmmo = true;
        try { return player.PickAmmo(Item, out _, out _, out damage, out knockback, out ammo, !consume); }
        finally { pickingAmmo = false; }
    }
    public override void HoldItem(Player player)
    {
        base.HoldItem(player);
        var state = player.GetModPlayer<BlastCasterPlayer>();
        state.HandleInput(this);
        state.CheckQuasar(this);
    }
    public override bool CanUseItem(Player player)
    {
        if (ArknightsKeybinds.SkillActivatePressed(player))
        { player.GetModPlayer<BlastCasterPlayer>().HandleInput(this); return false; }
        if (player.altFunctionUse == 2) return false; // No alternate-fire action.
        return player.ownedProjectileCounts[ModContent.ProjectileType<BlastCasterHoldout>()] == 0;
    }
    public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
    {
        if (player.whoAmI == Main.myPlayer)
            Projectile.NewProjectile(source, player.MountedCenter, velocity.SafeNormalize(Vector2.UnitX * player.direction),
                ModContent.ProjectileType<BlastCasterHoldout>(), 0, 0, player.whoAmI, (int)Kind);
        return false;
    }
    public override string GetSkillActivateKeyHint() => Language.GetTextValue("Mods.ArknightsMod.BlastCasterText.SkillKey",
        string.IsNullOrEmpty(ArknightsKeybinds.SkillActivateKeyDisplay) ? "?" : ArknightsKeybinds.SkillActivateKeyDisplay);
}

public sealed class CorroserumFlamethrower : BlastCasterWeapon
{
    public override string Texture => "ArknightsMod/Content/Items/Weapons/BlastCasters/CorroserumFlamethrower";
    public override BlastCasterKind Kind => BlastCasterKind.Corroserum;
    public override void SetDefaults()
    {
        base.SetDefaults();
        Item.damage = 112;
    }
    public override void AddRecipes()
    {
        foreach (int fuel in new[] { ItemID.CursedFlame, ItemID.Ichor })
            CreateRecipe().AddIngredient(ItemID.IllegalGunParts).AddIngredient(ItemID.HellstoneBar, 12)
                .AddIngredient(fuel, 10).AddIngredient(ItemID.Gel, 100).AddRecipeGroup("IronBar", 10)
                .AddCondition(Condition.Hardmode).AddTile(TileID.Anvils).Register();
    }
}
public sealed class IfritFlamethrower : BlastCasterWeapon
{
    public override string Texture => "ArknightsMod/Content/Items/Weapons/BlastCasters/IfritFlamethrower";
    public override BlastCasterKind Kind => BlastCasterKind.Ifrit;
    public override void SetDefaults()
    {
        base.SetDefaults();
        Item.damage = 174;
    }
    // Normalize the item asset once on the graphics thread, including the vanilla
    // mouse cursor, recipe and chest paths which can bypass inventory draw hooks.
    public override void Load()
    {
        base.Load();
        if (Main.dedServ) return;
        string asset = Texture;
        Main.QueueMainThreadAction(() =>
        {
            var texture = ModContent.Request<Texture2D>(asset,ReLogic.Content.AssetRequestMode.ImmediateLoad).Value;
            var pixels = new Color[texture.Width*texture.Height];
            texture.GetData(pixels);
            for (int y=0;y<texture.Height;y++)
                Array.Reverse(pixels,y*texture.Width,texture.Width);
            texture.SetData(pixels);
        });
    }
    // Retain old inventory items; Cinder Testament now occupies this route slot.
    public override void AddRecipes() { }
}
public sealed class AphrissaProjector : BlastCasterWeapon
{
    public override BlastCasterKind Kind => BlastCasterKind.Aphrissa;
    public override void SetDefaults()
    {
        base.SetDefaults();
        Item.damage = 175;
    }
    public override void AddRecipes() => CreateRecipe().AddIngredient<global::ArknightsMod.Content.Items.BossArsenal.CinderTestament>()
        .AddIngredient(ItemID.FragmentVortex, 18).AddIngredient(ItemID.FragmentNebula, 12)
        .AddIngredient(ItemID.ShroomiteBar, 12).AddIngredient(ItemID.Gel, 200)
        .AddTile(TileID.LunarCraftingStation).Register();
}
