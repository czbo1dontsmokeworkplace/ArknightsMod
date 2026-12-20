using System.Collections.Generic;
using ArknightsMod.Common.Configs;
using Terraria.ModLoader;

namespace ArknightsMod.Common;

// Absolute unprefixed damage. No world or target state enters a panel.
// Stage availability remains owned by the item. A single value also covers boss drops.
internal readonly record struct WeaponPanel(int Base, int First = 0, int Second = 0, int Pierce = 0)
{
    internal int At(int stage) => stage >= 2 && Second > 0 ? Second : stage >= 1 && First > 0 ? First : Base;
}

internal static class WeaponPanels
{
    internal static bool TryGet(ModItem item, out WeaponPanel panel) =>
        Values.TryGetValue(item.Name, out panel) && ModContent.GetInstance<WeaponStatOverrideConfig>().UseGlobalWeaponStats;

    // Some secondary attacks apply their own class modifier to the raw item damage.
    // Add the same promotion delta once, leaving prefixes and their skill ratios intact.
    internal static int BaseDamage(Terraria.Item item)
    {
        if (item.ModItem is Content.Items.Weapons.UpgradeWeaponBase weapon &&
            weapon.EliteStage > 0 && TryGet(weapon, out var panel))
            return item.damage + panel.At(weapon.EliteStage) - panel.Base;

        return item.damage;
    }

    // These take precedence over the legacy Damage entries while the global option is enabled.
    internal static readonly Dictionary<string, WeaponPanel> Values = new()
    {
        // 首个首领前
        ["ArtsTyrant"] = new(3),  // 艺术暴君 [伊冯]
        ["BeagleWeapon"] = new(27, 34),  // 剑盾 [米格鲁]
        ["BeehunterSprintFists1218"] = new(10, 12, 13),  // 猎蜂竞速拳套
        ["ChongyueFistSeal1218"] = new(7, 8, 9, Pierce: 12),  // 重岳宗师拳印
        ["CutterBlades"] = new(6, 7, 8, Pierce: 15),  // 双刃 [刻刀]
        ["DurinWand"] = new(17, 22),  // 法杖 [杜林]
        ["IndraFistBlades1218"] = new(14, 16, 18),  // 因陀罗拳刃
        ["MelanthasSword"] = new(33, 40),  // 制式长剑 [玫兰莎]
        ["MidnightSword"] = new(37, 43),  // 夜色长剑 [月见夜]
        ["MountainGauntlets1218"] = new(16, 18, 21),  // 山重拳护手
        ["MousseGlove"] = new(40, 51, 62),  // 手套 [慕斯]
        ["NoirShield"] = new(38, 48),  // 盾 [黑角]
        ["PlumePike"] = new(26, 31),  // 戈 [翎羽]
        ["QuartzGreatsword"] = new(17, 20, 22),  // 重剑 [石英]
        ["RangersBow"] = new(11, 16),  // 弓 [巡林者]
        ["StarryBeach"] = new(11),  // 沧溟星梦
        ["StewardStaff"] = new(17, 22),  // 法杖 [史都华德]
        ["VanillaAxe"] = new(31, 36),  // 巨斧 [香草]
        ["WildWanderer"] = new(15),  // 迷失荒野
        ["YatoKatana"] = new(25, 30),  // 武士刀 [夜刀]
        ["_12FWand"] = new(103, 129),  // 法杖 [12F]
        // 邪恶首领后
        ["AdnachielCrossbow"] = new(36, 46),  // 弩 [安德切尔]
        ["ArtsBlade"] = new(50),  // 剑 [德克萨斯]
        ["BasaltBreaker"] = new(15),  // 熔壳碎锋
        ["BasaltBrood"] = new(11, Pierce: 19),  // 熔岩育巢
        ["BeanstalkOrb"] = new(77, 101, 125),  // 法球 [豆苗]
        ["BeehunterBag"] = new(30, 34, 38),  // 棒球棍 [蛇屠箱]
        ["BibeakSword"] = new(7, 8, 9, Pierce: 26),  // 羽剑 [柏喙]
        ["BubbleMaul"] = new(76, 90, 105),  // 冲撞重槌 [泡泡]
        ["CalderaBellows"] = new(11),  // 火山风箱
        ["CardiWeapon"] = new(33, 42),  // 盾牌 [卡缇]
        ["CinderTestament"] = new(47),  // 炼狱余烬录
        ["ClosureScanGun"] = new(41, 51, 61),  // 工程部特制扫描枪 [可露希尔]
        ["CuoraWeapon"] = new(34, 42),  // 盾牌 [蛇屠箱]
        ["DN_Weapon"] = new(34, 42),  // 剑盾 [坚雷]
        ["DeepcolorSketch"] = new(50, 62),  // 速写 [深海色]
        ["DobermannWhip"] = new(44, 52, 59),  // 鞭子 [杜宾]
        ["EstelleGlove"] = new(26, 30, 34),  // 手套 [艾丝黛尔]
        ["EthanYoyo"] = new(36, 40, 45),  // 悠悠球 [伊桑]
        ["FangSpear"] = new(50),  // 长枪 [芬]
        ["FirewhistleLauncher"] = new(49, 61, 73),  // 榴弹炮盾 [火哨]
        ["GravelDualBlades"] = new(4, 5, 6, Pierce: 26),  // 双刀 [砾]
        ["HongdouLance"] = new(8, 9, 11, Pierce: 24),  // 长枪 [红豆]
        ["KroosCrossbow"] = new(15, 20, Pierce: 5),  // 弩 [克洛丝]
        ["Lava_Dagger"] = new(19, 25, Pierce: 23),  // 匕首 [炎熔]
        ["MatterhornBlade"] = new(28, 34, 41),  // 山岳剑盾 [角峰]
        ["MeteorBow"] = new(17, 22, 27),  // 弓 [流星]
        ["MyrtleStandard"] = new(50, 58, 67),  // 长柄军旗 [桃金娘]
        ["OddaHammer"] = new(13, 15, 17),  // 奥达的锻锤
        ["OrchidUmbrellla"] = new(96),  // 伞 [梓兰]
        ["PompeiiVulcaniteLance"] = new(25, Pierce: 14),  // 火山之矛
        ["RopeClaw"] = new(36, 45, 54),  // 钩爪 [暗锁]
        ["SceneCamera"] = new(12, 23, Pierce: 22),  // 摄像机 [稀音]
        ["Shirayuki_Shuriken"] = new(116, 146),  // 手里剑 [白雪]
        ["SkadisGreatsword"] = new(38, 44, 48),  // 巨剑 [斯卡蒂]
        ["ValarqvinWeapon"] = new(37, 43),  // 法杖 [凛视]
        // 骷髅王后
        ["AmbrielRifle"] = new(70, 85, 100),  // 远射步枪 [安比尔]
        ["CaperDisc"] = new(27, 31, 35),  // 跃跃·兔耳回旋刃
        ["CatapultLauncher"] = new(84, 102),  // 榴弹发射器 [空爆]
        ["ClickStaff"] = new(33, 36, 38),  // 取景法杖 [卡达]
        ["EarthspiritWand"] = new(86, 100, 114),  // 法杖 [地灵]
        ["FrostleafAxe"] = new(50, 58, 65),  // 巨斧 [霜叶]
        ["IndigoStaff"] = new(34, 41, 48),  // 灯塔法杖 [深靛]
        ["JessicaGun"] = new(42, 50, 59),  // 枪 [杰西卡]
        ["LutonHammer"] = new(74, 88, 110),  // 铸铁重锤 [露托]
        ["PineconeNailgun"] = new(3, 4, 5, Pierce: 23),  // 射钉枪 [松果]
        ["PuddingStaff"] = new(21, 26, 31, Pierce: 19),  // 电磁法杖 [布丁]
        ["SpecterBoneSaw"] = new(8, 10, 11, Pierce: 27),  // 圆锯 [幽灵鲨]
        // 困难模式初期
        ["AndreanaRifle"] = new(82, 106, 129),  // 墨色铳 [安哲拉]
        ["AsbestosBlade"] = new(89, 112, 135),  // 热障剑盾 [石棉]
        ["AshlockLauncher"] = new(75, 87, 99),  // 攻城炮盾 [灰毫]
        ["AuroraAxe"] = new(78, 97, 116),  // 冰原战斧 [极光]
        ["BasslineBlade"] = new(66, 83, 100),  // 共鸣剑盾 [响石]
        ["BeeswaxStaff"] = new(620, 717, 814),  // 守砂法杖 [蜜蜡]
        ["BisonShield"] = new(110, 142, 173),  // 坚盾 [拜松]
        ["BlitzPistol"] = new(74, 92, 111),  // 闪击枪盾 [闪击]
        ["Blueberry"] = new(70),  // 蓝莓 [缄默德克萨斯]
        ["CementMaul"] = new(120, 150, 181),  // 基岩重槌 [洋灰]
        ["CliffheartClimbingChain"] = new(150, 190, 231),  // 崖心登山锁链
        ["ColdshotHunter"] = new(89, 114, 138),  // 冰酿·猎枪
        ["ContrailLauncher"] = new(81, 99, 117),  // 云迹·飞翎铳
        ["CorroserumFlamethrower"] = new(10, 12, 15, Pierce: 29),  // 净浊喷火器 [蚀清]
        ["CrazelyseonCeaselessGnawing"] = new(22, Pierce: 13),  // 无尽吞噬
        ["CrazelyseonReaver"] = new(32),  // 冥界撕裂
        ["CrazelyseonSingularity"] = new(31),  // 暗星
        ["CrazelyseonVoidpiercer"] = new(229),  // 夜晶聚星炮
        ["CrazelyseonVortex"] = new(18, Pierce: 42),  // 幽再之涡
        ["CroissantHammer"] = new(77, 97, 117),  // 重锤与盾 [可颂]
        ["CzernyBlade"] = new(82, 104, 125),  // 奏鸣剑盾 [车尔尼]
        ["ElysiumStandard"] = new(99, 117, 135),  // 长柄军旗 [极境]
        ["ExecutorShotgun"] = new(1, 2, 3),  // 霰弹枪 [送葬人]
        ["GitanoOrb"] = new(134, 156, 199),  // 水晶球 [远山]
        ["GnosisCryoStaff"] = new(106, 134, 161),  // 灵知的低温法杖
        ["GraniLance"] = new(33, 40, 48),  // 折叠骑枪 [格拉尼]
        ["GreyyBeacon"] = new(100, 118, 137),  // 承曦格雷伊·雷电发射器
        ["HarmonieStaff"] = new(39, 45, 51),  // 协奏法杖 [和弦]
        ["HazeMagicBook"] = new(30, 34, 39),  // 法杖 [夜烟]
        ["HeavyrainBlade"] = new(105, 128, 158),  // 雨幕剑盾 [暴雨]
        ["HumusScythe"] = new(89, 106, 124),  // 休谟斯的切割镰
        ["KroosAlterCrossbow"] = new(7, 11, Pierce: 36),  // 弩 [寒芒克洛丝]
        ["LapplandSwords"] = new(90, 106, 123),  // 狼魂双剑 [拉普兰德]
        ["LiskarmPistol"] = new(62, 77, 92),  // 电击手枪与盾 [雷蛇]
        ["LupineScarlet"] = new(119),  // 狼之绯 [洛茜]
        ["MataimaruGlaive"] = new(59, 70, 80),  // 薙刀 [缠丸]
        ["PhilaeBlade"] = new(77, 105, 141),  // 苇影剑盾 [菲莱]
        ["PlatinumBow"] = new(36, 44, 51),  // 逐星弓 [白金]
        ["RedDagger"] = new(10, 12, 13, Pierce: 29),  // 匕首 [红]
        ["RobinSnare"] = new(66, 81, 96),  // 罗宾·夹子
        ["ShalemBlade"] = new(55, 66, 77),  // 暮色剑盾 [暮落]
        ["ShawAxe"] = new(163, 202, 242),  // 消防斧与水炮 [阿消]
        ["TecnoPuppetController"] = new(135, 172, 209),  // 特克诺的提线木偶操控器
        ["TequilaLiberationBlade"] = new(178, 216, 253),  // 蓄势长刀
        ["TippiSprayer"] = new(82, 103, 124),  // 蒂比·喷绘枪
        ["Tragodia"] = new(111, 138, 166),  // 权杖 [酒神]
        ["UnderflowBlade"] = new(61, 83, 105),  // 裂潮剑盾 [裂响]
        ["UtageKatana"] = new(50, 56, 63),  // 太刀 [宴]
        ["VodfoxCursedDoll"] = new(112, 143, 174),  // 巫恋的诅咒娃娃
        ["Vulcan_Weapon"] = new(105, 130, 155),  // 锤盾 [火神]
        ["WindChimesHeavyBlade"] = new(46, 54, 61),  // 重刀 [铎铃]
        ["ZimaFuryHammer"] = new(27, 30, 34),  // 怒潮凛冬的震地锤
        // 部分机械首领后
        ["AbsintheStaff"] = new(40, 44, 49),  // 执法法杖 [苦艾]
        ["AstraSword"] = new(79, 92),  // 星辉剑 [星极]
        ["BlackIceCoffin"] = new(70),  // 黑冰镇棺
        ["BlazeGreatsword"] = new(32, 36, 40),  // 链锯大剑 [煌]
        ["BrigidDisc"] = new(29, 34, 39),  // 水灯心·水泽回旋刃
        ["CarnelianStaff"] = new(221, 267, 313),  // 赤砂法杖 [卡涅利安]
        ["CatastropheSalvo"] = new(72),  // 榴霰弹
        ["DarkChocolate"] = new(80),  // 黑巧 [缄默德克萨斯]
        ["ExtractionDirective"] = new(35),  // 逆牵战矛
        ["FEaterGauntlets"] = new(182, 226, 269),  // 铁掌动力拳套
        ["FrostNovaWhiteoutShotgun"] = new(31, Pierce: 36),  // 白障霰弹枪
        ["GreyThroatCrossbow"] = new(25, 31, 37),  // 飞羽弩 [灰喉]
        ["HarbingerGuillotine"] = new(5, Pierce: 55),  // 邪兆裁断
        ["IreneSaber"] = new(20, 22, 25, Pierce: 17),  // 审判佩剑 [艾丽妮]
        ["JacintStandard"] = new(96, 114, 132),  // 长柄军旗 [嘉辛塔]
        ["LeiziStaff"] = new(29, 34, 38),  // 雷法杖 [惊蛰]
        ["LeonhardtStaff"] = new(40, 48, 56, Pierce: 19),  // 法杖 [莱恩哈特]
        ["MelaniteCrossbow"] = new(93, 110, 126),  // 螺旋重弩 [玫拉]
        ["RockrockStaff"] = new(14, 16, 19, Pierce: 55),  // 涡轮法杖 [洛洛]
        ["RosmontisSwordShield"] = new(70, 87),  // 迷迭香的剑盾
        ["ScarletMeson"] = new(57),  // 猩红介子炮
        ["SnowhunterRepeater"] = new(71, 85, 99),  // 雪猎·风雪连弩
        ["ToddifonsBallista"] = new(167, 228, 290),  // 熔泉·破城重弩
        ["UrsusArtilleryLink"] = new(38),  // 乌萨斯单兵迫击阵地
        ["WinterScar"] = new(92),  // 冬痕
        ["WulfenCharge"] = new(73, 90, 107),  // 钼铅·矿石“杀手”
        ["YetiChime"] = new(10),  // 雪祀风铃
        ["YetiSnowGrenade"] = new(62),  // 雪怪冰弹
        // 三机械后
        ["DragonbloodLongblade"] = new(62),  // 血之契
        ["EnforcerImpactGun"] = new(190, 237, 284),  // 见行者冲击铳
        ["ExusiaiVector"] = new(4, 7, Pierce: 100),  // KRISS-"Vector" [能天使]
        ["HaakDartPistol"] = new(116, 142, 168),  // 阿的注射手枪
        ["NestOfLife"] = new(112),  // 生之巢
        ["NightmareStaff"] = new(51, 58, 66),  // 梦境法杖 [夜魔]
        ["OriginSever"] = new(36, Pierce: 31),  // 起源斩
        ["RushingEnd"] = new(26),  // 血光之灾
        ["SaintBell"] = new(131, 155),  // 铃铛 [初雪]
        ["SnowsantCaptureNet"] = new(219, 270, 322),  // 雪雉伸缩式捕网器
        ["TerminusLight"] = new(56, Pierce: 21),  // 终末光
        ["WildManeLance"] = new(39, 46, 52, Pierce: 15),  // 冲锋骑枪 [野鬃]
        // 世纪之花后
        ["ArchettoBow"] = new(42, 50, 59),  // 鸣弦弓 [空弦]
        ["BluePoisonCrossbow"] = new(24, 29, 34),  // 淬毒弩 [蓝毒]
        ["BlueberryDarkChocolate"] = new(118),  // 蓝莓与黑巧 [缄默德克萨斯]
        ["ChalterWatergun"] = new(5, 7, 8, Pierce: 31),  // 高压水枪 [假日威龙陈]
        ["ChenSword_Item"] = new(190, 240),  // 赤霄 [陈]
        ["DorothyResonator"] = new(134, 168, 203),  // 多萝西·共振装置
        ["EbenholzStaff"] = new(44, 53, 62),  // 奏鸣法杖 [黑键]
        ["EunectesAxe"] = new(185, 220, 255),  // 丛林巨斧 [森蚺]
        ["EyjafjallaStaff"] = new(61, 74, 83),  // 火山法杖 [艾雅法拉]
        ["FaithMixer"] = new(68, 86, 104),  // 信仰搅拌机
        ["FighterDispatchTerminal"] = new(30),  // 无人机调度终端
        ["FirewatchRifle"] = new(215, 252, 289),  // 林间狙击弩 [守林人]
        ["FrankaRapier"] = new(155, 180, 206),  // 热熔剑 [芙兰卡]
        ["HellagurOdachi"] = new(156, 186, 217),  // 大太刀 [赫拉格]
        ["HoedererGreatsword"] = new(46, 53, 60),  // 重剑 [赫德雷]
        ["HornGrenadeLauncher"] = new(174, 220, 267),  // 榴弹炮盾 [号角]
        ["HoshigumaShield"] = new(127, 153, 179),  // 般若战盾 [星熊]
        ["IfritFlamethrower"] = new(15, 18, 21, Pierce: 55),  // 焚灭喷火器 [伊芙利特]
        ["JessicaLiberatedGun"] = new(39, 48, 58),  // 涤火枪盾 [涤火杰西卡]
        ["LaPlumaScythe"] = new(103, 122, 141),  // 羽毛笔的镰刀
        ["LinStaff"] = new(328, 394, 461),  // 琉璃法杖 [林]
        ["MaterialistEchoRifle"] = new(46),  // 空值检测器
        ["MaterialistFluxBoomerang"] = new(47),  // 电动力回旋镖
        ["MechanistGun"] = new(65, 86, 106),  // 工程枪盾 [机械师]
        ["MeteoriteCannon"] = new(538, 635, 732),  // 榴弹弩 [陨星]
        ["MiniGatling"] = new(12),  // 迷你加特林
        ["MlynarWanderersSword"] = new(298, 360, 421),  // 游侠佩剑
        ["MudrockHammer"] = new(166, 204, 241),  // 磐岩重锤 [泥岩]
        ["NarantuyaDisc"] = new(69, 86, 108),  // 娜仁图亚·恶魇回旋刃
        ["NecrassScepter"] = new(29, 32, 35),  // 复燃权杖 [死芒]
        ["NianWeapon"] = new(278, 352, 427),  // 剑盾 [年]
        ["OrbitalLaser"] = new(129),  // 轨道激光
        ["PassengerConductor"] = new(54, 67, 80),  // 电磁枢杖 [异客]
        ["PhantomDaggers"] = new(44, 52, 60),  // 镜中双刃 [傀影]
        ["PlasmaProjector"] = new(40),  // 等离子投射器
        ["ProvenceCrossbow"] = new(257, 316, 376),  // 重型弩 [普罗旺斯]
        ["RayHunter"] = new(60, 76, 96),  // 莱伊·沙地猎枪
        ["ReedFlameShadowStaff"] = new(60, 72, 89),  // 法杖 [焰影苇草]
        ["RosaHarpoon"] = new(294, 344, 415),  // 早露·缚索弩炮
        ["RotorBladeCraft"] = new(49),  // 旋刃飞行器
        ["SaileachStandard"] = new(272, 304, 336),  // 长柄军旗 [琴柳]
        ["SanbyBlade"] = new(115, 146, 178),  // 灼源剑盾 [珊比]
        ["SilverAshWeapon"] = new(94, 120),  // 手杖 [银灰]
        ["SkyfireStaff"] = new(103, 122, 141),  // 流星法杖 [天火]
        ["WisadelCannon"] = new(169),  // 祖宗发射器 [维什戴尔]
        ["YuBlade"] = new(126, 166, 207),  // 归源剑盾 [余]
        // 石巨人后
        ["BagpipeSpear"] = new(57, 68, 80, Pierce: 25),  // 破城矛 [风笛]
        ["GavialChainsaw"] = new(13, 15, 17, Pierce: 73),  // 链锯战斧 [百炼嘉维尔]
        ["GracebNeuralAxe"] = new(239, 278, 317),  // 聆音的神经斧
        ["HoolheyakWindArts"] = new(93, 114, 134),  // 御风羽饰 [霍尔海雅]
        ["HoshigumaBlazingBlade"] = new(221, 290, 379),  // 斩业战刃 [斩业星熊]
        ["MagallanController"] = new(66, 78, 90),  // 龙腾控制器 [麦哲伦]
        ["OblivionisSword"] = new(236),  // 旋律之主双剑 [丰川祥子]
        ["SchwarzBow"] = new(101, 117),  // 弩 [黑]
        ["SurtrLaevatain"] = new(92, 107),  // 莱万汀 [史尔特尔]
        ["TalulahSword"] = new(189, 252, 316),  // 焚锋长剑【塔露拉】
        // 天界柱阶段
        ["AbyssalSpine"] = new(294),  // 溟海裁刃
        ["AngelinaGravityStaff"] = new(170, 192, 201),  // 予愿安洁莉娜·重力杖
        ["AphrissaProjector"] = new(22, 26, 32, Pierce: 68),  // 折光喷射器 [谬因]
        ["FartoothRifle"] = new(639, 773, 907),  // 逐光长铳 [远牙]
        ["FiammettaHandCannon"] = new(735, 886, 1037),  // 手炮 [菲亚梅塔]
        ["FinalTideFlute"] = new(117),  // 海渊咒典
        ["GladiiaAbyssalLance"] = new(524, 664, 805),  // 歌蕾蒂娅深海长槊
        ["GoldenglowWand"] = new(45, 58, 71, Pierce: 55),  // 法杖 [澄闪]
        ["HeavensDeluge"] = new(92),  // 终潮机枪
        ["LeiziThunderbringerBlade"] = new(1250, 1585, 2080),  // 巡雷长刃
        ["MostimaStaff"] = new(1111, 1396, 1810),  // 法杖 [莫斯提马]
        ["NearlRadiantSword"] = new(212, 282, 353),  // 耀阳剑枪 [耀骑士临光]
        ["PepeHammer"] = new(99, 114, 128),  // 佩佩的时光重锤
        ["PozemkaCrossbow"] = new(16, 22, Pierce: 33),  // 弩 [鸿雪]
        ["ThornsWeapon"] = new(96, 111),  // 剑 [棘刺]
        ["TideIncarnation"] = new(399),  // 溟海化身
        ["TidebornStaff"] = new(216),  // 归潮音叉
        ["TyphonBow"] = new(500, 725, 835),  // 弓 [提丰]
        ["UlpianusAnchor"] = new(70, 82, 94),  // 船锚 [乌尔比安]
        ["WeedyNitrogenCannon"] = new(679, 858, 1037),  // 温蒂液氮炮
    };
}
