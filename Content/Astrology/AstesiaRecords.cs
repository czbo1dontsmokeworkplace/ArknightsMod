using System;
using System.Collections.Generic;
using ArknightsMod.Content.NPCs.Friendly;
using Terraria;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace ArknightsMod.Content.Astrology;

public sealed partial class AstesiaRecords : ModSystem
{
    private readonly Dictionary<string, StarProgress> ledger = new(StringComparer.OrdinalIgnoreCase);
    private static string Key(Player player) => player.name.Trim();

    public override void PostSetupContent()
    {
        if (ModLoader.TryGetMod("CalamityMod", out Mod mod) && mod.TryFind("RogueDamageClass", out DamageClass rogue))
        {
            AstesiaObserver.Rogue = rogue;
            StarProgress.Paths = StarProgress.MaxPaths;
        }
    }

    public override void Unload()
    {
        AstesiaObserver.Rogue = null;
        StarProgress.Paths = StarProgress.BasePaths;
    }

    internal StarProgress Get(Player owner) => ledger.TryGetValue(Key(owner), out var record) ? record : default;

    internal void Set(Player owner, StarProgress record)
    {
        if (!string.IsNullOrWhiteSpace(Key(owner)) && record.Budget != 0) ledger[Key(owner)] = record;
    }

    public override void OnWorldLoad() => ledger.Clear();

    public override void OnWorldUnload()
    {
        ledger.Clear();
        AstesiaChart.ResetScene();
        if (!Main.dedServ && (uint)Main.myPlayer < Main.maxPlayers &&
            Main.LocalPlayer.TryGetModPlayer<AstesiaObserver>(out var observer))
        {
            observer.Progress = default;
            observer.Synced = false;
        }
    }

    public override void SaveWorldData(TagCompound tag)
    {
        var rows = new List<TagCompound>(ledger.Count);
        foreach (var pair in ledger) { var row = Serialize(pair.Value); row["Name"] = pair.Key; rows.Add(row); }
        if (rows.Count > 0) tag["AstesiaLedger"] = rows;
    }

    public override void LoadWorldData(TagCompound tag)
    {
        foreach (TagCompound row in tag.GetList<TagCompound>("AstesiaLedger"))
            if (row.TryGet("Name", out string name) && !string.IsNullOrWhiteSpace(name) && name.Length <= 40)
                ledger[name] = Deserialize(row);
    }

    internal static TagCompound Serialize(StarProgress p) => new()
    {
        ["Schema"] = 3, ["Vanilla"] = (int)p.Vanilla, ["Legacy"] = (int)p.LegacyFloor, ["Stars"] = (long)p.Nodes
    };

    internal static StarProgress Deserialize(TagCompound tag)
    {
        uint vanilla = (uint)tag.GetInt("Vanilla");
        int legacy = tag.GetInt("Legacy");
        int schema = tag.GetInt("Schema");
        return schema == 3 ? StarProgress.Read(vanilla, legacy, (ulong)tag.GetLong("Stars"))
            : StarProgress.Migrate(schema, vanilla, tag.GetInt("Mods"), legacy, (uint)tag.GetInt("Nodes"));
    }

    internal static uint VanillaBosses()
    {
        // World flags count evil bosses together, worm segments once, and both Twins only as a pair.
        // Repeated clears, modded bosses (including ours) and event wave enemies create no extra flags.
        ReadOnlySpan<bool> down = [
            NPC.downedSlimeKing, NPC.downedBoss1, NPC.downedBoss2, NPC.downedQueenBee, NPC.downedBoss3,
            NPC.downedDeerclops, Main.hardMode, NPC.downedQueenSlime,
            NPC.downedMechBoss1, NPC.downedMechBoss2, NPC.downedMechBoss3,
            NPC.downedPlantBoss, NPC.downedGolemBoss, NPC.downedFishron, NPC.downedEmpressOfLight,
            NPC.downedAncientCultist, NPC.downedMoonlord
        ];
        uint flags = 0;
        for (int i = 0; i < down.Length; i++) if (down[i]) flags |= 1u << i;
        return flags;
    }
}
