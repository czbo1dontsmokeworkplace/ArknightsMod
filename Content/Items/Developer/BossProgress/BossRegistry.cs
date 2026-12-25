using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using ArknightsMod.Content.NPCs.Enemy.Crazelyseon;
using ArknightsMod.Content.NPCs.Enemy.Isharmla;
using ArknightsMod.Systems;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using static ArknightsMod.Content.Items.Developer.BossProgress.Phase;

namespace ArknightsMod.Content.Items.Developer.BossProgress;

// Add-ons may opt in to the developer panel without a dependency from the main mod.
public interface IEditableBossProgress
{
    string Icon { get; }
    bool Downed { get; set; }
}

internal enum Phase { Pre, Hard, PostMoon, Arknights }

internal sealed record BossEntry(Phase Phase, string Key, int NpcType, string Icon,
    Func<bool> Read, Action<bool> Write, string CalamityName = null)
{
    // The entity that owns the map portrait need not be the summon target.
    internal int PortraitType { get; init; } = NpcType switch
    {
        NPCID.Golem => NPCID.GolemHead,
        NPCID.MoonLordCore => NPCID.MoonLordHead,
        _ => NpcType
    };
    internal int Group { get; set; }
    internal bool Editable => Write != null;
    internal Mod Source => NpcType < 0 ? ModLoader.GetMod("CalamityMod") : NPCLoader.GetNPC(NpcType)?.Mod;
    internal string GroupName => Source == null || Source.Name == "ArknightsMod"
        ? BossPanel.Text(Phase.ToString()) : Source.DisplayNameClean;
    internal string Name => Key switch
    {
        "Mephisto" => Terraria.Localization.Language.GetTextValue("Mods.ArknightsMod.FaustAndMephisto.NPCs.Mephisto.BossChecklistIntegration.EntryName"),
        "downedEoCAcidRain" => BossPanel.Text("Rain1"),
        "downedAquaticScourgeAcidRain" => BossPanel.Text("Rain2"),
        "downedMechBoss2" => BossPanel.Text("Twins"),
        _ => Lang.GetNPCNameValue(NpcType)
    };
}

internal sealed class BossRegistry : ModSystem
{
    internal static readonly List<BossEntry> Entries = new();
    internal static readonly List<BossEntry> Progress = new();
    internal static readonly List<BossEntry> Summons = new();
    private const string Enemy = "ArknightsMod/Content/NPCs/Enemy/";

    public override void Unload() => ResetEntries();

    private static void ResetEntries()
    {
        Entries.Clear();
        Progress.Clear();
        Summons.Clear();
    }

    public override void PostSetupContent()
    {
        ResetEntries();
        ModLoader.TryGetMod("CalamityMod", out var cal);
        Type flags = cal?.Code.GetType("CalamityMod.DownedBossSystem");

        // Bind the optional mod's public progression properties once, never during drawing.
        void Cal(Phase phase, string key, string npc, bool eventOnly = false)
        {
            var property = flags?.GetProperty(key, BindingFlags.Public | BindingFlags.Static);
            if (property?.PropertyType != typeof(bool) || property.GetMethod == null || property.SetMethod == null) return;
            // Acid rain borrows a portrait but has no summonable NPC.
            int portrait = NPCID.EyeofCthulhu;
            if (npc != null)
            {
                if (!cal.TryFind<ModNPC>(npc, out var content)) return;
                portrait = content.Type;
            }

            // Some encounters use manually registered phase icons instead of a default head.
            string icon = npc switch
            {
                "HiveMind" => "CalamityMod/NPCs/HiveMind/HiveMindP2_Head_Boss",
                "Cryogen" => "CalamityMod/NPCs/Cryogen/Cryogen_Phase1_Head_Boss",
                "Anahita" => "CalamityMod/NPCs/Leviathan/Leviathan_Head_Boss",
                "StormWeaverHead" => "CalamityMod/NPCs/StormWeaver/StormWeaverHead_Head_Boss",
                "Polterghast" => "CalamityMod/NPCs/Polterghast/Polterghast_Head_Boss",
                "DevourerofGodsHead" => "CalamityMod/NPCs/DevourerofGods/DevourerofGodsHead_Head_Boss",
                "SupremeCalamitas" => "CalamityMod/NPCs/SupremeCalamitas/HoodlessHeadIcon",
                _ => null
            };
            if (icon != null && (Main.dedServ || !ModContent.HasAsset(icon))) icon = null;
            Entries.Add(new(phase, key, eventOnly ? -1 : portrait, icon,
                property.GetMethod.CreateDelegate<Func<bool>>(), property.SetMethod.CreateDelegate<Action<bool>>(),
                eventOnly ? null : npc) { PortraitType = portrait });
        }

        void Ark(string npc, string icon, Func<bool> read, Action<bool> write) =>
            Entries.Add(new(Arknights, npc, Mod.Find<ModNPC>(npc).Type, Enemy + icon, read, write));

        Entries.Add(new(Pre, "downedSlimeKing", NPCID.KingSlime, null, () => NPC.downedSlimeKing, v => NPC.downedSlimeKing = v));
        Cal(Pre, "downedDesertScourge", "DesertScourgeHead");
        Entries.Add(new(Pre, "downedBoss1", NPCID.EyeofCthulhu, null, () => NPC.downedBoss1, v => NPC.downedBoss1 = v));
        Cal(Pre, "downedEoCAcidRain", null, eventOnly: true);
        Cal(Pre, "downedCrabulon", "Crabulon");
        Entries.Add(new(Pre, "downedBoss2", NPCID.EaterofWorldsHead, null, () => NPC.downedBoss2, v => NPC.downedBoss2 = v));
        Entries.Add(new(Pre, "downedBoss2", NPCID.BrainofCthulhu, null, () => NPC.downedBoss2, v => NPC.downedBoss2 = v));
        Cal(Pre, "downedHiveMind", "HiveMind");
        Cal(Pre, "downedPerforator", "PerforatorHive");
        Entries.Add(new(Pre, "downedQueenBee", NPCID.QueenBee, null, () => NPC.downedQueenBee, v => NPC.downedQueenBee = v));
        Entries.Add(new(Pre, "downedBoss3", NPCID.SkeletronHead, null, () => NPC.downedBoss3, v => NPC.downedBoss3 = v));
        Entries.Add(new(Pre, "downedDeerclops", NPCID.Deerclops, null, () => NPC.downedDeerclops, v => NPC.downedDeerclops = v));
        Cal(Pre, "downedSlimeGod", "SlimeGodCore");
        Entries.Add(new(Pre, "hardMode", NPCID.WallofFlesh, null, () => Main.hardMode, v => Main.hardMode = v));
        Entries.Add(new(Hard, "downedQueenSlime", NPCID.QueenSlimeBoss, null, () => NPC.downedQueenSlime, v => NPC.downedQueenSlime = v));
        Cal(Hard, "downedAquaticScourge", "AquaticScourgeHead");
        Cal(Hard, "downedAquaticScourgeAcidRain", "AquaticScourgeHead", eventOnly: true);
        Cal(Hard, "downedBrimstoneElemental", "BrimstoneElemental");
        Cal(Hard, "downedCryogen", "Cryogen");
        Entries.Add(new(Hard, "downedMechBoss1", NPCID.TheDestroyer, null, () => NPC.downedMechBoss1, v => NPC.downedMechBoss1 = v));
        Entries.Add(new(Hard, "downedMechBoss2", NPCID.Retinazer, null, () => NPC.downedMechBoss2, v => NPC.downedMechBoss2 = v));
        Entries.Add(new(Hard, "downedMechBoss3", NPCID.SkeletronPrime, null, () => NPC.downedMechBoss3, v => NPC.downedMechBoss3 = v));
        Cal(Hard, "downedCalamitasClone", "CalamitasClone");
        Entries.Add(new(Hard, "downedPlantBoss", NPCID.Plantera, null, () => NPC.downedPlantBoss, v => NPC.downedPlantBoss = v));
        Cal(Hard, "downedLeviathan", "Anahita");
        Cal(Hard, "downedAstrumAureus", "AstrumAureus");
        Entries.Add(new(Hard, "downedGolemBoss", NPCID.Golem, null, () => NPC.downedGolemBoss, v => NPC.downedGolemBoss = v));
        Cal(Hard, "downedPlaguebringer", "PlaguebringerGoliath");
        Entries.Add(new(Hard, "downedFishron", NPCID.DukeFishron, null, () => NPC.downedFishron, v => NPC.downedFishron = v));
        Entries.Add(new(Hard, "downedEmpressOfLight", NPCID.HallowBoss, null, () => NPC.downedEmpressOfLight, v => NPC.downedEmpressOfLight = v));
        Cal(Hard, "downedRavager", "RavagerBody");
        Entries.Add(new(Hard, "downedAncientCultist", NPCID.CultistBoss, null, () => NPC.downedAncientCultist, v => NPC.downedAncientCultist = v));
        Cal(Hard, "downedAstrumDeus", "AstrumDeusHead");
        Entries.Add(new(Hard, "downedMoonlord", NPCID.MoonLordCore, null, () => NPC.downedMoonlord, v => NPC.downedMoonlord = v));
        Cal(PostMoon, "downedGuardians", "ProfanedGuardianCommander");
        Cal(PostMoon, "downedDragonfolly", "Dragonfolly");
        Cal(PostMoon, "downedProvidence", "Providence");
        Cal(PostMoon, "downedStormWeaver", "StormWeaverHead");
        Cal(PostMoon, "downedCeaselessVoid", "CeaselessVoid");
        Cal(PostMoon, "downedSignus", "Signus");
        Cal(PostMoon, "downedPolterghast", "Polterghast");
        Cal(PostMoon, "downedBoomerDuke", "OldDuke");
        Cal(PostMoon, "downedDoG", "DevourerofGodsHead");
        Cal(PostMoon, "downedYharon", "Yharon");
        Cal(PostMoon, "downedExoMechs", "AresBody");
        Cal(PostMoon, "downedCalamitas", "SupremeCalamitas");

        Ark("WBoss", "W/WBoss_Head_Boss", () => DownedBossSystem.DownedW, v => DownedBossSystem.DownedW = v);
        Ark("Pompeii", "OF/Pmp/Pompeii_Head_Boss", () => DownedBossSystem.DownedPompeii, v => DownedBossSystem.DownedPompeii = v);
        Ark("TheFirstToTalk", "Seamonster/TheFirstToTalk_Head_Boss", () => DownedBossSystem.DownedTheFirstToTalk, v => DownedBossSystem.DownedTheFirstToTalk = v);
        Ark("Mephisto", "FaustAndMephisto/Assets/Mephisto_Head_Boss", () => DownedBossSystem.DownedFaustAndMephisto, v => DownedBossSystem.DownedFaustAndMephisto = v);
        Ark("Crazelyseon", "Crazelyseon/Crazelyseon", () => CrazelyseonWorld.Downed, v => CrazelyseonWorld.Downed = v);
        Ark("FrostNova", "Chapter6/FrostNova/FrostNova_Head_Boss", () => DownedBossSystem.DownedFrostNova, v => DownedBossSystem.DownedFrostNova = v);
        Ark("AACT", "RoaringFlare/ImperialArtilleyCoreTargeteer/AACT_Head_Boss", () => DownedBossSystem.DownedAACT, v => DownedBossSystem.DownedAACT = v);
        Ark("Evolution", "Evolution/Assets/Newborn_Head_Boss", () => DownedBossSystem.DownedEvolution, v => DownedBossSystem.DownedEvolution = v);
        Ark("MaterialistAntagonizer", "MaterialistAntagonizer/MaterialistAntagonizer", () => DownedBossSystem.DownedMaterialistAntagonizer, v => DownedBossSystem.DownedMaterialistAntagonizer = v);
        Ark("Isharmla", "Isharmla/Assets/IsharmlaHumanPortrait", () => IsharmlaWorld.Downed, v => IsharmlaWorld.Downed = v);

        HashSet<int> registered = Entries.Select(e => e.NpcType).ToHashSet();
        RedemptionProgress.Register((npc, key, read, write) =>
        {
            registered.Add(npc.Type);
            Entries.Add(new(Hard, "Redemption/" + key, npc.Type, null, read, write));
        }, registered);

        // Discover encounters from loaded content once. A boss portrait alone never grants
        // permission to guess or change an arbitrary third-party world flag.
        foreach (ModNPC npc in ModContent.GetContent<ModNPC>().OrderBy(n => n.Type))
        {
            if (registered.Contains(npc.Type) || !ContentSamples.NpcsByNetId.TryGetValue(npc.Type, out NPC sample)
                || sample.friendly || sample.townNPC || sample.lifeMax <= 1 ||
                !(sample.boss || NPCID.Sets.ShouldBeCountedAsBoss[npc.Type])) continue;
            // Calamity's multi-part fights already have one curated entry per encounter.
            if (npc.Mod.Name == "CalamityMod" || npc.FullName is "ArknightsMod/IsharmlaDragon" or "ArknightsMod/Faust") continue;
            if ((npc.Name.EndsWith("Body", StringComparison.Ordinal) || npc.Name.EndsWith("Tail", StringComparison.Ordinal))
                && npc.Mod.TryFind<ModNPC>(npc.Name[..^4] + "Head", out _)) continue;
            if (npc is IEditableBossProgress progress)
                Entries.Add(new(Arknights, npc.FullName, npc.Type, progress.Icon, () => progress.Downed, v => progress.Downed = v));
            else
                Entries.Add(new(npc.Mod == Mod ? Arknights : Hard, npc.FullName, npc.Type, null, null, null));
        }

        // Group by internal ID, never the translated title or the client-only texture slot.
        var groups = Entries.GroupBy(e => e.Source?.Name ?? "Terraria/" + e.Phase)
            .OrderBy(g => g.Key switch {
                "Terraria/Pre" => 0, "Terraria/Hard" => 1, "ArknightsMod" => 2, _ => 3
            }).ThenBy(g => g.Key, StringComparer.Ordinal).Select(g => g.ToList()).ToList();
        Entries.Clear();
        HashSet<string> seen = new();
        for (int group = 0; group < groups.Count; group++)
        foreach (BossEntry entry in groups[group])
        {
            entry.Group = group;
            Entries.Add(entry);
            // Both evil bosses share one vanilla flag. Invert it only once.
            if (entry.Editable && seen.Add(entry.Key)) Progress.Add(entry);
            if (entry.NpcType >= 0 && RedemptionProgress.CanSummon(NPCLoader.GetNPC(entry.NpcType))
                && (entry.Editable || ContentSamples.NpcsByNetId[entry.NpcType].boss))
                Summons.Add(entry);
        }
    }
}
