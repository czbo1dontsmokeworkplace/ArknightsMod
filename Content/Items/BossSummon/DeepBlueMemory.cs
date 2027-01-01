using ArknightsMod.Content.Items.Material;
using ArknightsMod.Content.NPCs.Enemy.Isharmla;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Items.BossSummon;

public sealed class DeepBlueMemory : ModItem
{
    public override void SetStaticDefaults()
    {
        Item.ResearchUnlockCount = 1;
        ItemID.Sets.SortingPriorityBossSpawns[Type] = 21;
    }

    public override void SetDefaults()
    {
        Item.width = Item.height = 40;
        Item.maxStack = 1;
        Item.rare = ItemRarityID.Red;
        Item.useStyle = ItemUseStyleID.HoldUp;
        Item.useTime = Item.useAnimation = 45;
        Item.UseSound = SoundID.Item29;
        Item.consumable = false;
    }

    public override bool CanUseItem(Player player) => player.ZoneBeach &&
        !NPC.AnyNPCs(ModContent.NPCType<Isharmla>()) && !NPC.AnyNPCs(NPCID.MoonLordCore);

    public override bool? UseItem(Player player)
    {
        if (player.whoAmI != Main.myPlayer) return true;
        if (!CanUseItem(player)) return false;
        int type = ModContent.NPCType<Isharmla>();
        if (Main.netMode == NetmodeID.MultiplayerClient)
            NetMessage.SendData(MessageID.SpawnBossUseLicenseStartEvent, number: player.whoAmI, number2: type);
        else
            NPC.SpawnOnPlayer(player.whoAmI, type);
        return true;
    }

    public override void AddRecipes() => CreateRecipe()
        .AddIngredient<CorruptedRecord>()
        .AddIngredient(ItemID.FragmentStardust, 5)
        .Register();
}
