using System;
using ArknightsMod.Content.Projectiles.Caster.Goldenglow;
using ArknightsMod.Content.Projectiles.Caster.MechAccord;
using ArknightsMod.Players;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Items.Weapons.Caster;

internal enum UnitKind { Click, Rockrock, Goldenglow }

public abstract class MechAccordStaffBase : VerticalStaffBase
{
    internal abstract UnitKind Kind { get; }
    // World units keep the radius independent of the owner's display and zoom.
    internal const int ScanRadius = 225 * 16;
    internal int ManaInterval => Kind == UnitKind.Goldenglow ? GoldenglowLightningBalance.ManaInterval : 14;
    internal int UnitType => Kind switch
    {
        UnitKind.Click => ModContent.ProjectileType<ClickDrone>(),
        UnitKind.Goldenglow => ModContent.ProjectileType<GoldenglowBeacon>(),
        _ => ModContent.ProjectileType<MechAccordDrone>()
    };

    public override void SetDefaults()
    {
        Item.DamageType = DamageClass.Magic;
        Item.width = Item.height = 54;
        Item.useTime = Item.useAnimation = ManaInterval;
        Item.mana = Kind == UnitKind.Click ? 4 : GoldenglowLightningBalance.ManaPerPayment;
        Item.knockBack = Kind switch { UnitKind.Click => 2f, UnitKind.Rockrock => 3f, _ => 6f };
        Item.crit = 4;
        Item.noMelee = Item.noUseGraphic = Item.channel = true;
        Item.shoot = Kind == UnitKind.Goldenglow ? ModContent.ProjectileType<GoldenglowHeldStaff>()
            : ModContent.ProjectileType<MechAccordHeldStaff>();
        Item.shootSpeed = 1f;
        ApplyVerticalStaffPose();
    }

    public override void HoldItem(Player player)
    {
        base.HoldItem(player);
        if (player.whoAmI != Main.myPlayer || player.dead || player.noItems || player.CCed) return;
        var skills = player.GetModPlayer<WeaponPlayer>();
        var state = player.GetModPlayer<RockrockPlayer>();
        if (Kind == UnitKind.Rockrock && state.Recovery > 0)
        {
            Controller(player);
            return;
        }

        bool automatic = Kind == UnitKind.Goldenglow && skills.Skill == 1;
        bool pressed = ArknightsKeybinds.SkillActivateJustPressed(player);
        if (skills.SkillActive && Kind == UnitKind.Rockrock && skills.Skill == 1 && pressed &&
            !global::ArknightsMod.Content.OperatorSupport.OperatorWeaponRuntime.IsSurrogate(player))
        {
            skills.SkillActive = false;
            state.EndOverdrive();
        }
        else if ((pressed || automatic) && !skills.SkillActive && skills.CurrentSkill != null && skills.StockCount > 0)
        {
            skills.SkillActive = true;
            if (!skills.SkillActive) return;
            skills.SkillTimer = 0;
            skills.DelStockCount();
            SoundEngine.PlaySound(new SoundStyle("ArknightsMod/Sounds/SkillActive1")
                { Volume = .45f, MaxInstances = 2 }, player.Center);
        }
        // Idle unit and autonomous skills need a controller even with the mouse released.
        Controller(player);
    }

    private MechAccordHeldStaff Controller(Player player)
    {
        foreach (var p in Main.ActiveProjectiles)
            if (p.owner == player.whoAmI && p.type == Item.shoot && p.ai[1] == player.selectedItem &&
                p.ai[0] == (int)Kind && p.ModProjectile is MechAccordHeldStaff held) return held;

        int id = Projectile.NewProjectile(player.GetSource_ItemUse(Item), player.MountedCenter, Vector2.Zero,
            Item.shoot, 0, 0, player.whoAmI, (int)Kind, player.selectedItem);
        return id < Main.maxProjectiles ? Main.projectile[id].ModProjectile as MechAccordHeldStaff : null;
    }

    public override bool CanUseItem(Player player)
    {
        var skills = player.GetModPlayer<WeaponPlayer>();
        return !ArknightsKeybinds.SkillActivatePressed(player) &&
            !(Kind == UnitKind.Goldenglow && skills.SkillActive && skills.Skill == 2) &&
            !(Kind == UnitKind.Rockrock && player.GetModPlayer<RockrockPlayer>().Recovery > 0);
    }

    public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position,
        Vector2 velocity, int type, int damage, float knockback)
    {
        if (player.whoAmI == Main.myPlayer) Controller(player)?.BeginChannel();
        return false;
    }

    internal static int Rank(WeaponPlayer skills) => Math.Clamp(
        (skills.CurrentSkill?.ForceReplaceLevel ?? skills.CurrentSkill?.Level ?? 1) - 1, 0, 9);

    // Skill blackboards, indexed from level 1 to mastery 3. Percentages are additive.
    private static readonly int[] ClickPower = [20,25,30,35,40,45,50,60,70,80];
    private static readonly int[] ClickSync = [40,43,46,49,52,55,58,62,66,70];
    private static readonly int[] Chant = [30,35,40,45,50,55,60,70,80,90];
    private static readonly int[] Burden = [30,35,40,45,50,55,60,65,70,80];
    private static readonly int[] SparkSpeed = [20,23,26,29,32,35,38,42,46,50];
    private static readonly int[][] SparkPower = [
        [20,22,24,26,28,30,32,34,36,40],
        [20,24,28,32,36,40,45,50,55,60],
        [25,30,35,40,45,50,55,60,70,80]
    ];
    private static readonly float[] OverloadCap = [1.5f,1.5f,1.5f,1.6f,1.6f,1.6f,1.7f,1.8f,1.9f,2f];

    internal static float DroneCap(int mode, int rank) => mode == 4 ? OverloadCap[rank] : 1.1f;

    internal float Cycle(Player player, int mode, int rank)
    {
        int speed = Kind switch
        {
            UnitKind.Click => Math.Min(2, EliteStage) * 6,
            UnitKind.Rockrock when mode > 0 => mode == 1 ? Chant[rank] : Burden[rank],
            UnitKind.Goldenglow when mode == 1 => SparkSpeed[rank],
            _ => 0
        };
        // Compress 1.3 s to 0.5 s in Terraria while preserving the native release frame.
        return 30f / Math.Clamp(player.GetWeaponAttackSpeed(Item) * (1 + speed / 100f), .4f, 4f);
    }

    public override void ModifyWeaponDamage(Player player, ref StatModifier damage)
    {
        base.ModifyWeaponDamage(player, ref damage);
        var skills = player.GetModPlayer<WeaponPlayer>();
        if (player.HeldItem != Item) return;
        int r = Rank(skills);
        int bonus = Kind == UnitKind.Rockrock ? player.GetModPlayer<RockrockPlayer>().Bonus : 0;
        if (skills.SkillActive)
            bonus += Kind switch
            {
                UnitKind.Goldenglow when skills.Skill is >= 0 and < 3 => SparkPower[skills.Skill][r],
                UnitKind.Click => skills.Skill == 0 ? ClickPower[r] : ClickSync[r],
                UnitKind.Rockrock when RockrockPlayer.Overloaded(skills) => r < 3 ? 30 : r < 6 ? 40 : 50,
                _ => 0
            };
        damage *= 1f + bonus / 100f;
    }
}

public sealed class RockrockPlayer : ModPlayer
{
    private int deployed, overdrive;
    internal int Recovery { get; private set; }
    internal int RecoveryDuration { get; private set; }
    internal int Bonus { get; private set; }

    internal static bool Overloaded(WeaponPlayer skills) => skills.SkillActive && skills.Skill == 1 &&
        skills.CurrentSkill != null && skills.SkillTimer >=
        skills.CurrentSkill.CurrentLevelData.ActiveTime * 30f * WeaponPlayer.ActiveDurationMultiplier;

    internal void EndOverdrive()
    {
        if (overdrive > 0) RecoveryDuration = Recovery = overdrive;
        overdrive = 0;
    }

    public override void PostUpdate()
    {
        if (Recovery > 0) Recovery--;
        if (Player.HeldItem.ModItem is MechAccordStaffBase { Kind: UnitKind.Rockrock } staff)
        {
            deployed = Math.Min(3600, deployed + 1);
            Bonus = staff.EliteStage >= 2 ? 4 * (deployed / 900) :
                staff.EliteStage >= 1 ? 2 * Math.Min(3, deployed / 900) : 0;
            if (Overloaded(Player.GetModPlayer<WeaponPlayer>()))
            {
                overdrive++;
                return;
            }
        }
        else deployed = Bonus = 0;
        EndOverdrive();
    }
}
