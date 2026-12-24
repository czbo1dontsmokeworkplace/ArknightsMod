using ArknightsMod.Content.Items.Material;
using Terraria;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Items.Weapons;

/// <summary>
/// 补齐共用配方模板和后续新增干员的精英材料。已有独立材料配方的武器不在这里重复登记。
/// 按产物匹配，同一武器的替代合成路径共用一套材料，不改前置、制作站和解锁条件。
/// </summary>
public sealed class OperatorWeaponMaterials : ModSystem
{
    public override void PostAddRecipes()
    {
        for (int i = 0; i < Recipe.numRecipes; i++)
        {
            Recipe recipe = Main.recipe[i];
            if (recipe.Disabled || recipe.Mod != Mod || recipe.createItem.ModItem is not UpgradeWeaponBase weapon)
                continue;

            var (primary, secondary) = Ingredients(weapon);
            if (primary != 0)
                recipe.AddIngredient(primary).AddIngredient(secondary, 2);
        }
    }

    private static (int, int) Pair<TPrimary, TSecondary>()
        where TPrimary : ArknightsMaterial where TSecondary : ArknightsMaterial =>
        (ModContent.ItemType<TPrimary>(), ModContent.ItemType<TSecondary>());

    // 使用物品内部名精确匹配。灰毫继承火哨的实现，但配方必须独立。
    private static (int, int) Ingredients(UpgradeWeaponBase weapon) => weapon.Name switch
    {
        // 3 星
        nameof(Caster.Steward.StewardStaff) => Pair<Oriron, SugarSubstitute>(),
        nameof(Guard.BladeRoutes.MidnightSword) => Pair<Oriron, Ester>(),
        nameof(Medic.AnselStaff) or
        nameof(Medic.HibiscusStaff) => Pair<Sugar, Orirock>(),
        nameof(Sniper.Catapult.CatapultLauncher) => Pair<Device, DamagedDevice>(),

        // 4 星
        nameof(Caster.Click.ClickStaff) or
        nameof(Caster.Pudding.PuddingStaff) or
        nameof(Weapons1219.ContrailLauncher) => Pair<IntegratedDevice, Device>(),
        nameof(Caster.Gitano.GitanoOrb) => Pair<RMA7012, OrirockCube>(),
        nameof(Charged.AmbrielRifle) or
        nameof(Guard.BladeRoutes.CutterBlades) or
        nameof(Guard.Reaper.HumusScythe) => Pair<Grindstone, Oriron>(),
        nameof(Defender.BubbleMaul) or
        nameof(Defender.MatterhornBlade) or
        nameof(Guard.Crusher.QuartzGreatsword) => Pair<OrirockCluster, OrirockCube>(),
        nameof(Defender.LutonHammer) => Pair<OrironCluster, Device>(),
        nameof(Guard.Brawlers1218.BeehunterSprintFists1218) or
        nameof(Vanguard.StandardBearers.MyrtleStandard) => Pair<PolyesterPack, Polyester>(),
        nameof(Guard.Frostleaf.FrostleafAxe) or
        nameof(Guard.Matoimaru.MataimaruGlaive) => Pair<Aketon, Oriron>(),
        nameof(Guard.Mousse.MousseGlove) => Pair<Aketon, Polyketon>(),
        nameof(Medic.ChestnutStaff) or
        nameof(Medic.MyrrhStaff) => Pair<SugarPack, Sugar>(),
        nameof(Medic.PerfumerStaff) or
        nameof(Medic.PurestreamStaff) => Pair<CoagulatingGel, Polyketon>(),
        nameof(Sniper.Meteor.MeteorBow) or
        nameof(Sniper.Ranged1218.CaperDisc) => Pair<OrironCluster, Polyester>(),

        // 5 星
        nameof(BlastCasters.CorroserumFlamethrower) => Pair<RefinedSolvent, CompoundCuttingFluid>(),
        nameof(Caster.CoreCasters.AbsintheStaff) or
        nameof(Charged.FirewatchRifle) or
        nameof(Defender.FirewhistleLauncher) => Pair<OptimizedDevice, RMA7012>(),
        nameof(Caster.CoreCasters.NightmareStaff) or
        nameof(Defender.ShalemBlade) => Pair<WhiteHorseKohl, Aketon>(),
        nameof(Caster.Leonhardt.LeonhardtStaff) or
        nameof(Defender.CementMaul) or
        nameof(Guard.Earthshaker.OddaHammer) => Pair<OrirockConcentration, OrironCluster>(),
        nameof(Caster.Rockrock.RockrockStaff) or
        nameof(Defender.LiskarmPistol) => Pair<RMA7024, IntegratedDevice>(),
        nameof(Caster.Skyfire.SkyfireStaff) or
        nameof(Defender.AsbestosBlade) or
        nameof(Defender.Vulcan.Vulcan_Weapon) => Pair<IncandescentAlloyBlock, IncandescentAlloy>(),
        nameof(Charged.AndreanaRifle) or
        nameof(Sniper.Branches.BluePoisonCrossbow) => Pair<RefinedSolvent, CoagulatingGel>(),
        nameof(Charged.FrankaRapier) or
        nameof(Guard.BladeRoutes.BibeakSword) or
        nameof(Guard.Brawlers1218.IndraFistBlades1218) or
        nameof(Guard.Liberator.TequilaLiberationBlade) => Pair<GrindstonePentahydrate, Grindstone>(),
        nameof(Defender.AshlockLauncher) or
        nameof(Defender.BlitzPistol) or
        nameof(Specialist.PushPull1218.CliffheartClimbingChain) or
        nameof(Specialist.PushPull1218.EnforcerImpactGun) => Pair<OrironBlock, IntegratedDevice>(),
        nameof(Defender.AuroraAxe) or
        nameof(Guard.BladeRoutes.LapplandSwords) or
        nameof(Guard.Crusher.WindChimesHeavyBlade) or
        nameof(Sniper.Branches.GreyThroatCrossbow) => Pair<OrironBlock, Aketon>(),
        nameof(Defender.BasslineBlade) or
        nameof(Defender.CzernyBlade) or
        nameof(Weapons1218.Arcana.GracebNeuralAxe) => Pair<CrystallineCircuit, CrystallineComponent>(),
        nameof(Defender.BisonShield) or
        nameof(Defender.CroissantHammer) or
        nameof(Defender.HeavyrainBlade) or
        nameof(Vanguard.Grani.GraniLance) => Pair<OrironBlock, OrirockCluster>(),
        nameof(Defender.PhilaeBlade) or
        nameof(Defender.UnderflowBlade) => Pair<TransmutedSaltAgglomerate, TransmutedSalt>(),
        nameof(Guard.Reaper.LaPlumaScythe) => Pair<KetonColloid, OrirockCluster>(),
        nameof(Medic.BreezeStaff) or
        nameof(Medic.PaprikaStaff) or
        nameof(Medic.TuyeStaff) => Pair<PolymerizedGel, CoagulatingGel>(),
        nameof(Medic.CeylonStaff) or
        nameof(Medic.WhisperainStaff) => Pair<RefinedSolvent, SemiSyntheticSolvent>(),
        nameof(Medic.HoneyberryStaff) or
        nameof(Medic.MulberryStaff) => Pair<SugarLump, SugarPack>(),
        nameof(Medic.NowellStaff) or
        nameof(Medic.PapyrusStaff) or
        nameof(Vanguard.StandardBearers.JacintStandard) or
        nameof(Vanguard.StandardBearers.WanqingStandard) => Pair<PolyesterLump, PolyesterPack>(),
        nameof(Medic.PtilopsisStaff) or
        nameof(Medic.SilenceStaff) or
        nameof(Specialist.PushPull1218.SnowsantCaptureNet) or
        nameof(Weapons1218.Arcana.TecnoPuppetController) or
        nameof(Weapons1219.GreyyBeacon) => Pair<OptimizedDevice, IntegratedDevice>(),
        nameof(Sniper.Archers.PlatinumBow) or
        nameof(Sniper.Ranged1218.BrigidDisc) or
        nameof(Vanguard.StandardBearers.ElysiumStandard) => Pair<PolyesterLump, OrironCluster>(),
        nameof(Sniper.Branches.MelaniteCrossbow) or
        nameof(Sniper.Meteorite.MeteoriteCannon) or
        nameof(Sniper.Ranged1218.ToddifonsBallista) or
        nameof(Specialist.PushPull1218.FEaterGauntlets) or
        nameof(Weapons1219.WulfenCharge) => Pair<GrindstonePentahydrate, IntegratedDevice>(),
        nameof(Sniper.Branches.ProvenceCrossbow) or
        nameof(Sniper.Ranged1218.ColdshotHunter) or
        nameof(Sniper.Ranged1218.SnowhunterRepeater) or
        nameof(Vanguard.WildMane.WildManeLance) => Pair<GrindstonePentahydrate, OrironCluster>(),
        nameof(Weapons1218.Arcana.VodfoxCursedDoll) => Pair<WhiteHorseKohl, LoxicKohl>(),
        nameof(Weapons1219.RobinSnare) or
        nameof(Weapons1219.TippiSprayer) => Pair<OptimizedDevice, PolyesterPack>(),

        // 6 星
        nameof(BlastCasters.AphrissaProjector) => Pair<CrystallineElectronicUnit, RefinedSolvent>(),
        nameof(Caster.CoreCasters.EyjafjallaStaff) => Pair<NucleicCrystalSinter, IncandescentAlloyBlock>(),
        nameof(Caster.Mostima.MostimaStaff) or
        nameof(Guard.Liberator.LeiziThunderbringerBlade) or
        nameof(Weapons1218.Arcana.GnosisCryoStaff) => Pair<BipolarNanoflake, CrystallineCircuit>(),
        nameof(Charged.FartoothRifle) or
        nameof(Sniper.Ranged1218.RayHunter) or
        nameof(Sniper.Ranged1218.RosaHarpoon) => Pair<D32Steel, GrindstonePentahydrate>(),
        nameof(Charged.NearlRadiantSword) => Pair<PolymerizationPreparation, IncandescentAlloyBlock>(),
        nameof(Defender.EunectesAxe) or
        nameof(Defender.MechanistGun) or
        nameof(Sniper.Rosmontis.RosmontisSwordShield) or
        nameof(Supporter.Magallan.MagallanController) or
        nameof(Weapons1219.DorothyResonator) => Pair<CrystallineElectronicUnit, OptimizedDevice>(),
        nameof(Defender.FaithMixer) => Pair<CrystallineElectronicUnit, ManganeseTrihydrate>(),
        nameof(Defender.HoshigumaBlazingBlade) or
        nameof(Defender.HoshigumaShield) or
        nameof(Guard.Crusher.HoedererGreatsword) or
        nameof(Guard.Liberator.MlynarWanderersSword) => Pair<D32Steel, OrironBlock>(),
        nameof(Defender.JessicaLiberatedGun) => Pair<D32Steel, OptimizedDevice>(),
        nameof(Defender.MudrockHammer) or
        nameof(Defender.YuBlade) or
        nameof(Guard.Brawlers1218.ChongyueFistSeal1218) or
        nameof(Guard.Earthshaker.PepeHammer) => Pair<NucleicCrystalSinter, OrirockConcentration>(),
        nameof(Defender.SanbyBlade) or
        nameof(Guard.BladeRoutes.IreneSaber) or
        nameof(Guard.Brawlers1218.MountainGauntlets1218) => Pair<BipolarNanoflake, OrironBlock>(),
        nameof(Guard.Crusher.UlpianusAnchor) or
        nameof(Specialist.PushPull1218.GladiiaAbyssalLance) => Pair<PolymerizationPreparation, TransmutedSaltAgglomerate>(),
        nameof(Guard.Earthshaker.ZimaFuryHammer) => Pair<D32Steel, IncandescentAlloyBlock>(),
        nameof(Guard.Talulah.TalulahSword) => Pair<PolymerizationPreparation, KetonColloid>(),
        nameof(Medic.Closure.ClosureScanGun) => Pair<CrystallineElectronicUnit, CrystallineCircuit>(),
        nameof(Medic.EyjafjallaAlterStaff) or
        nameof(Medic.NightingaleStaff) => Pair<BipolarNanoflake, PolymerizedGel>(),
        nameof(Medic.LumenStaff) => Pair<CrystallineElectronicUnit, ChiralRefractor>(),
        nameof(Medic.Mon3trCore) => Pair<NucleicCrystalSinter, CrystallineCircuit>(),
        nameof(Sniper.Archers.ArchettoBow) => Pair<PolymerizationPreparation, OrirockConcentration>(),
        nameof(Sniper.Ranged1218.NarantuyaDisc) => Pair<D32Steel, PolyesterLump>(),
        nameof(Specialist.PushPull1218.WeedyNitrogenCannon) => Pair<BipolarNanoflake, OptimizedDevice>(),
        nameof(Vanguard.StandardBearers.SaileachStandard) => Pair<PolymerizationPreparation, PolyesterLump>(),
        nameof(Weapons1218.Arcana.HaakDartPistol) => Pair<PolymerizationPreparation, RefinedSolvent>(),
        nameof(Weapons1219.AngelinaGravityStaff) => Pair<BipolarNanoflake, ChiralRefractor>(),

        _ => default
    };
}
