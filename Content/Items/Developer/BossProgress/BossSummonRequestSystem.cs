using ArknightsMod.Content.NPCs.Enemy.RoaringFlare.ImperialArtilleyCoreTargeteer;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.Chat;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Items.Developer.BossProgress;

internal sealed class BossSummonRequestSystem : ModSystem
{
    private readonly record struct RequestData(int Player, int Entry);
    private static readonly ConcurrentQueue<RequestData> Pending = new();
    private static readonly ulong[] NextRequestTick = new ulong[256];
    private static string currentName;
    private const string Locale = "Mods.ArknightsMod.BossProgress.";

    public override void OnWorldLoad() => Clear();
    public override void OnWorldUnload() => Clear();
    private static void Clear() { Pending.Clear(); Array.Clear(NextRequestTick); currentName = null; }

    internal static bool ValidEntry(int index) => index >= 0 && index < BossRegistry.Summons.Count;
    internal static bool CanRequest(Player player) => player is not null && player.active && !player.dead &&
        player.whoAmI >= 0 && player.whoAmI < Main.maxPlayers && player.HeldItem.type == ModContent.ItemType<CTRLBoss>();

    internal static void ReceiveRequest(Player player, int entry)
    {
        if (Main.netMode == NetmodeID.MultiplayerClient || !ValidEntry(entry) || !CanRequest(player)) return;
        if (Main.GameUpdateCount < NextRequestTick[player.whoAmI]) return;
        NextRequestTick[player.whoAmI] = Main.GameUpdateCount + 30;
        Pending.Enqueue(new(player.whoAmI, entry));
    }

    public override void PostUpdateNPCs()
    {
        if (Main.netMode == NetmodeID.MultiplayerClient) return;
        // Clicks and packets enqueue; world updates create the actual NPCs.
        while (Pending.TryDequeue(out RequestData request))
        {
            Player player = Main.player[request.Player];
            if (!CanRequest(player)) continue;
            BossEntry entry = BossRegistry.Summons[request.Entry];
            currentName = entry.Name;
            try { Spawn(player, entry.NpcType, entry.CalamityName); }
            catch (Exception ex)
            {
                Mod.Logger.Warn($"CTRLBoss could not summon {entry.Name}: {ex}");
                Report(player, false, "Failed", entry.Name);
            }
            finally { currentName = null; }
        }
    }

    private static void Spawn(Player player, int type, string calamityName)
    {
        if (Main.netMode == NetmodeID.MultiplayerClient) return;
        bool artillery = type == ModContent.NPCType<AACT>();
        if (AnyActive(EncounterTypes(type, calamityName)) || (artillery && NPC.AnyNPCs(ModContent.NPCType<AACTIntro>())))
        { Report(player, false, "AlreadyActive", currentName); return; }
        string biomeIssue = BiomeIssue(player, type);
        if (biomeIssue is not null) { Report(player, false, biomeIssue); return; }
        if (FreeNpcSlots() < RequiredSlots(type, calamityName))
        { Report(player, false, "NoRoom", currentName); return; }

        bool oldDay = Main.dayTime;
        double oldTime = Main.time;
        bool changeNight = oldDay && (artillery || RequiresNight(type, calamityName));
        if (changeNight) { Main.dayTime = false; Main.time = 0; }
        List<int> spawned = new();
        bool completed = false;
        try
        {
            if (type == NPCID.WallofFlesh)
            {
                NPC.SpawnWOF(player.Center);
                foreach (NPC npc in Main.ActiveNPCs)
                    if (npc.type == NPCID.WallofFlesh) { Mark(npc, player); spawned.Add(npc.whoAmI); break; }
            }
            else if (type is NPCID.Retinazer or NPCID.Spazmatism)
            {
                Add(NPCID.Retinazer, new Vector2(650, -450));
                Add(NPCID.Spazmatism, new Vector2(-650, -450));
            }
            else if (artillery) Add(ModContent.NPCType<AACTIntro>(), Vector2.Zero);
            else Add(type, SpawnOffset(type, calamityName));
            completed = spawned.Count == (type is NPCID.Retinazer or NPCID.Spazmatism ? 2 : 1);
        }
        finally
        {
            if (!completed)
            {
                foreach (int i in spawned) { Main.npc[i].active = false; Sync(i); }
                if (changeNight) { Main.dayTime = oldDay; Main.time = oldTime; }
            }
            else if (changeNight && Main.netMode == NetmodeID.Server)
                NetMessage.SendData(MessageID.WorldData);
        }
        // Publish any clock adjustment before the NPCs so clients initialize night Bosses consistently.
        if (completed) foreach (int i in spawned) Sync(i);
        Report(player, completed, completed ? changeNight ? "NightSuccess" : "Success" : "Failed", currentName);
        if (completed && !Main.dedServ) SoundEngine.PlaySound(SoundID.Roar with { Volume = 0.8f, Pitch = 0.1f }, player.Center);

        void Add(int npcType, Vector2 offset)
        {
            Vector2 position = FindSpawnPosition(player.Center + offset, IsWorm(npcType, calamityName));
            int i = NPC.NewNPC(player.GetSource_Misc("CTRLBossSummoner"), (int)position.X, (int)position.Y,
                npcType, Target: player.whoAmI);
            if (i < 0 || i >= Main.maxNPCs || !Main.npc[i].active || Main.npc[i].type != npcType) return;
            Mark(Main.npc[i], player); spawned.Add(i);
        }
    }

    private static void Mark(NPC npc, Player player)
    {
        npc.target = player.whoAmI;
        npc.timeLeft = Math.Max(npc.timeLeft, 1800);
        npc.GetGlobalNPC<CTRLBossAntiDespawnNPC>().Summoner = player.whoAmI;
        npc.netUpdate = true;
    }
    private static void Sync(int index)
    { if (Main.netMode == NetmodeID.Server) NetMessage.SendData(MessageID.SyncNPC, -1, -1, null, index); }

    internal static bool RequiresNight(int type, string name) => type is NPCID.EyeofCthulhu or NPCID.SkeletronHead or
        NPCID.TheDestroyer or NPCID.Retinazer or NPCID.Spazmatism or NPCID.SkeletronPrime ||
        name is "CalamitasClone" or "AstrumAureus" or "AstrumDeusHead";

    internal static string BiomeIssue(Player player, int type) => type switch
    {
        NPCID.WallofFlesh when !player.ZoneUnderworldHeight => "NeedUnderworld",
        NPCID.EaterofWorldsHead when !player.ZoneCorrupt => "NeedCorruption",
        NPCID.BrainofCthulhu when !player.ZoneCrimson => "NeedCrimson",
        _ => null
    };
    internal static bool IsWorm(int type, string name) => type is NPCID.EaterofWorldsHead or NPCID.TheDestroyer ||
        name is "DesertScourgeHead" or "AquaticScourgeHead" or "AstrumDeusHead" or "StormWeaverHead" or "DevourerofGodsHead" or "ThanatosHead";

    internal static Vector2 SpawnOffset(int type, string name)
    {
        if (name == "AresBody") return new Vector2(0, -1400);
        if (name == "DevourerofGodsHead") return new Vector2(0, -1600);
        if (name == "ThanatosHead") return new Vector2(0, 2100);
        if (IsWorm(type, name)) return new Vector2(400, 600);
        return new Vector2(500, -360);
    }
    internal static int RequiredSlots(int type, string name)
    {
        if (name == "AresBody") return 120;
        if (name == "DevourerofGodsHead" || name == "AstrumDeusHead") return 100;
        if (name == "ThanatosHead") return 102;
        if (IsWorm(type, name)) return 80;
        return type is NPCID.Retinazer or NPCID.Spazmatism ? 2 : 8;
    }
    internal static int[] EncounterTypes(int type, string name)
    {
        if (type is NPCID.Retinazer or NPCID.Spazmatism) return [NPCID.Retinazer, NPCID.Spazmatism];
        if (type == NPCID.EaterofWorldsHead) return [type, NPCID.EaterofWorldsBody, NPCID.EaterofWorldsTail];
        if (type == NPCID.TheDestroyer) return [type, NPCID.TheDestroyerBody, NPCID.TheDestroyerTail];
        string[] names = name switch
        {
            "AresBody" => ["AresBody", "Artemis", "Apollo", "ThanatosHead"],
            "Anahita" => ["Anahita", "Leviathan"],
            "SlimeGodCore" => ["SlimeGodCore", "CrimulanPaladin", "EbonianPaladin"],
            _ => []
        };
        List<int> result = new() { type };
        foreach (string member in names)
            if (ModContent.TryFind<ModNPC>("CalamityMod/" + member, out ModNPC npc) && !result.Contains(npc.Type)) result.Add(npc.Type);
        return result.ToArray();
    }
    internal static bool AnyActive(int[] types)
    {
        foreach (NPC npc in Main.ActiveNPCs)
            foreach (int type in types) if (npc.type == type) return true;
        return false;
    }
    internal static int FreeNpcSlots()
    {
        int free = 0;
        for (int i = 0; i < Main.maxNPCs; i++) if (!Main.npc[i].active) free++;
        return free;
    }
    private static Vector2 FindSpawnPosition(Vector2 wanted, bool throughTiles)
    {
        Vector2 safe = ClampToWorld(wanted);
        if (throughTiles) return safe;
        for (int ring = 0; ring <= 4; ring++)
            for (int side = 0; side < (ring == 0 ? 1 : 8); side++)
            {
                Vector2 point = ClampToWorld(safe + (side * MathHelper.TwoPi / 8).ToRotationVector2() * ring * 160);
                if (!Collision.SolidCollision(point - new Vector2(80), 160, 160)) return point;
            }
        return safe;
    }
    internal static Vector2 ClampToWorld(Vector2 point) => new(
        Math.Clamp(point.X, 160, Math.Max(160, Main.maxTilesX * 16 - 160)),
        Math.Clamp(point.Y, 160, Math.Max(160, Main.maxTilesY * 16 - 160)));

    private static void Report(Player player, bool success, string key, params object[] args)
    {
        Color color = success ? new Color(180, 240, 210) : Color.OrangeRed;
        if (Main.netMode == NetmodeID.Server)
            ChatHelper.SendChatMessageToClient(NetworkText.FromKey(Locale + key, args), color, player.whoAmI);
        else Main.NewText(Language.GetTextValue(Locale + key, args), color);
    }
}
