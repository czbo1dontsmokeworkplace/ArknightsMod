using System;
using System.Collections.Generic;
using System.IO;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace ArknightsMod.Content.NPCs.Enemy.Crazelyseon;

public sealed class CrazelyseonWorld : ModSystem
{
    internal const float Progression = 19.05f;
    private const string VictoryKey = "DefeatedCrazelyseon";
    private const string RetryKey = "CrazelyseonFinaleRetry";
    private static bool downed;
    public static bool Downed
    {
        get => downed;
        internal set
        {
            downed = value;
            if (value) RetryFinale = false;
        }
    }
    internal static bool RetryFinale { get; private set; }

    // A server-side tool may only set active=false, bypassing every boss
    // callback and leaving the client simulating a lethal finale on its own.
    // This slot is transient and can only trigger a sync, never progression.
    private static int watchedSlot = -1;
    internal static void WatchFinale(int slot)
    {
        if (Main.netMode == NetmodeID.Server) watchedSlot = slot;
    }

    internal static void SyncRemoval(int slot)
    {
        if (Main.netMode != NetmodeID.Server) return;
        if (watchedSlot == slot) watchedSlot = -1;
        NetMessage.SendData(MessageID.SyncNPC, number: slot);
    }

    public override void PostUpdateNPCs()
    {
        if (watchedSlot < 0 || Main.netMode != NetmodeID.Server) return;
        if (Main.npc[watchedSlot] is { active: true, ModNPC: Crazelyseon { Attack: Crazelyseon.Move.Death } }) return;
        // If the slot has been reused, send its new occupant without altering it.
        SyncRemoval(watchedSlot);
    }

    public override void ClearWorld()
    {
        Downed = RetryFinale = false;
        watchedSlot = -1;
    }
    public override void OnWorldUnload() => ClearWorld();
    public override void SaveWorldData(TagCompound tag)
    {
        if (Downed) tag[VictoryKey] = true;
        else if (RetryFinale) tag[RetryKey] = true;
    }
    public override void LoadWorldData(TagCompound tag)
    {
        Downed = tag.GetBool(VictoryKey);
        RetryFinale = !Downed && tag.GetBool(RetryKey);
    }
    public override void NetSend(BinaryWriter writer)
    {
        writer.Write(Downed);
        writer.Write(RetryFinale);
    }
    public override void NetReceive(BinaryReader reader)
    {
        Downed = reader.ReadBoolean();
        RetryFinale = reader.ReadBoolean() && !Downed;
    }

    // An aborted attempt has no outcome. Only a real player death may arm a
    // retry. Do not consume it on summon, despawn, logout or world save.
    internal static void RecordFinaleDeath(Player player)
    {
        if (Main.netMode == NetmodeID.MultiplayerClient || Downed || RetryFinale ||
            !player.dead || player.whoAmI >= Main.maxPlayers || Main.player[player.whoAmI] != player ||
            Crazelyseon.FinaleFor(player, includeDead: true) == null) return;
        RetryFinale = true;
        if (Main.netMode == NetmodeID.Server) NetMessage.SendData(MessageID.WorldData);
    }

    internal static void MarkDowned()
    {
        if (Downed || Main.netMode == NetmodeID.MultiplayerClient) return;
        Downed = true;
        if (Main.netMode == NetmodeID.Server) NetMessage.SendData(MessageID.WorldData);
    }
    public override void PostSetupContent()
    {
        if (ModLoader.TryGetMod("BossChecklist", out Mod checklist))
            checklist.Call("LogBoss", Mod, "Crazelyseon", Progression, (Func<bool>)(() => Downed),
                new List<int> { ModContent.NPCType<Crazelyseon>() }, new Dictionary<string, object>
                {
                    ["spawnItems"] = new List<int> { ModContent.ItemType<EchoBeacon>() },
                    ["spawnInfo"] = Language.GetText("Mods.ArknightsMod.NPCs.Crazelyseon.BossChecklistIntegration.SpawnInfo")
                });
    }
}

// Suppress natural spawns worldwide, including the sky and phase transitions.
// The spawn budget is recalculated automatically once the boss disappears.
public sealed class CrazelyseonSpawns : GlobalNPC
{
    public override void EditSpawnRate(Player player, ref int spawnRate, ref int maxSpawns)
    {
        if (NPC.AnyNPCs(ModContent.NPCType<Crazelyseon>())) maxSpawns = 0;
    }
}

public sealed class EchoBeacon : ModItem
{
    public override string Texture => "Terraria/Images/Item_" + ItemID.SoulofNight;
    public override void SetStaticDefaults()
    {
        Main.RegisterItemAnimation(Type, new DrawAnimationVertical(6, 4));
        ItemID.Sets.AnimatesAsSoul[Type] = true;
        Item.ResearchUnlockCount = 1;
        ItemID.Sets.SortingPriorityBossSpawns[Type] = 19;
    }
    public override void SetDefaults()
    {
        Item.width = Item.height = 28;
        Item.rare = ItemRarityID.Red;
        Item.maxStack = 1;
        Item.consumable = false;
        Item.useTime = Item.useAnimation = 35;
        Item.useStyle = ItemUseStyleID.HoldUp;
    }
    public override bool CanUseItem(Player player) => NPC.downedMoonlord && player.ZoneOverworldHeight && !NPC.AnyNPCs(ModContent.NPCType<Crazelyseon>());
    public override bool? UseItem(Player player)
    {
        if (!CanUseItem(player)) return false;
        if (Main.myPlayer == player.whoAmI)
        {
            SoundEngine.PlaySound(SoundID.DD2_BookStaffCast with { Pitch = -.32f, Volume = .86f }, player.Center);
            int boss = ModContent.NPCType<Crazelyseon>();
            if (Main.netMode == NetmodeID.MultiplayerClient)
                NetMessage.SendData(MessageID.SpawnBossUseLicenseStartEvent, number: player.whoAmI, number2: boss);
            else NPC.SpawnOnPlayer(player.whoAmI, boss);
        }
        return true;
    }
    public override void AddRecipes() => CreateRecipe().AddIngredient(ItemID.SoulofNight, 8)
        .AddIngredient(ItemID.SoulofLight, 4).AddIngredient(ItemID.CrystalShard, 6)
        .AddIngredient(ItemID.LunarBar, 4).AddTile(TileID.LunarCraftingStation)
        .AddCondition(Condition.DownedMoonLord).Register();
}
