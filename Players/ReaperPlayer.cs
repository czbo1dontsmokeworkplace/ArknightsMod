using System;
using ArknightsMod.Content;
using ArknightsMod.Content.Items.Weapons.Guard.Reaper;
using ArknightsMod.Content.Projectiles.Guard.Reaper;
using ArknightsMod.Systems.Gameplay.Skill;
using Microsoft.Xna.Framework;
using ArknightsMod.Content.OperatorSupport;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Players;

public sealed class ReaperPlayer : ModPlayer, IActiveSkillTimeReset
{
    private int remaining, duration, slot, activeLevel, healCooldown;
    private Item activeItem;
    private bool keyWasDown, attackCharged;
    private int healMultiplier = 1;

    private bool Holding => !Player.dead && Player.HeldItem.ModItem is ReaperWeapon;
    internal bool Active => Holding && remaining > 0 && activeItem == Player.HeldItem && slot == Player.selectedItem
        && Player.GetModPlayer<WeaponPlayer>().Skill == 1;
    private bool IsHumus => Player.HeldItem.ModItem is HumusScythe;

    internal float AttackSpeed => Active && !IsHumus ? AtLevel(1.5f, 2, activeLevel) : 1;

    internal float DamageMultiplier {
        get {
            if (!Active)
                return 1;
            if (!IsHumus)
                return AtLevel(1.1f, 1.5f, activeLevel);

            float ratio = Player.statLife / (float)Player.statLifeMax2;
            float bonus = AtLevel(.21f, .5f, activeLevel);
            return 1 + bonus * (ratio > .8f ? 2 : ratio > .5f ? 1 : 0);
        }
    }

    private static int SkillLevel(SkillData skill) => Math.Clamp(skill?.ForceReplaceLevel ?? skill?.Level ?? 1, 1, 10);

    private static float AtLevel(float first, float last, int level) =>
        MathHelper.Lerp(first, last, (level - 1) / 9f);

    internal float BeginAttack()
    {
        attackCharged = false;
        healMultiplier = 1;
        var shared = Player.GetModPlayer<WeaponPlayer>();
        if (shared.Skill != 0 || shared.StockCount <= 0 || shared.SkillActive)
            return 1;

        shared.DelStockCount();
        healMultiplier = IsHumus ? 2 : 1;
        int level = SkillLevel(shared.CurrentSkill);
        return IsHumus ? AtLevel(1.6f, 2.6f, level) : AtLevel(1.3f, 1.65f, level);
    }

    internal void ModifyCut(NPC target, ref NPC.HitModifiers modifiers)
    {
        if (Active && target.life < target.lifeMax / 2)
            modifiers.FinalDamage *= 1.3f;
    }

    internal void OnCut(NPC target, int damage)
    {
        if (Player.whoAmI != Main.myPlayer || !Holding || damage <= 0 || target.friendly
            || target.lifeMax <= 5 || target.type == NPCID.TargetDummy)
            return;

        if (!attackCharged) {
            attackCharged = true;
            var shared = Player.GetModPlayer<WeaponPlayer>();
            if (shared.CurrentSkill?.ChargeType == SkillChargeType.Attack)
                shared.OffensiveRecovery();
        }

        Player patient = OperatorMedicalSupport.SelfRecipient(Player);
        if (healCooldown > 0 || patient.statLife >= patient.statLifeMax2 || patient.moonLeech)
            return;

        int heal = Math.Clamp((int)(damage * .025f), 1, IsHumus ? 2 : 3) * healMultiplier;
        Player.Heal(Math.Min(patient.statLifeMax2 - patient.statLife, heal));
        healCooldown = 12;
    }

    internal bool TryActivate()
    {
        if (!Holding || Player.whoAmI != Main.myPlayer || Player.noItems || Player.CCed || keyWasDown || Active)
            return false;

        var shared = Player.GetModPlayer<WeaponPlayer>();
        if (shared.Skill != 1 || shared.CurrentSkill == null || shared.StockCount <= 0 || shared.SkillActive)
            return false;

        activeItem = Player.HeldItem;
        slot = Player.selectedItem;
        activeLevel = SkillLevel(shared.CurrentSkill);
        duration = remaining = Math.Max(1, (int)(shared.CurrentSkill.CurrentLevelData.ActiveTime * 60 * WeaponPlayer.ActiveDurationMultiplier));
        shared.DelStockCount();
        shared.SkillActive = true;
        shared.SkillTimer = 0;
        keyWasDown = true;
        ReaperSwing.Transition(Player, ScytheMove.Raise);
        return true;
    }

    public void ResetActiveSkillTime() {
        if (Active)
            remaining = duration;
    }

    public override void PostUpdate()
    {
        if (Player.whoAmI != Main.myPlayer)
            return;

        if (healCooldown > 0)
            healCooldown--;

        if (activeItem != null) {
            if (!Active || Player.noItems || Player.CCed)
                EndSkill();
            else if (!Systems.Gameplay.MujicaFeverSystem.PauseSkill(Player) && --remaining <= 0)
                EndSkill();
            else
                Player.GetModPlayer<WeaponPlayer>().SkillTimer = duration - remaining;
        }

        bool keyDown = ArknightsKeybinds.SkillActivatePressed(Player);
        if (keyDown && !keyWasDown)
            TryActivate();
        keyWasDown = keyDown;
    }

    private void EndSkill()
    {
        if (Holding && remaining <= 0 && activeItem == Player.HeldItem && slot == Player.selectedItem)
            ReaperSwing.Transition(Player, ScytheMove.Lower);
        if (activeItem == Player.HeldItem && Player.GetModPlayer<WeaponPlayer>().Skill == 1) {
            var shared = Player.GetModPlayer<WeaponPlayer>();
            shared.SkillActive = false;
            shared.SkillTimer = 0;
        }
        activeItem = null;
        remaining = duration = 0;
    }

    public override void UpdateDead()
    {
        EndSkill();
        healCooldown = 0;
        keyWasDown = attackCharged = false;
        healMultiplier = 1;
    }
}
