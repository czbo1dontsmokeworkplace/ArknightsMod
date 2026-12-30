using System;
using ArknightsMod.Content.OperatorSupport;
using ArknightsMod.Content.Projectiles.Sniper.Crossbows;
using ArknightsMod.Content.Projectiles.Sniper.Pozemka;
using ArknightsMod.Players;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Items.Weapons.Sniper;

public abstract class CrossbowWeaponBase : UpgradeWeaponBase
{
    public abstract CrossbowKind Kind { get; }
    internal CrossbowCadence Cadence = new();
    internal int SkillShots;
    internal int ForcedShots;
    private bool consumingShot;
    private bool skillKeyWasDown;

    public override ModItem Clone(Item newEntity)
    {
        var clone = (CrossbowWeaponBase)base.Clone(newEntity);
        clone.Cadence = new CrossbowCadence();
        clone.ForcedShots = clone.SkillShots = 0;
        clone.consumingShot = clone.skillKeyWasDown = false;
        return clone;
    }

    protected void SetCrossbowDefaults()
    {
        Item.useStyle = ItemUseStyleID.Shoot;
        Item.noMelee = Item.noUseGraphic = Item.channel = Item.autoReuse = true;
        Item.useAmmo = AmmoID.Arrow;
        // PickAmmo must see a wooden arrow here. The hand projectile is spawned explicitly.
        Item.shoot = ProjectileID.WoodenArrowFriendly;
        Item.useTime = Item.useAnimation = Kind == CrossbowKind.Schwarz ? 45 : 10;
        Item.reuseDelay = 0;
        Item.consumeAmmoOnLastShotOnly = false;
        Item.UseSound = null;
    }

    // Creating a holdout does not fire or spend an arrow. Each actual shot calls PickAmmo once.
    public override bool CanConsumeAmmo(Item ammo, Player player) => consumingShot;
    public override bool AltFunctionUse(Player player) => true;
    internal bool ContractBolt(Player player) => Kind == CrossbowKind.Provence &&
        global::ArknightsMod.Content.Contracts.ContractRun.Active &&
        global::ArknightsMod.Content.Contracts.ContractRun.Owner == player.whoAmI;

    internal bool CanLoad(Player player) => ContractBolt(player) || player.HasAmmo(Item);

    public override bool NeedsAmmo(Player player) => !ContractBolt(player) && !(Kind == CrossbowKind.Pozemka && player.altFunctionUse == 2);

    public override void HoldItem(Player player)
    {
        base.HoldItem(player);
        if (player.whoAmI != Main.myPlayer) return;
        bool pressed = ArknightsKeybinds.SkillActivatePressed(player);
        if (pressed && !skillKeyWasDown) TryActivateSkill(player);
        skillKeyWasDown = pressed;
        var skills = player.GetModPlayer<WeaponPlayer>();
        if (Kind == CrossbowKind.Pozemka) skills.SummonMode = false;
        if (!skills.SkillActive) SkillShots = 0;
        if (Kind == CrossbowKind.KroosAlter && skills.Skill == 0 && skills.SkillActive)
            player.aggro -= 1250;
        if (ForcedShots > 0 && player.ownedProjectileCounts[ModContent.ProjectileType<CrossbowHoldout>()] == 0)
            SpawnHoldout(player, player.GetSource_ItemUse(Item));
    }

    public override bool CanUseItem(Player player)
    {
        if (Kind == CrossbowKind.Pozemka && player.altFunctionUse == 2)
            return base.CanUseItem(player);
        if (ArknightsKeybinds.SkillActivatePressed(player))
            return false; // HoldItem handles activation even while channeling.
        return player.ownedProjectileCounts[ModContent.ProjectileType<CrossbowHoldout>()] == 0
            && base.CanUseItem(player);
    }

    public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position,
        Vector2 velocity, int type, int damage, float knockback)
    {
        if (player.whoAmI != Main.myPlayer) return false;
        var skills = player.GetModPlayer<WeaponPlayer>();
        if (Kind == CrossbowKind.Pozemka && player.altFunctionUse == 2)
        {
            // Deployment remains a separate action; the typewriter is not a hand projectile.
            foreach (Projectile p in Main.ActiveProjectiles)
                if (p.owner == player.whoAmI && p.type == ModContent.ProjectileType<PozemkaCrossbow_Sentry>()) p.Kill();
            Projectile.NewProjectile(source, Main.MouseWorld, Vector2.Zero,
                ModContent.ProjectileType<PozemkaCrossbow_Sentry>(), damage, knockback, player.whoAmI);
            skills.SummonMode = false;
            player.UpdateMaxTurrets();
            return false;
        }
        SpawnHoldout(player, source);
        return false;
    }

    private void SpawnHoldout(Player player, IEntitySource source)
    {
        if (player.dead || player.noItems || player.CCed || !CanLoad(player)) { ForcedShots = 0; return; }
        Vector2 aim = (Main.MouseWorld - player.MountedCenter).SafeNormalize(Vector2.UnitX * player.direction);
        int index = Projectile.NewProjectile(source, player.MountedCenter, aim,
            ModContent.ProjectileType<CrossbowHoldout>(), 0, 0f, player.whoAmI, (int)Kind, Item.type);
        if (Main.projectile.IndexInRange(index) && Main.projectile[index].ModProjectile is CrossbowHoldout holdout)
            holdout.Secondary = player.altFunctionUse == 2;
    }

    private void TryActivateSkill(Player player)
    {
        var skills = player.GetModPlayer<WeaponPlayer>();
        if (Kind == CrossbowKind.Kroos || (Kind != CrossbowKind.KroosAlter && skills.Skill == 0)
            || skills.SkillActive || skills.StockCount <= 0 || skills.SummonMode) return;
        if (Kind == CrossbowKind.Pozemka && skills.Skill == 1 && !player.HasAmmo(Item)) return;
        Activate(skills, automatic: false);
        if (Kind == CrossbowKind.Pozemka && skills.Skill == 1) ForcedShots = 5;
        if (ForcedShots > 0) Cadence.BeginForcedBurst(Main.GameUpdateCount);
    }

    private static void Activate(WeaponPlayer skills, bool automatic)
    {
        skills.SkillActive = true;
        skills.SkillTimer = 0;
        skills.DelStockCount();
        SkillActivationSound.Play(skills.Player, new SoundStyle("ArknightsMod/Sounds/SkillActive1")
            { Volume = .4f, MaxInstances = 3 }, automatic);
    }

    internal bool Fire(Player player, Vector2 muzzle, Vector2 direction)
    {
        if (player.whoAmI != Main.myPlayer || !CanLoad(player)) return false;
        var skills = player.GetModPlayer<WeaponPlayer>();
        int type, damage, ammo;
        float speed, knockback;
        bool fixedPattern = Kind == CrossbowKind.Schwarz || Kind >= CrossbowKind.Melanite;
        bool signatureSkill = fixedPattern && (skills.SkillActive || ForcedShots > 0 ||
            skills.Skill == 0 && skills.StockCount > 0);
        Item previousAmmo = signatureSkill ? OperatorAmmoLoadout.PreferSignatureArrow(player) : null;
        consumingShot = true;
        bool picked;
        try { picked = player.PickAmmo(Item, out type, out speed, out damage, out knockback, out ammo); }
        finally
        {
            consumingShot = false;
            if (previousAmmo != null) player.inventory[54] = previousAmmo;
        }
        if (!picked)
        {
            if (!ContractBolt(player)) return false;
            // Scenario inventories can be empty. Only this contract owner gets a standard bolt.
            type = ProjectileID.WoodenArrowFriendly;
            ammo = ItemID.None;
            damage = player.GetWeaponDamage(Item);
            speed = Item.shootSpeed;
            knockback = player.GetWeaponKnockback(Item);
        }
        if (skills.Skill == 0 && Kind != CrossbowKind.KroosAlter && !skills.SkillActive
            && ForcedShots == 0 && skills.StockCount > 0)
        {
            Activate(skills, automatic: true);
            if (Kind == CrossbowKind.Kroos) ForcedShots = 2;
        }
        speed *= 1.35f;

        int skill = skills.SkillActive ? skills.Skill + 1 : 0;
        if (ForcedShots > 0) skill = Kind == CrossbowKind.Kroos ? 1 : 2;
        bool kroosSkillShot = Kind == CrossbowKind.Kroos && ForcedShots > 0;
        float multiplier = Kind == CrossbowKind.Kroos ? .8f : 1f;
        if (Kind == CrossbowKind.Kroos && skill == 1) multiplier *= 1.4f;
        if (Kind == CrossbowKind.KroosAlter && skill == 1) multiplier *= 1.4f;
        if (Kind == CrossbowKind.Schwarz)
            multiplier *= skill switch {
                1 => 2.2f * (Main.rand.NextFloat() < .8f ? 1.6f : 1f),
                2 => 2.3f * (Main.rand.NextBool() ? 1.6f : 1f),
                3 => 2.8f * 1.6f, _ => 1f };
        if (Kind == CrossbowKind.Pozemka && skill == 1) multiplier *= 1.6f;
        if (Kind == CrossbowKind.Pozemka && skill == 2) multiplier *= 2.3f;
        multiplier *= CrossbowBranchSkills.DamageMultiplier(Kind, skill);

        // 黑及新增分支统一转换；已有克洛丝/寒芒克洛丝/鸿雪保留木箭转换规则。
        bool converted = ContractBolt(player) || !OperatorAmmoLoadout.UseSelectedArrow(player, ammo) &&
            (fixedPattern || type == ProjectileID.WoodenArrowFriendly);
        if (converted) type = ModContent.ProjectileType<CrossbowBolt>();
        var shot = Projectile.NewProjectileDirect(player.GetSource_ItemUse_WithPotentialAmmo(Item, ammo),
            muzzle, direction * speed, type, Math.Max(1, (int)(damage * multiplier)), knockback,
            player.whoAmI, converted ? (int)Kind : 0f, converted ? skill : 0f);
        shot.CritChance = player.GetWeaponCrit(Item);
        var data = shot.GetGlobalProjectile<CrossbowShotData>();
        data.Kind = (int)Kind;
        data.Skill = skill;
        shot.netUpdate = true;
        CrossbowBranchSkills.ExtraShots(player, Item, shot, muzzle, direction, speed, Kind, skill);

        float interval = 1f;
        if (Kind == CrossbowKind.KroosAlter && skill != 0)
            interval = skill == 2 && SkillShots >= 32 ? .25f : .5f;
        if (Kind == CrossbowKind.Pozemka && ForcedShots > 0) interval = 7f / 18f;
        if (Kind == CrossbowKind.Pozemka && skill == 3) interval = 2f / 3f;
        if (Kind == CrossbowKind.GreyThroat && skill == 2) interval = .65f;
        float attackSpeed = player.GetTotalAttackSpeed(DamageClass.Ranged);
        if (kroosSkillShot)
            Cadence.FiredKroosSkill(Main.GameUpdateCount, attackSpeed, ForcedShots == 1);
        else
            Cadence.Fired(Main.GameUpdateCount, Kind, attackSpeed, interval);
        if (Kind == CrossbowKind.KroosAlter && skill == 2) SkillShots++;
        if (ForcedShots > 0)
        {
            ForcedShots--;
            if (kroosSkillShot && ForcedShots == 0) skills.SkillActive = false;
        }
        if (skills.Skill == 0 && skill == 0 && !skills.SkillActive) skills.OffensiveRecovery();
        if (skill == 1 && Kind is CrossbowKind.Melanite or CrossbowKind.GreyThroat or CrossbowKind.BluePoison)
            skills.SkillActive = false;
        CrossbowVisuals.SpawnPulse(shot.GetSource_FromThis(), muzzle, direction, Kind, true);
        return true;
    }

}
