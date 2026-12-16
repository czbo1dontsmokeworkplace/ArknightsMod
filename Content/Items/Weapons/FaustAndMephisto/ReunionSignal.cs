using ArknightsMod.Content.NPCs.Enemy.FaustAndMephisto;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Items.Weapons.FaustAndMephisto;

public sealed class ReunionSignal : ModItem
{
    public override bool IsLoadingEnabled(Mod mod) => DuoEncounter.Enabled;
    public override string LocalizationCategory => "FaustAndMephisto.Items";
    public override string Texture => "ArknightsMod/Content/Items/Material/OriginiumShard";
    public override void SetStaticDefaults()
    {
        Item.ResearchUnlockCount = 1;
        ItemID.Sets.SortingPriorityBossSpawns[Type] = 9;
    }
    public override void SetDefaults()
    {
        Item.width = 22;
        Item.height = 22;
        Item.rare = ItemRarityID.Orange;
        Item.useStyle = ItemUseStyleID.HoldUp;
        Item.useTime = Item.useAnimation = 32;
        Item.maxStack = 1;
        Item.consumable = false;
        Item.UseSound = SoundID.Item29;
    }
    public override bool CanUseItem(Player player)
    {
        if (!DuoEncounter.Enabled || !NPC.downedBoss3 || NPC.AnyNPCs(ModContent.NPCType<Faust>()) || NPC.AnyNPCs(ModContent.NPCType<Mephisto>())) return false;
        foreach (NPC npc in Main.ActiveNPCs)
            if (npc.boss) return false;
        return DuoEncounter.CanStage(player);
    }
    public override bool? UseItem(Player player)
    {
        if (!DuoEncounter.Enabled) return false;
        if (player.whoAmI != Main.myPlayer) return true;
        int boss = ModContent.NPCType<Mephisto>();
        if (Main.netMode == NetmodeID.MultiplayerClient)
            NetMessage.SendData(MessageID.SpawnBossUseLicenseStartEvent, number: player.whoAmI, number2: boss);
        else if (Main.netMode == NetmodeID.SinglePlayer)
            NPC.SpawnOnPlayer(player.whoAmI, boss);
        return true;
    }
    public override void AddRecipes()
    {
        CreateRecipe()
            .AddIngredient(ItemID.Bone, 12)
            .AddIngredient(ItemID.FallenStar, 3)
            .AddIngredient(ItemID.Torch, 5)
            .AddTile(TileID.Anvils)
            .AddCondition(Condition.DownedSkeletron)
            .Register();
    }
}
