using System.Collections.Generic;
using Terraria;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace ArknightsMod.Content.OperatorSupport;

internal readonly record struct OperatorMedicPolicy(bool LowestLife, bool HealTown, bool HealEnemies, bool HealCompanions = false)
{
    internal static readonly OperatorMedicPolicy Default = new(true, true, false);
}

public sealed class OperatorMedicSettings : ModPlayer
{
    private readonly Dictionary<int, OperatorMedicPolicy> policies = new();

    internal static OperatorMedicPolicy Get(Player player, int id) =>
        player != null && player.TryGetModPlayer<OperatorMedicSettings>(out var state) &&
        state.policies.TryGetValue(id, out var policy) ? policy : OperatorMedicPolicy.Default;

    internal static void Set(Player player, int id, OperatorMedicPolicy policy)
    {
        if (!OperatorMedicalSupport.Supports(id)) return;
        var state = player.GetModPlayer<OperatorMedicSettings>();
        if (policy == OperatorMedicPolicy.Default) state.policies.Remove(id);
        else state.policies[id] = policy;
    }

    public override void SaveData(TagCompound tag)
    {
        if (policies.Count == 0) return;
        var data = new List<TagCompound>(policies.Count);
        foreach (var (id, policy) in policies)
            data.Add(new TagCompound { ["id"] = id, ["self"] = !policy.LowestLife,
                ["noTown"] = !policy.HealTown, ["enemies"] = policy.HealEnemies,
                ["companions"] = policy.HealCompanions });
        tag["operatorMedicPolicies"] = data;
    }

    public override void LoadData(TagCompound tag)
    {
        policies.Clear();
        foreach (var entry in tag.GetList<TagCompound>("operatorMedicPolicies"))
        {
            int id = entry.GetInt("id");
            if (id > 0) policies[id] = new(!entry.GetBool("self"), !entry.GetBool("noTown"),
                entry.GetBool("enemies"), entry.GetBool("companions"));
        }
    }
}
