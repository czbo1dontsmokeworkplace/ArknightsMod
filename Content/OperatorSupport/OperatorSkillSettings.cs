using System;
using System.Collections.Generic;
using ArknightsMod.Content.Items.Weapons;
using ArknightsMod.Content.Items.Weapons.Charged;
using ArknightsMod.Content.Items.Weapons.Sniper.Rosmontis;
using ArknightsMod.Content.Items.Weapons.Sniper.Typhon;
using ArknightsMod.Content.Items.Weapons.Supporter.Tragodia;
using ArknightsMod.Content.Items.Weapons.Guard.Oblivionis;
using ArknightsMod.Content.Items.Weapons.Sniper.Wisadel;
using ArknightsMod.Systems.Gameplay.Skill;
using Terraria;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace ArknightsMod.Content.OperatorSupport;

public enum OperatorAttackInput { Left, Right }

/// <summary>Character-owned skill choices. Zero delegates selection to the operator AI.</summary>
public sealed class OperatorSkillSettings : ModPlayer
{
    public const int MaxSkillOptions = 5;
    private readonly Dictionary<int, int> choices = new();
    private readonly HashSet<int> rightAttack = new();

    // This is an explicit list of independent native combat actions. AltFunctionUse alone
    // also advertises deployables, modes and utility. Defender guard and Vanguard tactics are separate.
    public static bool HasAttackInput(int id) => OperatorCatalog.TryGet(id, out var profile) &&
        !profile.Defender && SupportsAttackInput(ItemLoader.GetItem(profile.WeaponType));

    internal static bool SupportsAttackInput(ModItem weapon) =>
        weapon is AmbrielRifle or AndreanaRifle or FirewatchRifle or FartoothRifle or TyphonBow
            or RosmontisSwordShield or Tragodia;

    internal static int AlternateSkill(ModItem weapon) => weapon switch
    {
        RosmontisSwordShield => 3,
        Tragodia => 2,
        _ => 0
    };

    public static int AlternateSkill(int id) => OperatorCatalog.TryGet(id, out var profile)
        ? AlternateSkill(ItemLoader.GetItem(profile.WeaponType)) : 0;

    public static OperatorAttackInput AttackInput(Player owner, int id) =>
        owner != null && HasAttackInput(id) && owner.TryGetModPlayer<OperatorSkillSettings>(out var settings)
            && settings.rightAttack.Contains(id) ? OperatorAttackInput.Right : OperatorAttackInput.Left;

    public static bool SetAttackInput(Player owner, int id, OperatorAttackInput input)
    {
        if (input is not (OperatorAttackInput.Left or OperatorAttackInput.Right) || !HasAttackInput(id)
            || owner == null || !owner.TryGetModPlayer<OperatorSkillSettings>(out var settings)) return false;
        if (input == OperatorAttackInput.Right) settings.rightAttack.Add(id);
        else settings.rightAttack.Remove(id);
        return true;
    }

    public static int Preference(Player owner, int id)
    {
        if (owner == null || !owner.TryGetModPlayer<OperatorSkillSettings>(out var settings) ||
            !settings.choices.TryGetValue(id, out int choice))
            return 0;
        return IsValid(id, choice) ? choice : 0;
    }

    public static bool SetPreference(Player owner, int id, int preference)
    {
        if (owner == null || !owner.TryGetModPlayer<OperatorSkillSettings>(out var settings) ||
            !IsValid(id, preference))
            return false;
        if (preference == 0) settings.choices.Remove(id);
        else settings.choices[id] = preference;
        return true;
    }

    public static SkillData NativeSkill(int id, int skill)
    {
        if (skill < 1 || skill > 3 || !OperatorCatalog.TryGet(id, out var profile) ||
            ItemLoader.GetItem(profile.WeaponType) is not UpgradeWeaponBase weapon)
            return null;
        return weapon.GetSkillData(skill - 1);
    }

    public static int AvailableMask(int id)
    {
        if (LegacyWeapon<OblivionisSword>(id)) return 0b11111;
        if (LegacyWeapon<WisadelCannon>(id)) return 0b11;
        int mask = 0;
        for (int skill = 1; skill <= 3; skill++)
            if (NativeSkill(id, skill) != null)
                mask |= 1 << (skill - 1);
        return mask;
    }

    public static string SkillName(int id, int skill)
    {
        if (skill is >= 1 and <= MaxSkillOptions && LegacyWeapon<OblivionisSword>(id))
            return Language.GetTextValue("Mods.ArknightsMod.OperatorLegacySkills.Oblivionis" + skill);
        if (skill is 1 or 2 && LegacyWeapon<WisadelCannon>(id))
            return Language.GetTextValue("Mods.ArknightsMod.OperatorLegacySkills.Wisadel" + skill);
        return NativeSkill(id, skill)?.Label?.Value ??
            Language.GetTextValue("Mods.ArknightsMod.OperatorSkills.FallbackName", skill);
    }

    private static bool LegacyWeapon<T>(int id) where T : ModItem =>
        OperatorCatalog.TryGet(id, out var profile) && ItemLoader.GetItem(profile.WeaponType) is T;

    private static bool IsValid(int id, int preference) =>
        OperatorCatalog.TryGet(id, out _) && preference >= 0 && preference <= MaxSkillOptions &&
        (preference == 0 || (AvailableMask(id) & (1 << (preference - 1))) != 0);

    public override void SaveData(TagCompound tag)
    {
        if (rightAttack.Count > 0) tag["operatorRightAttack"] = new List<int>(rightAttack);
        if (choices.Count == 0) return;
        var saved = new List<TagCompound>(choices.Count);
        foreach (var (id, choice) in choices)
            saved.Add(new TagCompound { ["id"] = id, ["skill"] = choice });
        tag["operatorSkillChoices"] = saved;
    }

    public override void LoadData(TagCompound tag)
    {
        choices.Clear();
        rightAttack.Clear();
        foreach (int id in tag.GetList<int>("operatorRightAttack"))
            if (id > 0) rightAttack.Add(id);
        foreach (var entry in tag.GetList<TagCompound>("operatorSkillChoices"))
        {
            int id = entry.GetInt("id"), skill = entry.GetInt("skill");
            if (id > 0 && skill >= 1 && skill <= MaxSkillOptions) choices[id] = skill;
        }
    }
}

