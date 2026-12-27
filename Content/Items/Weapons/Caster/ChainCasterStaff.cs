using System;
using ArknightsMod.Content.Projectiles.Caster.Passenger;
using ArknightsMod.Players;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Items.Weapons.Caster;

internal enum ChainKind { Pudding, Leizi, Passenger }

public abstract class ChainCasterStaff : ExpansionWeaponBase
{
    internal abstract ChainKind Kind { get; }
    private bool keyConsumed;
    private static readonly int[] Chant = [15,20,25,30,35,40,45,55,65,75];
    private static readonly int[] Diffusion = [30,35,45,50,55,60,80,90,100,110];
    private static readonly int[] Power = [30,35,40,45,50,55,60,75,90,100];
    private static readonly int[] Thunder = [60,65,70,80,85,90,100,115,130,150];
    private static readonly int[] Focus = [10,10,10,15,15,15,20,25,30,30];
    internal static int Rank(WeaponPlayer wp) => Math.Clamp(
        (wp.CurrentSkill?.ForceReplaceLevel ?? wp.CurrentSkill?.Level ?? 1) - 1, 0, 9);

    public override void SetDefaults()
    {
        Item.damage = EliteDamage[0];
        Item.DamageType = DamageClass.Magic;
        Item.useTime = Item.useAnimation = Kind == ChainKind.Pudding ? 32 : 30;
        Item.useStyle = ItemUseStyleID.Shoot;
        Item.noMelee = Item.noUseGraphic = Item.autoReuse = true;
        Item.knockBack = 2f;
        Item.crit = 4;
        Item.shoot = ModContent.ProjectileType<PassengerChainDischarge>();
        Item.shootSpeed = 1f;
    }

    internal int Mode(WeaponPlayer wp)
    {
        if (wp.CurrentSkill?.Key.Item != Name) return 0;
        if (Kind == ChainKind.Passenger && wp.Skill == 0 && wp.StockCount > 0) return 1;
        return wp.SkillActive && wp.Skill is 0 or 1 ? wp.Skill + 1 : 0;
    }

    internal float Reach(int mode) => Kind == ChainKind.Passenger && mode == 2 ? 880f : 720f;
    public override float UseSpeedMultiplier(Player player)
    {
        var wp = player.GetModPlayer<WeaponPlayer>();
        int rank = Rank(wp);
        return (Kind, Mode(wp)) switch
        {
            (ChainKind.Pudding, 1) => 1 + Chant[rank] / 100f,
            // Focus subtracts seconds from the 2.3 s base interval.
            (ChainKind.Passenger, 2) => 2.3f / (2.3f - (.2f + .1f * (rank / 3))),
            _ => 1f
        };
    }

    public override void ModifyWeaponDamage(Player player, ref StatModifier damage)
    {
        base.ModifyWeaponDamage(player, ref damage);
        var wp = player.GetModPlayer<WeaponPlayer>();
        int rank = Rank(wp);
        int bonus = (Kind, Mode(wp)) switch
        {
            (ChainKind.Pudding, 2) => Diffusion[rank],
            (ChainKind.Leizi, 1) => Power[rank],
            (ChainKind.Leizi, 2) => Thunder[rank],
            (ChainKind.Passenger, 2) => Focus[rank],
            _ => 0
        };
        if (Kind == ChainKind.Pudding) bonus += EliteStage >= 2 ? 10 : EliteStage == 1 ? 8 : 0;
        if (Kind == ChainKind.Passenger && EliteStage >= 2 && player.HeldItem == Item &&
            !PassengerTargeting.HasNearbyEnemy(player, 4 * 64)) bonus += 8;
        // One directed cast replaces all three projectiles of the old volley.
        damage *= 3f * (1f + bonus / 100f);
    }

    public override void HoldItem(Player player)
    {
        base.HoldItem(player);
        if (!ArknightsKeybinds.SkillActivatePressed(player)) keyConsumed = false;
        else Activate(player);
    }

    private void Activate(Player player)
    {
        if (player.whoAmI != Main.myPlayer || keyConsumed || player.CCed || player.noItems || player.dead) return;
        keyConsumed = true;
        var wp = player.GetModPlayer<WeaponPlayer>();
        if (wp.CurrentSkill?.Key.Item != Name || wp.SkillActive || wp.StockCount < 1 ||
            Kind == ChainKind.Passenger && wp.Skill == 0) return;
        if (Kind == ChainKind.Passenger && wp.Skill == 2)
        {
            var target = PassengerTargeting.FindStormTarget(player, Main.MouseWorld);
            if (target == null) return;
            int id = Projectile.NewProjectile(player.GetSource_ItemUse(Item), target.Center, Vector2.Zero,
                ModContent.ProjectileType<PassengerThunderstorm>(), player.GetWeaponDamage(Item),
                Item.knockBack, player.whoAmI, Rank(wp));
            if (!Main.projectile.IndexInRange(id)) return;
            Main.projectile[id].CritChance = player.GetWeaponCrit(Item);
        }
        else
        {
            wp.SkillActive = true;
            if (!wp.SkillActive) return;
            wp.SkillTimer = 0;
        }
        wp.DelStockCount();
        SoundEngine.PlaySound(SoundID.Item122 with { Volume = .35f }, player.Center);
    }

    private NPC Target(Player player) => PassengerTargeting.FindInitialTarget(player, Main.MouseWorld,
        Reach(Mode(player.GetModPlayer<WeaponPlayer>())));

    public override bool CanUseItem(Player player)
    {
        if (ArknightsKeybinds.SkillActivatePressed(player))
        {
            Activate(player);
            return false;
        }
        return player.whoAmI != Main.myPlayer || Target(player) != null;
    }

    public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position,
        Vector2 velocity, int type, int damage, float knockback)
    {
        if (player.whoAmI != Main.myPlayer || Target(player) is not NPC target) return false;
        var wp = player.GetModPlayer<WeaponPlayer>();
        int mode = Mode(wp);
        if (Kind == ChainKind.Passenger && mode == 1)
        {
            int rank = Rank(wp);
            damage = (int)MathF.Round(damage * (rank == 9 ? 2.5f : 1.5f + rank * .1f));
            wp.DelStockCount();
        }
        Vector2 aim = player.DirectionTo(target.Center);
        var tip = player.MountedCenter + aim * 40;
        PassengerChainDischarge.Start(player, source, this, mode, tip, target, damage, knockback);
        return false;
    }
}
