using ArknightsMod.Content.Items.BossArsenal;
using ArknightsMod.Content.NPCs.Enemy.Evolution;
using ArknightsMod.Content.Items.Evolution.Arsenal;
using Terraria;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Items.Evolution;

public sealed class EvolutionTreasureBag : ModItem
{
    public override void SetStaticDefaults()
    {
        Item.ResearchUnlockCount = 3;
        ItemID.Sets.BossBag[Type] = true;
        // Cosmetic flag: do not append developer armor.
        ItemID.Sets.PreHardmodeLikeBossBag[Type] = true;
    }
    public override void SetDefaults()
    {
        Item.width = 32; Item.height = 34;
        Item.maxStack = Item.CommonMaxStack;
        Item.consumable = true; Item.expert = true; Item.rare = ItemRarityID.Expert;
    }
    public override bool CanRightClick() => true;
    public override void ModifyItemLoot(ItemLoot itemLoot)
    {
        itemLoot.Add(BossBagWeaponPool.WithGuaranteedPick(
            ModContent.ItemType<EvolutionOrigin>(),
            ModContent.ItemType<EvolutionTerminus>(),
            ModContent.ItemType<TerminusLight>(),
            ModContent.ItemType<OriginSever>(),
            ModContent.ItemType<NestOfLife>(),
            ModContent.ItemType<RushingEnd>(),
            ModContent.ItemType<BloodstoneLongblade.DragonbloodLongblade>()));
    }
}
