using System;
using System.Collections.Generic;
using System.IO;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace ArknightsMod.Content.NPCs.Enemy.FurnaceFinale;

public sealed class FurnaceWorld : ModSystem
{
    internal static bool Downed;
    public override void ClearWorld() => Downed = false;
    public override void SaveWorldData(TagCompound tag)
    {
        if (Downed) tag[nameof(FurnaceAmiya)] = true;
    }
    public override void LoadWorldData(TagCompound tag) => Downed = tag.ContainsKey(nameof(FurnaceAmiya));
    public override void NetSend(BinaryWriter writer) => writer.Write(Downed);
    public override void NetReceive(BinaryReader reader) => Downed = reader.ReadBoolean();

    public override void PostSetupContent()
    {
        if (ModLoader.TryGetMod("BossChecklist", out Mod checklist))
            checklist.Call("LogBoss", Mod, nameof(FurnaceAmiya), 13.5f, (Func<bool>)(() => Downed),
                new List<int> { ModContent.NPCType<FurnaceAmiya>() },
                new Dictionary<string, object> {
                    ["spawnItems"] = new List<int> { ModContent.ItemType<FurnaceInvocation>() },
                    ["spawnInfo"] = Language.GetText("Mods.ArknightsMod.NPCs.FurnaceAmiya.BossChecklistIntegration.SpawnInfo")
                });
    }
}

public sealed class FurnaceInvocation : ModItem
{
    public override void SetStaticDefaults()
    {
        Item.ResearchUnlockCount = 1;
        ItemID.Sets.SortingPriorityBossSpawns[Type] = 14;
    }

    public override void SetDefaults()
    {
        Item.width = 34;
        Item.height = 38;
        Item.rare = ItemRarityID.Yellow;
        Item.maxStack = 1;
        Item.useTime = Item.useAnimation = 32;
        Item.useStyle = ItemUseStyleID.HoldUp;
        Item.consumable = false;
    }

    public override bool CanUseItem(Player player) => NPC.downedGolemBoss && !Main.dayTime &&
        !NPC.AnyNPCs(ModContent.NPCType<FurnaceAmiya>()) && FurnaceAmiya.TrySpawn(player, out _);

    public override bool? UseItem(Player player)
    {
        if (!CanUseItem(player)) return false;
        if (player.whoAmI != Main.myPlayer) return true;
        int type = ModContent.NPCType<FurnaceAmiya>();
        if (Main.netMode == NetmodeID.MultiplayerClient)
            NetMessage.SendData(MessageID.SpawnBossUseLicenseStartEvent, number: player.whoAmI, number2: type);
        else
            NPC.SpawnOnPlayer(player.whoAmI, type);
        return true;
    }

    public override void AddRecipes() => CreateRecipe().AddIngredient(ItemID.Book)
        .AddIngredient(ItemID.BeetleHusk, 2).AddIngredient(ItemID.SoulofNight, 6)
        .AddTile(TileID.MythrilAnvil).AddCondition(Condition.DownedGolem).Register();
}

public sealed class EmberBookmark : ModItem
{
    public override void SetDefaults()
    {
        Item.width = 20;
        Item.height = 34;
        Item.accessory = true;
        Item.rare = ItemRarityID.Yellow;
        Item.value = Item.sellPrice(gold: 6);
        Item.defense = 4;
    }

    public override void UpdateAccessory(Player player, bool hideVisual)
    {
        player.GetDamage(DamageClass.Generic) += .06f;
        if (player.velocity.LengthSquared() < .1f) player.statDefense += 8;
    }
}
