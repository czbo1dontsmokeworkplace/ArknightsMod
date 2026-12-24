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
    public static bool Downed { get; internal set; }
    public override void ClearWorld() => Downed = false;
    public override void SaveWorldData(TagCompound tag) { if (Downed) tag["DefeatedCrazelyseon"] = true; }
    public override void LoadWorldData(TagCompound tag) => Downed = tag.ContainsKey("DefeatedCrazelyseon");
    public override void NetSend(BinaryWriter writer) => writer.Write(Downed);
    public override void NetReceive(BinaryReader reader) => Downed = reader.ReadBoolean();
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
            SoundEngine.PlaySound(SoundID.Roar, player.Center);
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
