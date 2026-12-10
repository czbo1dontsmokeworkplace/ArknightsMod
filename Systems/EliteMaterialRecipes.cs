using ArknightsMod.Content.Items.Material;
using ArknightsMod.Content.NPCs.Friendly;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Systems;

public sealed class EliteMaterialRecipes : ModSystem
{
    public override void AddRecipes() {
        var gates = new Condition[5];
        string[] names = ["Gray", "Green", "Blue", "Purple", "Gold"];
        for (int i = 1; i < gates.Length; i++) {
            int tier = i;
            gates[i] = new Condition($"Mods.ArknightsMod.CommonTooltips.EliteRecipe{names[i]}", () => Closure.IsMaterialShopUnlocked(tier));
        }
        void Add<T>(int material, int count, int second = 0, int amount = 1) where T : ArknightsMaterial {
            var item = ModContent.GetInstance<T>();
            var recipe = Recipe.Create(item.Type).AddIngredient(material, count);
            if (second > 0) recipe.AddIngredient(second, amount);
            recipe.AddTile(item.Rarity switch { 0 or 1 => TileID.WorkBenches, 2 => TileID.Anvils, _ => TileID.MythrilAnvil });
            if (item.Rarity > 0) recipe.AddCondition(gates[item.Rarity]);
            recipe.DisableDecraft().Register();
        }
        Add<Orirock>(ItemID.StoneBlock, 12);
        Add<OrironShard>(ItemID.IronOre, 3);
        Add<OrironShard>(ItemID.LeadOre, 3);
        Add<DamagedDevice>(ItemID.Gel, 4, ItemID.Wood, 3);
        Add<SugarSubstitute>(ItemID.Acorn, 3);
        Add<Diketon>(ItemID.BottledWater, 1, ItemID.Gel, 3);
        Add<Ester>(ItemID.Daybloom, 1, ItemID.Gel, 2);
        Add<OrirockCube>(ItemID.GrayBrick, 12);
        Add<Oriron>(ItemID.IronBar, 2);
        Add<Oriron>(ItemID.LeadBar, 2);
        Add<Device>(ItemID.Chain, 3, ItemID.Lens, 1);
        Add<Polyketon>(ItemID.GlowingMushroom, 3, ItemID.BottledWater, 1);
        Add<Polyester>(ItemID.Silk, 2, ItemID.Gel, 3);
        Add<Sugar>(ItemID.Pumpkin, 3, ItemID.Daybloom, 1);
        Add<ManganeseOre>(ItemID.Obsidian, 8, ItemID.Bone, 3);
        Add<Grindstone>(ItemID.Sandstone, 12, ItemID.Bone, 2);
        Add<LoxicKohl>(ItemID.Deathweed, 2, ItemID.BottledWater, 1);
        Add<RMA7012>(ItemID.MeteoriteBar, 2, ItemID.Wire, 4);
        Add<OrirockCluster>(ItemID.MarbleBlock, 12, ItemID.Obsidian, 4);
        Add<SugarPack>(ItemID.HoneyBlock, 6, ItemID.Pumpkin, 3);
        Add<PolyesterPack>(ItemID.Silk, 5, ItemID.Cobweb, 10);
        Add<CoagulatingGel>(ItemID.Gel, 15, ItemID.Hive, 3);
        Add<OrironCluster>(ItemID.Chain, 8, ItemID.Obsidian, 4);
        Add<Aketon>(ItemID.Blinkroot, 3, ItemID.BottledWater, 1);
        Add<IntegratedDevice>(ItemID.Wire, 8, ItemID.Lens, 2);
        Add<IncandescentAlloy>(ItemID.HellstoneBar, 2, ItemID.Torch, 5);
        Add<CrystallineComponent>(ItemID.Glass, 8, ItemID.Amethyst, 1);
        Add<CompoundCuttingFluid>(ItemID.SharkFin, 1, ItemID.BottledWater, 2);
        Add<TransmutedSalt>(ItemID.Coral, 3, ItemID.SandBlock, 8);
        Add<SemiSyntheticSolvent>(ItemID.Waterleaf, 2, ItemID.BottledWater, 2);
        Add<CoagulativeNodule>(ItemID.Stinger, 2, ItemID.Gel, 8);
        Add<FuscousFiber>(ItemID.Vine, 1, ItemID.Silk, 2);
        Add<AggregateCyclicene>(ItemID.Amber, 1, ItemID.Hive, 4);
        Add<ManganeseTrihydrate>(ItemID.HallowedBar, 2, ItemID.Obsidian, 8);
        Add<GrindstonePentahydrate>(ItemID.CrystalShard, 5, ItemID.Sandstone, 15);
        Add<WhiteHorseKohl>(ItemID.PixieDust, 8, ItemID.Deathweed, 2);
        Add<RMA7024>(ItemID.HallowedBar, 2, ItemID.Wire, 12);
        Add<OrirockConcentration>(ItemID.CrystalShard, 6, ItemID.PearlstoneBlock, 20);
        Add<SugarLump>(ItemID.PixieDust, 8, ItemID.HoneyBlock, 10);
        Add<PolyesterLump>(ItemID.SpiderFang, 3, ItemID.Silk, 6);
        Add<PolymerizedGel>(ItemID.CrystalShard, 4, ItemID.Gel, 20);
        Add<CyclicenePrefab>(ItemID.SoulofLight, 3, ItemID.Amber, 2);
        Add<ChiralRefractor>(ItemID.CrystalShard, 5, ItemID.Lens, 3);
        Add<OrironBlock>(ItemID.HallowedBar, 3, ItemID.Chain, 5);
        Add<KetonColloid>(ItemID.SoulofNight, 3, ItemID.Gel, 10);
        Add<OptimizedDevice>(ItemID.HallowedBar, 2, ItemID.Lens, 3);
        Add<IncandescentAlloyBlock>(ItemID.SoulofMight, 3, ItemID.HellstoneBar, 4);
        Add<CrystallineCircuit>(ItemID.CrystalShard, 5, ItemID.Wire, 10);
        Add<CuttingFluidSolution>(ItemID.SharkFin, 2, ItemID.SoulofFright, 2);
        Add<RefinedSolvent>(ItemID.SoulofSight, 2, ItemID.Waterleaf, 3);
        Add<TransmutedSaltAgglomerate>(ItemID.CrystalShard, 5, ItemID.Coral, 5);
        Add<SolidifiedFiberBoard>(ItemID.SpiderFang, 3, ItemID.RichMahogany, 15);
        Add<RephasicEnantiomer>(ItemID.Ectoplasm, 3, ItemID.CrystalShard, 10);
        Add<PolymerizationPreparation>(ItemID.ChlorophyteBar, 4, ItemID.Gel, 25);
        Add<D32Steel>(ItemID.ChlorophyteBar, 5, ItemID.HallowedBar, 3);
        Add<CrystallineElectronicUnit>(ItemID.BeetleHusk, 2, ItemID.Wire, 15);
        Add<BipolarNanoflake>(ItemID.Ectoplasm, 3, ItemID.HallowedBar, 4);
        Add<NucleicCrystalSinter>(ItemID.BeetleHusk, 2, ItemID.CrystalShard, 12);
    }
}

