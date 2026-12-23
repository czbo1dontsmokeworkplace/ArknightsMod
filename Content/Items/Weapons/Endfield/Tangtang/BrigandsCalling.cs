using System;
using System.Collections.Generic;
using ArknightsMod.Content.Items.Weapons.Endfield.Perlica;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Items.Weapons.Endfield.Tangtang;

public sealed class BrigandsCalling : ModItem
{
    private const string TextKey = "Mods.ArknightsMod.BrigandsCalling.";

    public override void SetStaticDefaults() => ItemID.Sets.ItemsThatAllowRepeatedRightClick[Type] = true;

    public override void SetDefaults()
    {
        Item.width = 56;
        Item.height = 28;
        Item.damage = 11;
        Item.knockBack = 2.7f;
        Item.DamageType = DamageClass.Ranged;
        Item.useStyle = ItemUseStyleID.Shoot;
        Item.useTime = Item.useAnimation = 16;
        Item.autoReuse = true;
        Item.noMelee = true;
        Item.rare = ItemRarityID.Orange;
        Item.value = Item.sellPrice(gold: 1);
        Item.useAmmo = AmmoID.Bullet;
        Item.shoot = ModContent.ProjectileType<BrigandRound>();
        Item.shootSpeed = 16f;
        Item.noUseGraphic = true;
    }

    public override void HoldItem(Player player)
    {
        if (player.whoAmI == Main.myPlayer && !player.dead)
            player.GetModPlayer<BrigandPlayer>().EnsurePistols(Item);
    }

    public override bool AltFunctionUse(Player player) => true;

    public override bool CanUseItem(Player player)
    {
        if (player.whoAmI != Main.myPlayer) return true;
        if (EndfieldCombat.UltimateClick(player)) return false;
        return player.altFunctionUse != 2 || (player.GetModPlayer<BrigandPlayer>().SkillCooldown == 0
            && EndfieldCombat.SP(player) >= 100 && !global::ArknightsMod.Players.NecrosisPlayer.BlocksSkill(player));
    }

    public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position,
        Vector2 velocity, int type, int damage, float knockback)
    {
        if (player.whoAmI != Main.myPlayer || EndfieldCombat.UltimateClick(player)) return false;
        var state = player.GetModPlayer<BrigandPlayer>();
        bool skill = player.altFunctionUse == 2;
        if (skill && (state.SkillCooldown > 0 || !EndfieldCombat.Spend(player))) return false;

        Vector2 origin = player.MountedCenter;
        Vector2 aim = Main.MouseWorld - origin;
        Vector2 direction = aim.SafeNormalize(Vector2.UnitX * player.direction);
        Vector2 muzzle = WandererTargeting.ClampPoint(origin, origin + direction * 47, 47);
        int beat = skill ? BrigandRound.Breaker : state.Beat;
        int amount = Math.Max(1, (int)MathF.Round(damage * (beat switch {
            1 => 1.1f, 2 => 1.3f, 3 => 1.45f, 4 => 2.15f, BrigandRound.Breaker => 1.7f, _ => 1f
        })));
        float speed = Math.Clamp(velocity.Length(), 16f, 32f) * .5f;
        float reach = Math.Clamp(aim.Length() - Vector2.Distance(origin, muzzle), 16, 262);
        int id = Projectile.NewProjectile(source, muzzle, direction * speed, ModContent.ProjectileType<BrigandRound>(),
            amount, knockback, player.whoAmI, beat, reach);
        if (!Main.projectile.IndexInRange(id))
        {
            if (skill) EndfieldCombat.Recover(player, 100);
            return false;
        }
        if (skill)
        {
            state.SkillCooldown = 66;
            BrigandVortex.Release(Main.projectile[id]);
        }
        else state.Advance();
        state.Recoil(Item, direction, beat);
        return false;
    }

    public override void ModifyTooltips(List<TooltipLine> tooltips)
    {
        if (Main.dedServ) return;
        string key = ArknightsKeybinds.SkillActivateKeyDisplay;
        tooltips.Add(new TooltipLine(Mod, "Ultimate", string.IsNullOrWhiteSpace(key)
            ? Language.GetTextValue(TextKey + "Mouse")
            : Language.GetTextValue(TextKey + "Ultimate", key)) { OverrideColor = BrigandVisuals.Jade });
    }

    public override void AddRecipes() => EndfieldRecipes.Register(this);
}

public sealed class BrigandPlayer : ModPlayer
{
    private int front = -1, rear = -1;
    private bool rearNext;

    internal void EnsurePistols(Item item)
    {
        front = Ensure(front, 0, item);
        rear = Ensure(rear, 1, item);
    }

    private int Ensure(int slot, int side, Item item)
    {
        if (Main.projectile.IndexInRange(slot) && Main.projectile[slot] is { active: true } p &&
            p.owner == Player.whoAmI && p.ModProjectile is BrigandPistol && p.ai[0] == side) return slot;
        return Projectile.NewProjectile(Player.GetSource_ItemUse(item), Player.MountedCenter,
            Vector2.UnitX * Player.direction, ModContent.ProjectileType<BrigandPistol>(), 0, 0, Player.whoAmI, side);
    }

    internal void Recoil(Item item, Vector2 axis, int beat)
    {
        EnsurePistols(item);
        int slot = rearNext ? rear : front;
        if (Main.projectile.IndexInRange(slot))
        {
            Projectile p = Main.projectile[slot];
            p.velocity = axis;
            p.ai[1] = (int)p.ai[1] % 255 + 1;
            p.ai[2] = beat;
            p.netUpdate = true;
        }
        rearNext = !rearNext;
    }

    internal const int MaxCharge = 100;
    private const int FloodInterval = 720;
    internal readonly EndfieldComboWindow Combo = new();
    internal int Charge { get; private set; }
    internal int Beat { get; private set; }
    internal int SkillCooldown, FloodCooldown;
    private int beatGrace;
    internal EndfieldGauge.Ultimate Meter => new(Charge, MaxCharge, FloodCooldown,
        Math.Max(0, FloodCooldown - (FloodInterval - BrigandFlood.Duration)), BrigandFlood.Duration);

    internal void Gain(int amount)
    {
        if (Player.dead || Charge >= MaxCharge || Meter.Remaining > 0) return;
        Charge = Math.Min(MaxCharge, Charge + amount);
    }

    internal void Advance()
    {
        Beat = (Beat + 1) % 5;
        beatGrace = 90;
        Combo.Attack(Player);
    }

    public override void PostUpdate()
    {
        if (Player.whoAmI != Main.myPlayer) return;
        if (SkillCooldown > 0) SkillCooldown--;
        if (FloodCooldown > 0) FloodCooldown--;
        if (beatGrace > 0 && --beatGrace == 0) Beat = 0;
        if (Player.HeldItem.ModItem is not BrigandsCalling)
        {
            rearNext = false;
            Combo.InterruptBuild();
            Beat = beatGrace = 0;
            return;
        }
        if (!Meter.Ready || Player.dead || Player.mouseInterface || Main.playerInventory || Main.mapFullscreen ||
            Player.talkNPC >= 0 || Player.noItems || Player.CCed || global::ArknightsMod.Players.NecrosisPlayer.BlocksSkill(Player) ||
            !(EndfieldCombat.UltimateClick(Player) || ArknightsKeybinds.SkillActivateJustPressed(Player))) return;

        Vector2 at = WandererTargeting.ClampPoint(Player.MountedCenter, Main.MouseWorld, 860);
        Item item = Player.HeldItem;
        int id = Projectile.NewProjectile(Player.GetSource_ItemUse(item), at, Vector2.Zero,
            ModContent.ProjectileType<BrigandFlood>(), Player.GetWeaponDamage(item) * 13, 6, Player.whoAmI);
        if (!Main.projectile.IndexInRange(id)) return;
        Charge = 0;
        FloodCooldown = FloodInterval;
    }

    public override void UpdateDead()
    {
        Charge = Beat = SkillCooldown = FloodCooldown = beatGrace = 0;
        Combo.Reset();
    }
}
