using System;
using System.Collections.Generic;
using ArknightsMod.Systems.Gameplay.Damage;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Items.Weapons.Endfield.Perlica;

public sealed class WildWanderer : ModItem
{
    internal const string TextKey = "Mods.ArknightsMod.WildWanderer.";
    internal const int BaseDamage = 13;
    internal static int ProgressDamage => (NPC.downedPlantBoss ? 34 : 0) + (NPC.downedMoonlord ? 59 : 0);

    public override void Unload() => WandererVisuals.Unload();

    public override void SetDefaults()
    {
        Item.width = 40;
        Item.height = 44;
        Item.damage = BaseDamage;
        Item.DamageType = DamageClass.Magic;
        Item.mana = 4;
        Item.useStyle = ItemUseStyleID.Shoot;
        Item.useTime = Item.useAnimation = 12;
        Item.autoReuse = true;
        Item.noMelee = Item.noUseGraphic = true;
        Item.knockBack = 2.3f;
        Item.rare = ItemRarityID.Green;
        Item.value = Item.sellPrice(silver: 65);
        Item.shoot = ModContent.ProjectileType<WandererPulse>();
        Item.shootSpeed = 17f;
    }

    public override bool AltFunctionUse(Player player) => true;

    public override bool CanUseItem(Player player)
    {
        var state = player.GetModPlayer<WildWandererPlayer>();
        if (player.whoAmI != Main.myPlayer) return true;
        if (state.Busy || EndfieldCombat.UltimateClick(player)) return false;
        return player.altFunctionUse != 2 || (state.StrikeCooldown == 0 && EndfieldCombat.SP(player) >= 100 &&
            !global::ArknightsMod.Players.NecrosisPlayer.BlocksSkill(player));
    }

    public override void ModifyManaCost(Player player, ref float reduce, ref float mult)
    {
        if (player.altFunctionUse == 2) mult = 0f;
    }

    public override void ModifyWeaponDamage(Player player, ref StatModifier damage) => damage.Base += ProgressDamage;

    public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position,
        Vector2 velocity, int type, int damage, float knockback)
    {
        if (player.whoAmI != Main.myPlayer) return false;
        var state = player.GetModPlayer<WildWandererPlayer>();
        if (state.Busy) return false;
        if (player.altFunctionUse == 2)
        {
            if (state.StrikeCooldown > 0 || !EndfieldCombat.Spend(player)) return false;
            if (WandererStrike.CastBattleVolley(source, player, damage, knockback))
                state.Battle();
            else EndfieldCombat.Recover(player, 100);
        }
        else if (EndfieldCombat.ExecutionTarget(player) is NPC victim)
        {
            if (WandererAttack.Cast<WandererExecution>(source, player, victim.Center, victim, damage, 400, knockback))
                state.Interrupt(56);
        }
        else
        {
            int beat = state.Beat;
            Vector2 aim = WandererTargeting.Aim(player, 720f, 115f, out NPC target);
            int power = beat switch { 0 => 25, 1 => 30, 2 => 37, _ => 57 };
            if (WandererAttack.Cast<WandererPulse>(source, player, aim, target, damage, power, knockback, beat))
            {
                WandererAttack.Cast<WandererPulse>(source, player, aim, target, damage, power, knockback,
                    beat | WandererPulse.SecondUnit);
                state.Combo.Attack(player);
                state.Advance();
            }
        }
        return false;
    }

    public override void ModifyTooltips(List<TooltipLine> tooltips)
    {
        if (Main.dedServ) return;
        string key = ArknightsKeybinds.SkillActivateKeyDisplay;
        if (string.IsNullOrEmpty(key)) key = Language.GetTextValue(TextKey + "Unbound");
        tooltips.Add(new TooltipLine(Mod, "Ultimate", Language.GetTextValue(TextKey + "Ultimate", key))
        {
            OverrideColor = WandererVisuals.Gold
        });
        tooltips.Add(new TooltipLine(Mod, "Growth", Language.GetTextValue(TextKey + "Growth",
            NPC.downedPlantBoss ? "✓" : "○", NPC.downedMoonlord ? "✓" : "○")));
    }

    public override void AddRecipes() => CreateRecipe()
        .AddIngredient(ItemID.Topaz, 4)
        .AddIngredient(ItemID.FallenStar, 2)
        .AddIngredient(ItemID.Glass, 6)
        .AddRecipeGroup(RecipeGroupID.IronBar, 4)
        .AddTile(TileID.Anvils)
        .Register();
}

public sealed class WildWandererPlayer : ModPlayer
{
    internal const int MaxCharge = 80;
    internal const int UltimateDuration = 137;
    private const int UltimateInterval = 600;
    internal int UltimateTicks => Math.Max(0, UltimateCooldown - (UltimateInterval - UltimateDuration));
    internal int StrikeCooldown, UltimateCooldown;
    internal readonly EndfieldComboWindow Combo = new();
    private int castLock, beatTimer, queued;
    internal bool Busy => castLock > 0 || queued > 0;
    internal int Charge { get; private set; }
    internal int Beat { get; private set; }

    // At 60 Hz, impacts are 24, 60, 108 and 192 ticks into the four-part sequence.
    internal void Advance()
    {
        castLock = Beat switch { 0 => 36, 1 or 2 => 48, _ => 84 };
        Beat = (Beat + 1) % 4;
        beatTimer = castLock + 60;
    }

    internal void Interrupt(int ticks)
    {
        castLock = ticks;
        Beat = beatTimer = 0;
    }

    internal void Battle()
    {
        castLock = StrikeCooldown = 54;
        beatTimer += 54;
    }

    internal void Gain(int amount)
    {
        if (Player.dead || Charge == MaxCharge) return;
        Charge = Math.Min(Charge + amount, MaxCharge);
        if (Charge == MaxCharge && Player.HeldItem.ModItem is WildWanderer)
            CombatText.NewText(Player.Hitbox, WandererVisuals.Gold, Language.GetTextValue(WildWanderer.TextKey + "Ready"));
    }

    public override void PostUpdate()
    {
        if (StrikeCooldown > 0) StrikeCooldown--;
        if (UltimateCooldown > 0) UltimateCooldown--;
        if (castLock > 0) castLock--;
        if (beatTimer > 0 && --beatTimer == 0) Beat = 0;

        if (Player.whoAmI == Main.myPlayer && Player.HeldItem.ModItem is not WildWanderer) Combo.InterruptBuild();
        if (Player.whoAmI != Main.myPlayer || Player.HeldItem.ModItem is not WildWanderer ||
            Player.dead || Player.mouseInterface || Main.playerInventory || Player.talkNPC >= 0 ||
            Player.noItems || Player.CCed || global::ArknightsMod.Players.NecrosisPlayer.BlocksSkill(Player))
        {
            queued = 0;
            return;
        }
        if (Charge == MaxCharge && UltimateCooldown == 0 &&
            (EndfieldCombat.UltimateClick(Player) || ArknightsKeybinds.SkillActivateJustPressed(Player)))
            queued = 90;
        if (queued <= 0) return;
        queued--;
        if (castLock > 0) return;

        Vector2 aim = WandererTargeting.Aim(Player, 860f, 100f, out NPC target);
        Item item = Player.HeldItem;
        if (WandererAttack.Cast<WandererOrbitalDrop>(Player.GetSource_ItemUse(item), Player, aim, target,
            Player.GetWeaponDamage(item), 445, 6f))
        {
            Charge = queued = 0;
            UltimateCooldown = UltimateInterval;
            Interrupt(UltimateDuration);
        }
    }

    public override void UpdateDead()
    {
        Charge = queued = StrikeCooldown = UltimateCooldown = 0;
        Combo.Reset();
        Interrupt(0);
    }
}

internal static class WandererTargeting
{
    internal static NPC Root(NPC target) =>
        Main.npc.IndexInRange(target.realLife) && Main.npc[target.realLife].active ? Main.npc[target.realLife] : target;

    internal static float ClearDistance(Vector2 origin, Vector2 direction, float maxDistance)
    {
        float distance = 0f;
        while (distance < maxDistance)
        {
            float next = Math.Min(maxDistance, distance + 12f);
            if (!Collision.CanHitLine(origin + direction * distance, 1, 1, origin + direction * next, 1, 1)) break;
            distance = next;
        }
        return distance;
    }

    internal static Vector2 ClampPoint(Vector2 origin, Vector2 destination, float range)
    {
        Vector2 delta = destination - origin;
        Vector2 direction = delta.SafeNormalize(Vector2.UnitX);
        return origin + direction * ClearDistance(origin, direction, Math.Min(range, delta.Length()));
    }

    internal static Vector2 Aim(Player player, float range, float snap, out NPC target)
    {
        Vector2 center = player.MountedCenter;
        Vector2 cursor = ClampPoint(center, Main.MouseWorld, range);
        target = null;
        float best = snap * snap;
        foreach (NPC candidate in Main.ActiveNPCs)
        {
            if (!candidate.CanBeChasedBy() || !candidate.WithinRange(center, range)) continue;
            Vector2 nearest = Vector2.Clamp(cursor, candidate.position, candidate.position + candidate.Size);
            float score = Vector2.DistanceSquared(cursor, nearest);
            if (score >= best || !Collision.CanHitLine(center, 1, 1, candidate.Center, 1, 1)) continue;
            best = score;
            target = candidate;
        }
        return target?.Center ?? cursor;
    }
}

public sealed class WandererIonization : ModBuff
{
    public override string Texture => "Terraria/Images/Buff_" + BuffID.Electrified;
    public override void SetStaticDefaults()
    {
        Main.debuff[Type] = true;
        Main.buffNoSave[Type] = true;
        BuffID.Sets.IsATagBuff[Type] = true;
    }
}

public sealed class WandererConductivity : ModBuff
{
    public override string Texture => "Terraria/Images/Buff_" + BuffID.Ichor;
    public override void SetStaticDefaults()
    {
        Main.debuff[Type] = true;
        Main.buffNoSave[Type] = true;
        BuffID.Sets.IsATagBuff[Type] = true;
    }
}

public sealed class WandererProtocolNPC : GlobalNPC
{
    internal static bool Ionized(NPC npc) => WandererTargeting.Root(npc).HasBuff(ModContent.BuffType<WandererIonization>());
    internal static bool Conductive(NPC npc) => WandererTargeting.Root(npc).HasBuff(ModContent.BuffType<WandererConductivity>());

    public override void ModifyHitByItem(NPC npc, Player player, Item item, ref NPC.HitModifiers modifiers)
    {
        if (Conductive(npc) && item.DamageType.CountsAsClass(DamageClass.Magic)) modifiers.FinalDamage *= 1.12f;
    }

    public override void ModifyHitByProjectile(NPC npc, Projectile projectile, ref NPC.HitModifiers modifiers)
    {
        if (Conductive(npc) && (projectile.DamageType.CountsAsClass(DamageClass.Magic) ||
            projectile.GetGlobalProjectile<ArtsProjectileMarker>().IsArtsDamage)) modifiers.FinalDamage *= 1.12f;
        if (projectile.ModProjectile is WandererAttack && EndfieldCombat.Staggered(npc)) modifiers.FinalDamage *= 1.30f;
    }

    public override void PostDraw(NPC npc, SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
    {
        if (WandererTargeting.Root(npc) != npc) return;
        bool conductive = Conductive(npc);
        if (conductive || Ionized(npc)) WandererVisuals.DrawMark(npc, conductive, screenPos);
    }
}
