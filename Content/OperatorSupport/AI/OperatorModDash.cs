using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using Terraria;
using Terraria.ModLoader;

namespace ArknightsMod.Content.OperatorSupport;

/// <summary>Read equipped dash capabilities; never invoke another mod's dash/attack routine.</summary>
internal static class OperatorModDash
{
    private const string Cal = "CalamityMod";
    private const string Overhaul = "CalamityOverhaul";
    private const string Fargo = "FargowiltasSouls";

    // Speed originates with the equipped dash, but travel windows are tuned for follower AI.
    // Exceptional teleport-like speeds are bounded to make dodges readable.
    private static OperatorDashProfile CalProfile(string id, float speed, int time, int cooldown = 32)
        => new(speed, time, cooldown, true, Cal + "/" + id);

    private static readonly OperatorDashProfile GodSlayer = CalProfile("GodslayerArmorDash", 32f, 16, 2700);
    private static readonly OperatorDashProfile EvasionScarf = CalProfile("CounterScarfDash", 19f, 13, 24);
    private static readonly OperatorDashProfile Cthulspark = new(18.5f, 16, 30, true, Overhaul + "/NinjaCthulsparkBoots");
    private static readonly OperatorDashProfile Emblem = new(32f, 16, 50, true, Overhaul + "/EmblemOfDread");
    private static readonly OperatorDashProfile Monk = new(16f, 16, 100, true, Fargo + "/Monk");
    private static readonly OperatorDashProfile Jungle = new(9f, 13, 60, true, Fargo + "/Jungle");

    private static readonly Dictionary<string, OperatorDashProfile> CalDashes = new(StringComparer.Ordinal)
    {
        ["AsgardianAegisDash"] = CalProfile("AsgardianAegisDash", 23.3f, 15),
        ["AsgardsValorDash"] = CalProfile("AsgardsValorDash", 16.9f, 14),
        ["CounterScarfDash"] = CalProfile("CounterScarfDash", 15f, 13),
        ["DeepDiverDash"] = CalProfile("DeepDiverDash", 20f, 14, 24),
        ["ElysianAegisDash"] = CalProfile("ElysianAegisDash", 21.5f, 15),
        ["OrnateShieldDash"] = CalProfile("OrnateShieldDash", 16.9f, 14),
        ["PlaguebringerArmorDash"] = CalProfile("PlaguebringerArmorDash", 19f, 14),
        ["GodslayerArmorDash"] = GodSlayer,
        ["StatisNinjaBeltDash"] = CalProfile("StatisNinjaBeltDash", 30f, 10),
        ["StatisVoidSashDash"] = CalProfile("StatisVoidSashDash", 34f, 11),
        ["V8EngineDash"] = CalProfile("V8EngineDash", 6.5f, 20, 120),
        ["V8000EngineDash"] = CalProfile("V8000EngineDash", 16f, 18, 105),
    };

    private static readonly Dictionary<string, string> CalAccessoryDashes = new(StringComparer.Ordinal)
    {
        ["AsgardianAegis"] = "AsgardianAegisDash",
        ["AsgardsValor"] = "AsgardsValorDash",
        ["CounterScarf"] = "CounterScarfDash",
        ["EvasionScarf"] = "CounterScarfDash",
        ["DeepDiver"] = "DeepDiverDash",
        ["ElysianAegis"] = "ElysianAegisDash",
        ["OrnateShield"] = "OrnateShieldDash",
        ["StatisNinjaBelt"] = "StatisNinjaBeltDash",
        ["StatisVoidSash"] = "StatisVoidSashDash",
        ["V8Engine"] = "V8EngineDash",
        ["V8000Engine"] = "V8000EngineDash",
    };

    private static readonly ConditionalWeakTable<Type, ReadableState> StateCache = new();

    internal static bool TryGet(Player owner, out OperatorDashProfile profile)
    {
        bool calAvailable = false, emblemAvailable = false, bootsAvailable = false, fargoAvailable = false;
        bool emblem = false, boots = false, hasScarf = false, hasGodSlayer = false;
        string calDash = null, fargoDash = null;
        foreach (ModPlayer modPlayer in owner.ModPlayers)
        {
            Type type = modPlayer.GetType();
            string mod = modPlayer.Mod.Name;
            if (mod == Cal && type.Name == "CalamityPlayer")
            {
                var state = StateCache.GetValue(type, static t => new(t));
                calAvailable = TryRead(state.CalDash, modPlayer, out calDash);
                TryRead(state.EvasionScarf, modPlayer, out hasScarf);
                TryRead(state.GodSlayer, modPlayer, out hasGodSlayer);
            }
            else if (mod == Overhaul && type.Name == "EmblemOfDreadPlayer")
            {
                var state = StateCache.GetValue(type, static t => new(t));
                emblemAvailable = TryRead(state.Emblem, modPlayer, out emblem);
            }
            else if (mod == Overhaul && type.Name == "NinjaCthulsparkPlayer")
            {
                var state = StateCache.GetValue(type, static t => new(t));
                bootsAvailable = TryRead(state.Boots, modPlayer, out boots);
            }
            else if (mod == Fargo && type.Name == "FargoSoulsPlayer")
            {
                var state = StateCache.GetValue(type, static t => new(t));
                if (TryRead(state.FargoDash, modPlayer, out object stateValue) && stateValue is Enum value)
                {
                    fargoAvailable = true;
                    fargoDash = value.ToString();
                }
            }
        }

        if ((emblem || (!emblemAvailable && ModLoader.HasMod(Overhaul) && HasAccessory(owner, Overhaul, "EmblemOfDread"))) && !owner.setSolar)
        {
            profile = Emblem;
            return true;
        }
        if ((boots || (!bootsAvailable && ModLoader.HasMod(Overhaul) && HasAccessory(owner, Overhaul, "NinjaCthulsparkBoots"))) && !owner.setSolar)
        {
            profile = Cthulspark;
            return true;
        }

        if (fargoDash == "Monk" || fargoDash == "Jungle")
        {
            profile = fargoDash == "Monk" ? Monk : Jungle;
            return true;
        }
        if (fargoDash == "DeerSinew")
        {
            profile = new(12f, 15, 60, true, Fargo + "/DeerSinew");
            return true;
        }

        if (!string.IsNullOrEmpty(calDash))
        {
            int suffix = Math.Max(calDash.LastIndexOf('/'), calDash.LastIndexOf('.')) + 1;
            if (CalDashes.TryGetValue(calDash[suffix..], out profile))
            {
                if (profile.Id == Cal + "/CounterScarfDash" && (hasScarf || HasAccessory(owner, Cal, "EvasionScarf")))
                    profile = EvasionScarf;
                return true;
            }
        }

        if (owner.dashType == 0 && (hasGodSlayer || !calAvailable && ModLoader.HasMod(Cal) && HasGodSlayerSet(owner)))
        {
            profile = GodSlayer;
            return true;
        }

        // Old mod versions that do not expose current state: only active functional slots.
        // A readable current state, including its empty state, is authoritative.
        if ((!calAvailable && ModLoader.HasMod(Cal)) || (!fargoAvailable && ModLoader.HasMod(Fargo)))
        {
            foreach (ModItem item in EquippedAccessories(owner))
            {
    
                if (!calAvailable && item.Mod.Name == Cal
                    && CalAccessoryDashes.TryGetValue(item.Name, out string dash)
                    && CalDashes.TryGetValue(dash, out profile))
                {
                    if (item.Name == "EvasionScarf")
                        profile = EvasionScarf;
                    return true;
                }
                if (!fargoAvailable && item.Mod.Name == Fargo && (item.Name == "MonkEnchant" || item.Name == "JungleEnchant"))
                {
                    profile = item.Name == "MonkEnchant" ? Monk : Jungle;
                    return true;
                }
            }
        }

        profile = default;
        return false;
    }

    private static bool HasAccessory(Player owner, string mod, string name)
    {
        foreach (ModItem item in EquippedAccessories(owner))
            if (item.Mod.Name == mod && item.Name == name)
                return true;

        return false;
    }

    private static IEnumerable<ModItem> EquippedAccessories(Player owner)
    {
        // Modded slots apply after vanilla slots, so prefer them in explicit fallback.
        // Their FunctionalItem property is only safe while tML's slot player matches the owner.
        if (ReferenceEquals(ModAccessorySlot.Player, owner))
        {
            var loader = LoaderManager.Get<AccessorySlotLoader>();
            for (int slot = owner.GetModPlayer<Terraria.ModLoader.Default.ModAccessorySlotPlayer>().SlotCount - 1; slot >= 0; --slot)
                if (loader.Get(slot, owner).FunctionalItem?.ModItem is ModItem item
                    && loader.ModdedIsSpecificItemSlotUnlockedAndUsable(slot, owner, vanity: false))
                    yield return item;
        }

        for (int slot = Math.Min(9, owner.armor.Length - 1); slot >= 3; --slot)
            if (owner.IsItemSlotUnlockedAndUsable(slot) && owner.armor[slot]?.ModItem is ModItem item)
                yield return item;
    }

    private static bool HasGodSlayerSet(Player owner)
    {
        if (owner.armor[0]?.ModItem is not ModItem head || head.Mod.Name != Cal
            || owner.armor[1]?.ModItem is not ModItem body || body.Mod.Name != Cal
            || owner.armor[2]?.ModItem is not ModItem legs || legs.Mod.Name != Cal)
            return false;

        return (head.Name is "GodSlayerHeadMelee" or "GodSlayerHeadRanged" or "GodSlayerHeadRogue")
                && body.Name == "GodSlayerChestplate" && legs.Name == "GodSlayerLeggings"
            || (head.Name is "AuricTeslaHeadMelee" or "AuricTeslaHeadRanged" or "AuricTeslaHeadRogue")
                && body.Name == "AuricTeslaBodyArmor" && legs.Name == "AuricTeslaCuisses";
    }

    private static bool TryRead<T>(MemberInfo member, ModPlayer instance, out T value)
    {
        try
        {
            if (member != null)
            {
                object raw = member is FieldInfo f ? f.GetValue(instance) : ((PropertyInfo)member).GetValue(instance);
                if (raw is T typed)
                {
                    value = typed;
                    return true;
                }
                if (raw == null && typeof(T) == typeof(string))
                {
                    value = default;
                    return true;
                }
            }
        }
        catch (Exception ex) when (ex is TargetInvocationException or MemberAccessException or ArgumentException)
        {
            // Optional integration can safely fall back if another version changes the member.
        }

        value = default;
        return false;
    }

    private sealed class ReadableState(Type type)
    {
        private const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        public readonly MemberInfo CalDash = (MemberInfo)type.GetField("dashID", Flags) ?? type.GetProperty("DashID", Flags);
        public MemberInfo EvasionScarf { get; } = (MemberInfo)type.GetField("evasionScarf", Flags) ?? type.GetProperty("evasionScarf", Flags);
        public MemberInfo GodSlayer { get; } = (MemberInfo)type.GetField("godSlayer", Flags) ?? type.GetProperty("godSlayer", Flags);
        public MemberInfo Emblem { get; } = (MemberInfo)type.GetField("Alive", Flags) ?? type.GetProperty("Alive", Flags);
        public MemberInfo Boots { get; } = (MemberInfo)type.GetField("Equipped", Flags) ?? type.GetProperty("Equipped", Flags);
        public MemberInfo FargoDash { get; } = (MemberInfo)type.GetField("FargoDash", Flags) ?? type.GetProperty("FargoDash", Flags);
    }
}
