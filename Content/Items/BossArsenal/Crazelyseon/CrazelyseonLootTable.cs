using Terraria;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.ModLoader;
using EchoBoss = ArknightsMod.Content.NPCs.Enemy.Crazelyseon.Crazelyseon;

namespace ArknightsMod.Content.Items.BossArsenal.Crazelyseon;

internal static class CrazelyseonLoot
{
    internal static IItemDropRule Gnawing() => ItemDropRule.Common(ModContent.ItemType<CrazelyseonCeaselessGnawing>(), 4);

    internal static int[] WeaponTypes() => new[]
    {
        ModContent.ItemType<CrazelyseonReaver>(),
        ModContent.ItemType<CrazelyseonVoidpiercer>(),
        ModContent.ItemType<CrazelyseonSingularity>(),
        ModContent.ItemType<CrazelyseonVortex>()
    };

    // Classic loot and shimmer retain their existing four-weapon route.
    internal static int[] ExpertBagWeaponTypes() =>
        [.. WeaponTypes(), ModContent.ItemType<CrazelyseonCeaselessGnawing>()];
}

public sealed class CrazelyseonRewardBag : ModItem
{
    public override string Texture => "Terraria/Images/Item_" + ItemID.KingSlimeBossBag;
    public override void SetStaticDefaults()
    {
        ItemID.Sets.BossBag[Type] = true;
        Item.ResearchUnlockCount = 3;
    }
    public override void SetDefaults()
    {
        Item.width = Item.height = 32;
        Item.maxStack = Item.CommonMaxStack;
        Item.consumable = Item.expert = true;
        Item.rare = ItemRarityID.Expert;
    }
    public override bool CanRightClick() => true;
    public override void ModifyItemLoot(ItemLoot loot)
    {
        loot.Add(BossBagWeaponPool.WithGuaranteedPick(CrazelyseonLoot.ExpertBagWeaponTypes()));
        loot.Add(ItemDropRule.CoinsBasedOnNPCValue(ModContent.NPCType<EchoBoss>()));
    }
}

public sealed class CrazelyseonLootShimmer : ModSystem
{
    public override void PostSetupContent()
    {
        int[] options = CrazelyseonLoot.WeaponTypes();
        for (int i = 0; i < options.Length; i++)
            ItemID.Sets.ShimmerTransformToItem[options[i]] = options[(i + 1) % options.Length];
    }
}
