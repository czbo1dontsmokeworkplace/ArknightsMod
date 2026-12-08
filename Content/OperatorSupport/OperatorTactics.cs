using System;
using System.Collections.Generic;
using ArknightsMod.Content.Items.Weapons.Caster;
using ArknightsMod.Content.Items.Weapons.Caster.Ebenholz;
using ArknightsMod.Content.Items.Weapons.Caster.Harmonie;
using ArknightsMod.Content.Items.Weapons.Caster.Indigo;
using ArknightsMod.Content.Items.Weapons.Phalanx;
using ArknightsMod.Content.Items.Weapons.Vanguard;
using ArknightsMod.Content.Projectiles.Vanguard.Spears;
using ArknightsMod.Players;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace ArknightsMod.Content.OperatorSupport;

public enum OperatorTactic
{
    Default, FullCharge, DashPriority, Defensive = 5, PhalanxAuto, DefenderAttack
}

/// <summary>Independent character-owned tactics; always derived from the registered signature weapon.</summary>
public sealed class OperatorTactics : ModPlayer
{
    private static readonly IReadOnlyList<OperatorTactic> Mystic = Array.AsReadOnly(
        new[] { OperatorTactic.Default, OperatorTactic.FullCharge });
    private static readonly IReadOnlyList<OperatorTactic> Charger = Array.AsReadOnly(
        new[] { OperatorTactic.Default, OperatorTactic.DashPriority });
    private static readonly IReadOnlyList<OperatorTactic> Defender = Array.AsReadOnly(
        new[] { OperatorTactic.Defensive, OperatorTactic.DefenderAttack });
    internal static bool IsDefender(int id) => OperatorCatalog.TryGet(id, out var profile) && profile.Defender;
    private readonly Dictionary<int, OperatorTactic> choices = new();

    public static IReadOnlyList<OperatorTactic> Options(int id) =>
        OperatorCatalog.TryGet(id, out var profile) ? (profile.Defender ? Defender : Options(ItemLoader.GetItem(profile.WeaponType))) : [];

    internal static IReadOnlyList<OperatorTactic> Options(ModItem weapon) => weapon switch
    {
        IndigoStaff or HarmonieStaff or EbenholzStaff => Mystic,
        VanguardSpearWeapon => Charger, // This base guarantees a real alt-use lance charge.
        _ => Array.Empty<OperatorTactic>()
    };

    public static OperatorTactic Preference(Player owner, int id)
    {
        if (!OperatorCatalog.TryGet(id, out var profile)) return OperatorTactic.Default;
        if (ItemLoader.GetItem(profile.WeaponType) is PhalanxStaff) return OperatorTactic.PhalanxAuto;
        if (owner != null && owner.TryGetModPlayer<OperatorTactics>(out var settings) &&
            settings.choices.TryGetValue(id, out var choice) && IsValid(id, choice))
            return choice;
        return profile.Defender ? OperatorTactic.Defensive : OperatorTactic.Default;
    }

    public static bool SetPreference(Player owner, int id, OperatorTactic choice)
    {
        if (owner == null || !owner.TryGetModPlayer<OperatorTactics>(out var settings) || !IsValid(id, choice))
            return false;
        if (choice is OperatorTactic.Default or OperatorTactic.Defensive) settings.choices.Remove(id);
        else settings.choices[id] = choice;
        return true;
    }

    private static bool IsValid(int id, OperatorTactic choice)
    {
        foreach (var option in Options(id))
            if (option == choice) return true;
        return false;
    }

    public static string Label(OperatorTactic tactic) =>
        Language.GetTextValue("Mods.ArknightsMod.OperatorTactics." + tactic);

    internal static bool CanRelease(Player fighter, ModItem staff, OperatorTactic tactic) => tactic switch
    {
        OperatorTactic.FullCharge => staff switch
        {
            IndigoStaff => fighter.GetModPlayer<IndigoStaffPlayer>().HasFullCharge,
            HarmonieStaff => fighter.GetModPlayer<HarmonieStaffPlayer>().HasFullCharge,
            EbenholzStaff => fighter.GetModPlayer<EbenholzStaffPlayer>().HasFullCharge,
            _ => true,
        },
        _ => true
    };

    internal static bool CanStartLance(Player fighter, ModItem held, NPC target)
    {
        if (held is not VanguardSpearWeapon spear || target is not { active: true } ||
            !fighter.GetModPlayer<VanguardSpearPlayer>().Cooldown.Ready ||
            fighter.ownedProjectileCounts[ModContent.ProjectileType<VanguardSpearHoldout>()] != 0 ||
            fighter.ownedProjectileCounts[ModContent.ProjectileType<VanguardLanceCharge>()] != 0)
            return false;
        Vector2 displacement = target.Center - fighter.Center;
        // Reserve movement for reachable combat targets. Ordinary stabs remain available
        // whenever the native cooldown, terrain, or close spacing makes the charge unsuitable.
        float reach = Math.Min(VanguardSpearRules.ChargeSpeed(spear.Kind) * VanguardSpearRules.ChargeDuration * .75f, 390f);
        return displacement.LengthSquared() >= 46f * 46f && displacement.LengthSquared() <= reach * reach &&
            Collision.CanHitLine(fighter.position, fighter.width, fighter.height, target.position, target.width, target.height);
    }

    public override void SaveData(TagCompound tag)
    {
        if (choices.Count == 0) return;
        var saved = new List<TagCompound>(choices.Count);
        foreach (var (id, tactic) in choices)
            saved.Add(new TagCompound { ["id"] = id, ["tactic"] = (int)tactic });
        tag["operatorTactics"] = saved;
    }

    public override void LoadData(TagCompound tag)
    {
        choices.Clear();
        foreach (var value in tag.GetList<TagCompound>("operatorTactics"))
        {
            int id = value.GetInt("id");
            var tactic = (OperatorTactic)value.GetInt("tactic");
            // The catalog is populated during PostSetupContent; validate against it on read.
            if (id > 0 && tactic is OperatorTactic.FullCharge or OperatorTactic.DashPriority or OperatorTactic.DefenderAttack)
                choices[id] = tactic;
        }
    }
}
