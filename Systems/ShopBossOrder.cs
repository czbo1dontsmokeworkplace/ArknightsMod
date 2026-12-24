using System;
using System.Collections.Generic;
using System.Linq;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Systems;

// Rank follows the Boss Checklist order. An encounter has one persistent key even if it has multiple NPCs.
internal sealed class ShopBossOrder
{
    internal const float Eye = 2, Skeletron = 5, LastMech = 11, Plantera = 12, Golem = 13, Fishron = 14;
    internal static readonly Dictionary<string, float> Known = new() {
        ["Terraria/KingSlime"] = 1, ["Terraria/EyeofCthulhu"] = Eye,
        ["Terraria/EaterofWorlds"] = 3, ["Terraria/BrainofCthulhu"] = 3, ["Terraria/QueenBee"] = 4,
        ["Terraria/SkeletronHead"] = Skeletron, ["Terraria/Deerclops"] = 6, ["Terraria/WallofFlesh"] = 7,
        ["Terraria/QueenSlimeBoss"] = 8, ["Terraria/Twins"] = 9, ["Terraria/TheDestroyer"] = 10,
        ["Terraria/SkeletronPrime"] = LastMech, ["Terraria/Plantera"] = Plantera, ["Terraria/Golem"] = Golem,
        ["Terraria/DukeFishron"] = Fishron, ["Terraria/HallowBoss"] = 15, ["Terraria/DD2Betsy"] = 16,
        ["Terraria/CultistBoss"] = 17, ["Terraria/MoonLordCore"] = 18,
        ["ArknightsMod/Crazelyseon"] = Content.NPCs.Enemy.Crazelyseon.CrazelyseonWorld.Progression,
        ["ArknightsMod/Isharmla"] = Content.NPCs.Enemy.Isharmla.IsharmlaWorld.Progression,
        ["ArknightsMod/Crownslayer"] = 5.5f,
        ["ArknightsMod/Pompeii"] = 3, ["ArknightsMod/TheFirstToTalk"] = 3.5f, ["ArknightsMod/WBoss"] = 6.5f,
        ["ArknightsMod/FaustAndMephisto"] = 6.9f, ["ArknightsMod/FrostNova"] = 10,
        ["ArknightsMod/AACT"] = 10.5f, ["ArknightsMod/Evolution"] = 11.5f, ["ArknightsMod/MaterialistAntagonizer"] = 12.5f
    };
    internal sealed record Entry(string Key, float Rank, Func<bool> Downed);
    internal readonly Dictionary<int, Entry> ByNpc = new();
    internal readonly HashSet<int> ListedNonBosses = new();
    private readonly Dictionary<string,string> aliases = new();
    internal string Canonical(string key) => aliases.GetValueOrDefault(key, key);
    internal readonly List<Entry> Entries = [];
    internal readonly Dictionary<string, float> Ranks = new(Known);

    internal static bool IsEvil(string key) => key is "Terraria/BrainofCthulhu" or "Terraria/EaterofWorlds";
    internal static string KeyFor(int type) => type switch {
        NPCID.Retinazer or NPCID.Spazmatism => "Terraria/Twins",
        NPCID.EaterofWorldsHead or NPCID.EaterofWorldsBody or NPCID.EaterofWorldsTail => "Terraria/EaterofWorlds",
        _ when type < NPCID.Count => "Terraria/" + NPCID.Search.GetName(type),
        _ => NPCLoader.GetNPC(type).FullName
    };
    internal void Load(Mod owner) {
        if (!ModLoader.TryGetMod("BossChecklist", out var checklist)) return;
        if (checklist.Call("GetBossInfoDictionary", owner, "2.2") is not Dictionary<string, Dictionary<string, object>> entries) return;
        foreach (var (logKey, data) in entries) {
            if (data.GetValueOrDefault("npcIDs") is not List<int> ids) continue;
            if (data.GetValueOrDefault("isBoss") is not true) { ListedNonBosses.UnionWith(ids); continue; }
            if (data.GetValueOrDefault("downed") is not Func<bool> downed
                || data.GetValueOrDefault("progression") is not float rank || !float.IsFinite(rank)) continue;
            var keys = ids.Select(KeyFor).ToList();
            string key = keys.FirstOrDefault(Known.ContainsKey) ?? (keys.Contains("ArknightsMod/Faust") ? "ArknightsMod/FaustAndMephisto" : keys.FirstOrDefault() ?? logKey);
            var entry = new Entry(key, rank, downed);
            foreach (int id in ids) ByNpc.TryAdd(id, entry);
            foreach (var member in keys) aliases.TryAdd(member, key);
            Ranks[key] = rank;
            Entries.Add(entry);
        }
        Entries.Sort((a,b) => a.Rank.CompareTo(b.Rank));
    }

    internal static int RelicTier(float r) => r >= Fishron ? 5 : r >= Plantera ? 4 : r >= Skeletron ? 3 : r >= Eye ? 2 : 0;

    internal static int MaterialSlots(int tier, IReadOnlyDictionary<string,float> wins) {
        if (tier == 0) return 3;
        if (wins.Count == 0) return 0;
        var ranks = wins.Values;
        float max = ranks.Max();
        bool mechs = wins.ContainsKey("Terraria/Twins") && wins.ContainsKey("Terraria/TheDestroyer") && wins.ContainsKey("Terraria/SkeletronPrime");
        return tier switch {
            1 => 3 + ranks.Count(r => r > Eye && r < Skeletron),
            2 when max >= Skeletron => 1 + ranks.Count(r => r > Skeletron && r <= LastMech),
            3 when mechs || max > LastMech => 1 + ranks.Count(r => r > LastMech && r < Golem),
            4 when wins.ContainsKey("Terraria/Golem") => 1 + ranks.Count(r => r > Golem),
            _ => 0
        };
    }
}

