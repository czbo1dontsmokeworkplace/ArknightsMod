using System;
using Terraria;

namespace ArknightsMod.Content.Contracts;

/// <summary>Persistent character progression backed by the defense records already in existing saves.</summary>
internal static class ContractProgression
{
    internal const int Step = 3;

    internal static int Best(Player player)
    {
        int stage = Math.Clamp(ContractRules.Stage(), 0, ContractRules.Stages - 1);
        var records = player.GetModPlayer<ContractAccount>().DefenseBest;
        int encoded = 0;
        for (int i = 0; i <= stage && i < records.Length; i++)
            encoded = Math.Max(encoded, records[i]);
        return Math.Clamp(encoded - 1, -1, ContractRules.MaxRisk);
    }

    internal static int CapFromBest(int best)
    {
        int completed = Math.Max(0, Math.Clamp(best, -1, ContractRules.MaxRisk));
        return Math.Min(ContractRules.MaxRisk, (completed / Step + 1) * Step);
    }

    internal static int Cap(Player player) => CapFromBest(Best(player));

    internal static string Status(Player player)
    {
        int cap = Cap(player);
        return cap >= ContractRules.MaxRisk
            ? ContractRules.Text("RankMax", cap)
            : ContractRules.Text("RankStatus", cap, cap + Step);
    }

    internal static string Locked(Player player) => ContractRules.Text("RankLocked");
}
