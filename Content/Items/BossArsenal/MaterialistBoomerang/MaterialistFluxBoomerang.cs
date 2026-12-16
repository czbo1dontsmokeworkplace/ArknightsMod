using System;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace ArknightsMod.Content.Items.BossArsenal.MaterialistBoomerang;

public sealed class MaterialistFluxBoomerang : ModItem
{
    internal const string ArtRoot = "ArknightsMod/Content/Items/BossArsenal/MaterialistBoomerang/";
    internal const float MaxCharge = 100f, ReleaseThreshold = 10f;
    internal const int DropDenominator = 4;
    private float charge;

    internal float Charge => charge;
    internal static float Gain(float prior, float amount) => Math.Clamp(prior + amount, 0f, MaxCharge);
    internal static bool CanDischarge(float amount) => amount >= ReleaseThreshold;
    internal static float DischargeMultiplier(float amount) => 1f + 4f * Math.Clamp(amount / MaxCharge, 0f, 1f);
    internal static float ThrowMultiplier(float amount) => amount >= 80f ? 1.5f : amount >= 40f ? 1.25f : 1f;
    internal void AddCharge(float amount, Player owner)
    {
        charge = Gain(charge, amount);
        SyncCharge(owner);
    }

    private void SyncCharge(Player owner)
    {
        if (Main.netMode != NetmodeID.MultiplayerClient || owner.whoAmI != Main.myPlayer)
            return;
        for (int slot = 0; slot < owner.inventory.Length; slot++)
        {
            if (owner.inventory[slot] != Item) continue;
            NetMessage.SendData(MessageID.SyncEquipment, number: owner.whoAmI, number2: slot);
            break;
        }
    }

    public override void SetStaticDefaults()
    {
        Item.ResearchUnlockCount = 1;
        ItemID.Sets.ItemsThatAllowRepeatedRightClick[Type] = true;
    }

    public override void SetDefaults()
    {
        Item.width = Item.height = 68;
        Item.DamageType = DamageClass.Melee;
        Item.damage = 102;
        Item.knockBack = 6.4f;
        Item.rare = ItemRarityID.Lime;
        Item.value = Item.sellPrice(gold: 10);
        Item.useTime = Item.useAnimation = 21;
        Item.useStyle = ItemUseStyleID.Swing;
        Item.noMelee = true;
        Item.noUseGraphic = true;
        Item.autoReuse = true;
        Item.shoot = ModContent.ProjectileType<MaterialistFluxBlade>();
        Item.shootSpeed = 18f;
        Item.UseSound = SoundID.Item1;
    }

    public override void SaveData(TagCompound tag)
    {
        if (charge > 0f) tag["FluxCharge"] = charge;
    }

    public override void LoadData(TagCompound tag) => ReadCharge(tag.GetFloat("FluxCharge"));
    public override void NetSend(BinaryWriter writer) => writer.Write(charge);
    public override void NetReceive(BinaryReader reader) => ReadCharge(reader.ReadSingle());

    private void ReadCharge(float value) => charge = float.IsFinite(value) ? Gain(0f, value) : 0f;

    public override bool AltFunctionUse(Player player) => true;

    public override bool CanUseItem(Player player) => player.altFunctionUse == 2
        ? CanDischarge(charge)
        : player.ownedProjectileCounts[ModContent.ProjectileType<MaterialistFluxBlade>()] == 0;

    public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position,
        Vector2 velocity, int type, int damage, float knockback)
    {
        if (player.whoAmI != Main.myPlayer) return false;
        if (player.altFunctionUse == 2)
        {
            if (!CanDischarge(charge)) return false;
            var id = Projectile.NewProjectile(source, position, velocity * .78f,
                ModContent.ProjectileType<MaterialistFluxLightning>(), (int)(damage * DischargeMultiplier(charge)),
                knockback, player.whoAmI, 0f, 0f, charge / MaxCharge);
            if ((uint)id < Main.maxProjectiles)
            {
                charge = 0f;
                SyncCharge(player);
                if (!Main.dedServ)
                    SoundEngine.PlaySound(new SoundStyle(ArtRoot + "FluxRelease")
                        { Volume = .66f, Pitch = -.13f, MaxInstances = 3 }, position);
            }
            return false;
        }

        if (player.ownedProjectileCounts[ModContent.ProjectileType<MaterialistFluxBlade>()] != 0)
            return false;
        int index = Projectile.NewProjectile(source, position, velocity * MaterialistFluxBlade.BladeSpeedMultiplier,
            ModContent.ProjectileType<MaterialistFluxBlade>(), (int)(damage * ThrowMultiplier(charge)),
            knockback, player.whoAmI, 0f, 0f, charge / MaxCharge);
        if ((uint)index < Main.maxProjectiles)
            AddCharge(Main.rand.NextFloat(3f, 5f), player);
        return false;
    }

    public override void PostDrawInInventory(SpriteBatch spriteBatch, Vector2 position, Rectangle frame,
        Color drawColor, Color itemColor, Vector2 origin, float scale)
    {
        if (Main.LocalPlayer.HeldItem != Item || charge <= 0f) return;
        Vector2 offset = position + new Vector2(-13f, 19f) * scale;
        int width = Math.Max(10, (int)(26f * scale));
        int height = Math.Max(2, (int)(3f * scale));
        var bar = new Rectangle((int)offset.X, (int)offset.Y, width, height);
        spriteBatch.Draw(TextureAssets.MagicPixel.Value, bar, new Color(8, 21, 34, 230));
        bar.Width = Math.Max(1, (int)(width * charge / MaxCharge));
        spriteBatch.Draw(TextureAssets.MagicPixel.Value, bar, charge >= 80f ? Color.LightGoldenrodYellow :
            charge >= 40f ? new Color(255, 174, 53) : new Color(63, 215, 236));
    }
}
