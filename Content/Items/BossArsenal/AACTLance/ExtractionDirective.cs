using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Items.BossArsenal.AACTLance;

public sealed class ExtractionDirective : ModItem
{
    internal const int Damage = 84;
    internal const int CommandInterval = 24;
    internal const int BurstShotInterval = 7;
    internal const float BladeThrowSpeed = 17.5f;
    internal const int ThrowInterval = 49;
    internal const float ThrowSpeed = 10.5f;
    internal const int DropDenominator = 4;
    public override void SetStaticDefaults() => ItemID.Sets.ItemsThatAllowRepeatedRightClick[Type] = true;

    public override void SetDefaults()
    {
        Item.width = Item.height = 68;
        Item.damage = Damage;
        Item.DamageType = DamageClass.Melee;
        Item.useStyle = ItemUseStyleID.Swing;
        Item.useTime = BurstShotInterval;
        Item.useAnimation = CommandInterval;
        Item.useLimitPerAnimation = 2;
        Item.noMelee = Item.noUseGraphic = Item.autoReuse = true;
        Item.shoot = ModContent.ProjectileType<ExtractionBlade>();
        Item.shootSpeed = ThrowSpeed;
        Item.knockBack = 4.2f;
        Item.rare = ItemRarityID.Pink;
        Item.value = Item.sellPrice(gold: 4);
    }
    public override void ModifyTooltips(List<TooltipLine> tooltips) =>
        tooltips.Add(new TooltipLine(Mod, "BossWeaponOrigin", Language.GetTextValue("Mods.ArknightsMod.BossWeaponOrigin",
            Mod.Find<ModNPC>("AACT").DisplayName.Value)));
    public override bool AltFunctionUse(Player player) => true;
    public override bool CanUseItem(Player player)
    {
        bool secondary = player.altFunctionUse == 2;
        Item.useTime = secondary ? ThrowInterval : BurstShotInterval;
        Item.useAnimation = secondary ? ThrowInterval : CommandInterval;
        return true;
    }
    public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity,
        int type, int damage, float knockback)
    {
        if (player.whoAmI != Main.myPlayer) return false;
        if (player.altFunctionUse == 2)
        {
            Vector2 aim = (Main.MouseWorld - player.MountedCenter).SafeNormalize(Vector2.UnitX * player.direction);
            Vector2 muzzle = player.MountedCenter + Collision.TileCollision(player.MountedCenter - new Vector2(4),
                aim * 22f, 8, 8, true, true);
            SoundEngine.PlaySound(SoundID.Item92 with { Volume = .52f, Pitch = -.38f }, muzzle);
            Fire(muzzle, aim * ThrowSpeed, ModContent.ProjectileType<DirectiveChargeLance>(),
                Math.Max(1, (int)(damage * 1.65f)), knockback * 1.5f);
        }
        else
        {
            Vector2 aim = (Main.MouseWorld - player.MountedCenter).SafeNormalize(Vector2.UnitX * player.direction);
            Vector2 start = player.MountedCenter + aim * 16f;
            SoundEngine.PlaySound(SoundID.Item93 with { Volume = .45f, Pitch = -.20f }, start);
            Fire(start, aim * BladeThrowSpeed, ModContent.ProjectileType<ExtractionBlade>(), damage, knockback, outbound: 1f);
        }
        return false;

        void Fire(Vector2 from, Vector2 move, int kind, int power, float kb, float index = 0, float outbound = 0)
        {
            int id = Projectile.NewProjectile(source, from, move, kind, power, kb, player.whoAmI, index, outbound);
            if (Main.projectile.IndexInRange(id))
            {
                Main.projectile[id].CritChance = player.GetWeaponCrit(Item);
                Main.projectile[id].ArmorPenetration = player.GetWeaponArmorPenetration(Item);
            }
        }
    }
}

internal static class DirectiveRules
{
    internal static float ViewRadius => Main.screenWidth * .5f / Math.Max(.25f, Main.GameViewMatrix.Zoom.X);
    // Training dummies can take hits even though they cannot die.
    internal static bool Hostile(NPC n) => n != null && n.active && n.life > 0 && !n.dontTakeDamage
        && (n.type == NPCID.TargetDummy || (!n.friendly && !n.townNPC && !NPCID.Sets.CountsAsCritter[n.type]));

    internal static float DistanceToBoxSq(Vector2 point, Rectangle box)
    {
        Vector2 closest = new(Math.Clamp(point.X, box.Left, box.Right), Math.Clamp(point.Y, box.Top, box.Bottom));
        return Vector2.DistanceSquared(point, closest);
    }
    internal static NPC SelectAround(Vector2 owner, float radius)
    {
        NPC selected = null;
        float bestEdge = float.PositiveInfinity;
        float bestCenter = float.PositiveInfinity;
        float radiusSq = radius * radius;
        foreach (NPC n in Main.ActiveNPCs)
        {
            if (!Hostile(n)) continue;
            float edge = DistanceToBoxSq(owner, n.Hitbox);
            if (edge > radiusSq || edge > bestEdge) continue;
            float center = Vector2.DistanceSquared(owner, n.Center);
            if (edge == bestEdge && center >= bestCenter) continue;
            selected = n;
            bestEdge = edge;
            bestCenter = center;
        }
        return selected;
    }
}
