using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ArknightsMod.Content.NPCs.Friendly;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace ArknightsMod.Systems;

public class CannotProgressionSystem : ModSystem
{
    public CannotStockLedger Stock { get; private set; } = new();
    private ShopBossOrder order;
    private readonly Dictionary<string, float> wins = new();
    private readonly List<string> recentBossVictories = new();
    private bool migrateSlots;
    internal int RotationSeed { get; private set; }
    internal int MaterialSlots(int tier) => ShopBossOrder.MaterialSlots(tier, wins);
    internal int[] GetRecentWaveTiers() {
        // Waves without a recorded first kill stay at tier 1, regardless of world progress.
        int[] tiers = Enumerable.Repeat(1, CannotWaves.WaveCount).ToArray();
        for (int wave = 0; wave < Math.Min(recentBossVictories.Count, tiers.Length); wave++) {
            string key = recentBossVictories[recentBossVictories.Count - 1 - wave];
            if (wins.TryGetValue(key, out float rank))
                tiers[wave] = Math.Clamp(ShopBossOrder.RelicTier(rank), 1, 5);
        }
        return tiers;
    }
    internal void RotateMaterials() {
        RotationSeed = Main.rand.Next();
        if (Main.netMode == NetmodeID.Server) NetMessage.SendData(MessageID.WorldData);
    }
    private bool stockChanged;
    public static CannotProgressionSystem Instance => ModContent.GetInstance<CannotProgressionSystem>();
    public static int CurrentTier => Math.Max(Instance.Stock.HighestTier,
        NPC.downedFishron ? 5 : NPC.downedPlantBoss ? 4 : NPC.downedBoss3 ? 3 : 1);

    // The former third pool is split explicitly; accessory stats and ordinary sale prices stay intact.
    private static readonly HashSet<string> Price12Items = [
        "AbyssalWyrdmask", "FallenSovereignForm", "KingsArmor", "KingsStaff", "MonarchSidearm",
        "KnightlyCodexRenewed", "NobleSwords", "OldSteamArmor", "SarkazKingRegalRest",
        "SarkazKingTornBanner", "SuspendedSilkPuppet", "TheProfoundSilence",
        "UnknownInstrument", "VieuxVanguardsBlade"
    ];

    public override void OnWorldLoad() {
        Stock = new();
        wins.Clear();
        recentBossVictories.Clear();
        order = new();
        order.Load(Mod);
        migrateSlots = true;
        RotationSeed = Main.netMode == NetmodeID.MultiplayerClient ? 0 : Main.rand.Next();
        stockChanged = true;
        NPCShopSystem.CannotShopItems.Clear();
        NPCShopSystem.OldCannotShopCount = -1;
        Cannot.RespawnCooldown = 0;
    }

    public override void OnWorldUnload() {
        Stock = new();
        NPCShopSystem.CannotShopItems.Clear();
        Cannot.RespawnCooldown = 0;
    }

    public override void SaveWorldData(TagCompound tag) {
        tag["ShopVictories"] = wins.Select(kv => new TagCompound { ["Key"] = kv.Key, ["Rank"] = kv.Value }).ToList();
        tag["RecentBossVictoryKeys"] = recentBossVictories.ToList();
        tag["MaterialRotationSeed"] = RotationSeed;
        tag["CannotStockV1"] = Stock.Slots.Select(s => new TagCompound {
            ["Boss"] = s.BossKey, ["Tier"] = s.Tier, ["Item"] = ItemIO.Save(CreateShopItem(s))
        }).ToList();
    }

    public override void LoadWorldData(TagCompound tag) {
        if (tag.ContainsKey("ShopVictories")) {
            migrateSlots = false;
            foreach (var v in tag.GetList<TagCompound>("ShopVictories")) {
                string oldKey = v.GetString("Key"), key = order.Canonical(oldKey);
                float saved = v.GetFloat("Rank"), rank = order.Ranks.GetValueOrDefault(key, saved);
                migrateSlots |= key != oldKey || rank != saved;
                wins[key] = rank;
            }
            if (tag.ContainsKey("RecentBossVictoryKeys")) {
                foreach (string key in tag.GetList<string>("RecentBossVictoryKeys")) {
                    string canonical = order.Canonical(key);
                    if (wins.ContainsKey(canonical) && !recentBossVictories.Contains(canonical))
                        recentBossVictories.Add(canonical);
                }
                if (recentBossVictories.Count > CannotWaves.WaveCount)
                    recentBossVictories.RemoveRange(0, recentBossVictories.Count - CannotWaves.WaveCount);
            }
            else {
                // Older saves tracked defeated bosses but did not explicitly keep their order.
                // Preserve the serialized win order as the best available estimate.
                recentBossVictories.AddRange(wins.Keys.TakeLast(CannotWaves.WaveCount));
            }
            RotationSeed = tag.GetInt("MaterialRotationSeed");
        }
        if (!tag.ContainsKey("CannotStockV1")) return;
        foreach (var entry in tag.GetList<TagCompound>("CannotStockV1")) {
            int tier = Math.Clamp(entry.GetInt("Tier"), 1, 5);
            Stock.Slots.Add(new(order.Canonical(entry.GetString("Boss")), tier, ItemIO.Load(entry.GetCompound("Item")).type));
        }
    }

    public override void NetSend(BinaryWriter writer) {
        writer.Write(RotationSeed);
        writer.Write(wins.Count);
        foreach (var (key, rank) in wins) { writer.Write(key); writer.Write(rank); }
        writer.Write((byte)recentBossVictories.Count);
        foreach (string key in recentBossVictories) writer.Write(key);
        writer.Write(Stock.Slots.Count);
        foreach (var slot in Stock.Slots) {
            writer.Write(slot.BossKey);
            writer.Write((byte)slot.Tier);
            writer.Write(slot.ItemType);
        }
    }

    public override void NetReceive(BinaryReader reader) {
        Stock = new();
        RotationSeed = reader.ReadInt32();
        wins.Clear();
        int victories = reader.ReadInt32();
        for (int i = 0; i < victories; i++) wins[reader.ReadString()] = reader.ReadSingle();
        recentBossVictories.Clear();
        int recentCount = reader.ReadByte();
        for (int i = 0; i < recentCount; i++) recentBossVictories.Add(reader.ReadString());
        int count = reader.ReadInt32();
        for (int i = 0; i < count; i++)
            Stock.Slots.Add(new(reader.ReadString(), reader.ReadByte(), reader.ReadInt32()));
        NPCShopSystem.CannotShopItems = BuildInventory();
    }

    public override void PreUpdateWorld() {
        if (Main.netMode == NetmodeID.MultiplayerClient) return;
        if (migrateSlots) {
            migrateSlots = false;
            foreach (var slot in Stock.Slots) wins.TryAdd(slot.BossKey, RankOf(slot.BossKey, slot.Tier));
            // Reassign old slot tiers using actual boss order. Keep an item's identity when its price tier stayed the same.
            foreach (var key in wins.Keys.ToArray()) Stock.RecordVictory(key, ShopBossOrder.RelicTier(wins[key]), PickItem, false);
            ImportLegacyVictories();
        }
        if (stockChanged || Main.GameUpdateCount % 60 == 0) {
            foreach (var entry in order.Entries) {
                // These two bosses share one vanilla flag. Only a confirmed kill distinguishes them.
                if (!ShopBossOrder.IsEvil(entry.Key) && !wins.ContainsKey(entry.Key) && entry.Downed())
                    RecordVictory(entry.Key);
            }
        }
        if (!stockChanged) return;
        stockChanged = false;
        NPCShopSystem.TryUpdateCannotShop(Mod, true);
        if (Main.netMode == NetmodeID.Server) NetMessage.SendData(MessageID.WorldData);
    }

    private float RankOf(string key, int fallbackTier) => order.Ranks.TryGetValue(key, out float rank) ? rank : fallbackTier switch {
        >= 5 => 14.5f, 4 => NPC.downedGolemBoss ? 13.5f : 12.5f, 3 => NPC.downedMechBoss1 && NPC.downedMechBoss2 && NPC.downedMechBoss3 ? 11.5f : 7.5f, _ => NPC.downedBoss1 || fallbackTier == 2 ? 2.5f : 1f
    };

    public void RecordVictory(string key, int minimumTier = 1) {
        if (Main.netMode == NetmodeID.MultiplayerClient) return;
        key = order.Canonical(key);
        if (!wins.TryGetValue(key, out float rank)) {
            rank = RankOf(key, Math.Max(CurrentTier, minimumTier));
            wins.Add(key, rank);
            recentBossVictories.Remove(key);
            recentBossVictories.Add(key);
            if (recentBossVictories.Count > CannotWaves.WaveCount)
                recentBossVictories.RemoveAt(0);
        }
        Stock.RecordVictory(key, ShopBossOrder.RelicTier(rank), PickItem);
        stockChanged = true;
    }

    internal bool HandleChecklistKill(NPC npc) {
        if (!order.ByNpc.TryGetValue(npc.type, out var entry)) return order.ListedNonBosses.Contains(npc.type);
        if (ShopBossOrder.IsEvil(entry.Key)) return false;
        // Multipart encounters publish their victory flag only when the encounter is complete.
        if (entry.Downed() && (!wins.ContainsKey(entry.Key) || npc.boss && !Main.npc.Any(n => n.active && n.life > 0
            && n.whoAmI != npc.whoAmI && order.ByNpc.GetValueOrDefault(n.type) == entry))) RecordVictory(entry.Key);
        else stockChanged = true;
        return true;
    }

    public void RefreshOnCannotDeath() {
        if (Main.netMode == NetmodeID.MultiplayerClient || !Stock.Unlocked) return;
        Stock.RerollAll(PickItem);
        stockChanged = true;
    }

    private static int PickItem(int tier, HashSet<int> used, int previous) {
        string ns = "ArknightsMod.Content.Items.Accessories.Rogue.Rarity_l" + (tier <= 2 ? tier : tier <= 4 ? 3 : 4);
        var pool = ModContent.GetContent<ModItem>()
            .Where(i => i.GetType().Namespace == ns && (tier is not (3 or 4) || Price12Items.Contains(i.Name) == (tier == 4)))
            .Select(i => i.Type).ToList();
        var available = pool.Where(t => !used.Contains(t) && t != previous).ToList();
        if (available.Count == 0) available = pool.Where(t => !used.Contains(t)).ToList();
        if (available.Count == 0) available = pool;
        return available.Count == 0 ? 0 : available[Main.rand.Next(available.Count)];
    }

    private static Item CreateShopItem(CannotStockLedger.Slot slot) => new(slot.ItemType) {
        shopSpecialCurrency = ArknightsMod.OriginiumIngotCurrencyId,
        value = CannotStockLedger.Prices[slot.Tier] * 50000
    };

    public List<Item> BuildInventory() => Stock.Slots.Where(s => s.ItemType > 0)
        .OrderBy(s => s.Tier).Select(CreateShopItem).ToList();

    private void ImportLegacyVictories() {
        // Old saves contain victory flags, but no kill order. Use normal progression for migration only.
        var victories = new (bool downed, string key, int tier)[] {
            (NPC.downedSlimeKing, "Terraria/KingSlime", 2), (NPC.downedBoss1, "Terraria/EyeofCthulhu", 2),
            (NPC.downedBoss2, WorldGen.crimson ? "Terraria/BrainofCthulhu" : "Terraria/EaterofWorlds", 2),
            (NPC.downedQueenBee, "Terraria/QueenBee", 2),
            (NPC.downedDeerclops, "Terraria/Deerclops", 2),
            (DownedBossSystem.DownedPompeii, "ArknightsMod/Pompeii", 2),
            (DownedBossSystem.DownedTheFirstToTalk, "ArknightsMod/TheFirstToTalk", 2),
            (NPC.downedBoss3, "Terraria/SkeletronHead", 3),
            (DownedBossSystem.DownedW, "ArknightsMod/WBoss", 3),
            (DownedBossSystem.DownedFaustAndMephisto, "ArknightsMod/FaustAndMephisto", 3),
            (Main.hardMode, "Terraria/WallofFlesh", 3), (NPC.downedQueenSlime, "Terraria/QueenSlimeBoss", 3),
            (NPC.downedMechBoss1, "Terraria/TheDestroyer", 3), (NPC.downedMechBoss2, "Terraria/Twins", 3),
            (NPC.downedMechBoss3, "Terraria/SkeletronPrime", 3),
            (DownedBossSystem.DownedFrostNova, "ArknightsMod/FrostNova", 3),
            (DownedBossSystem.DownedAACT, "ArknightsMod/AACT", 3),
            (DownedBossSystem.DownedEvolution, "ArknightsMod/Evolution", 3),
            (NPC.downedPlantBoss, "Terraria/Plantera", 4), (NPC.downedGolemBoss, "Terraria/Golem", 4),
            (DownedBossSystem.DownedMaterialistAntagonizer, "ArknightsMod/MaterialistAntagonizer", 4),
            (NPC.downedEmpressOfLight, "Terraria/HallowBoss", 4),
            (NPC.downedFishron, "Terraria/DukeFishron", 5), (NPC.downedAncientCultist, "Terraria/CultistBoss", 5),
            (Terraria.GameContent.Events.DD2Event.DownedInvasionT3, "Terraria/DD2Betsy", 5),
            (Content.NPCs.Enemy.Isharmla.IsharmlaWorld.Downed, "ArknightsMod/Isharmla", 5),
            (NPC.downedMoonlord, "Terraria/MoonLordCore", 5)
        };
        foreach (var v in victories)
            if (v.downed && !wins.ContainsKey(v.key) && (!ShopBossOrder.IsEvil(v.key) || !wins.Keys.Any(ShopBossOrder.IsEvil)))
                RecordVictory(v.key, v.tier);
    }
}

public class CannotBossVictoryTracker : GlobalNPC
{
    public override void OnKill(NPC npc) {
        if (Main.netMode == NetmodeID.MultiplayerClient) return;
        if (npc.type is NPCID.TheDestroyerBody or NPCID.TheDestroyerTail or NPCID.SkeletronHand or NPCID.PrimeCannon or NPCID.PrimeLaser
            or NPCID.PrimeSaw or NPCID.PrimeVice or NPCID.GolemHead or NPCID.GolemHeadFree or NPCID.GolemFistLeft or NPCID.GolemFistRight
            or NPCID.WallofFleshEye or NPCID.MoonLordHead or NPCID.MoonLordHand) return;
        if (CannotProgressionSystem.Instance.HandleChecklistKill(npc)) return;
        string key;
        int minimumTier = 1;
        if (npc.type is NPCID.EaterofWorldsHead or NPCID.EaterofWorldsBody or NPCID.EaterofWorldsTail) {
            if (Main.npc.Any(n => n.active && n.whoAmI != npc.whoAmI && n.life > 0 &&
                n.type is NPCID.EaterofWorldsHead or NPCID.EaterofWorldsBody or NPCID.EaterofWorldsTail)) return;
            key = "Terraria/EaterofWorlds";
        }
        else if (npc.type is NPCID.Retinazer or NPCID.Spazmatism) {
            if (Main.npc.Any(n => n.active && n.whoAmI != npc.whoAmI && n.life > 0 && n.type is NPCID.Retinazer or NPCID.Spazmatism)) return;
            key = "Terraria/Twins";
        }
        else {
            if (!npc.boss || npc.realLife >= 0 && npc.realLife != npc.whoAmI) return;
            if (npc.type == NPCID.BrainofCthulhu) key = "Terraria/BrainofCthulhu";
            else if (npc.ModNPC?.Name is "Faust" or "Mephisto") {
                if (Main.npc.Any(n => n.active && n.whoAmI != npc.whoAmI && n.life > 0 && n.ModNPC?.Name is "Faust" or "Mephisto")) return;
                key = "ArknightsMod/FaustAndMephisto";
            }
            else key = npc.ModNPC?.FullName ?? "Terraria/" + NPCID.Search.GetName(npc.type);
        }
        if (npc.type == NPCID.SkeletronHead) minimumTier = 3;
        if (npc.type == NPCID.Plantera) minimumTier = 4;
        if (npc.type == NPCID.DukeFishron) minimumTier = 5;
        CannotProgressionSystem.Instance.RecordVictory(key, minimumTier);
    }
}
