using System.Collections.Generic;
using ArknightsMod.Content.Items.Material;
using Terraria;
using Terraria.GameContent.ItemDropRules;
using Terraria.ModLoader;

namespace ArknightsMod.Systems;

public sealed class EliteMaterialSources : ModSystem
{
    private readonly Dictionary<int,List<int>> sources = new();
    internal List<int> ForItem(int item) {
        if (sources.TryGetValue(item, out var result)) return result;
        return null;
    }
    public override void OnWorldLoad() {
        sources.Clear();
        if (Main.dedServ) return;
        var drops = new List<DropRateInfo>();
        foreach (var npc in Mod.GetContent<ModNPC>()) {
            drops.Clear();
            foreach (var rule in Main.ItemDropsDB.GetRulesForNPCID(npc.Type, false))
                rule.ReportDroprates(drops, new DropRateInfoChainFeed(1f));
            foreach (var drop in drops) {
                if (drop.dropRate <= 0 || ItemLoader.GetItem(drop.itemId) is not ArknightsMaterial { TradedWithOrundum:true }) continue;
                if (!sources.TryGetValue(drop.itemId, out var ids)) sources.Add(drop.itemId, ids = []);
                if (!ids.Contains(npc.Type)) ids.Add(npc.Type);
            }
        }
    }
}

