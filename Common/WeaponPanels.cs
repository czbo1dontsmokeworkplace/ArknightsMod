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
        // 开局
        ["DurinWand"] = new(40, 46),  // 法杖 [杜林]
        ["NoirShield"] = new(59, 67),  // 盾 [黑角]
        ["PlumePike"] = new(35, 40),  // 戈 [翎羽]
        ["RangersBow"] = new(19, 22),  // 弓 [巡林者]
        ["VanillaAxe"] = new(47, 55),  // 巨斧 [香草]
        ["WildWanderer"] = new(10),  // 迷失荒野
        ["YatoKatana"] = new(34, 38),  // 武士刀 [夜刀]
        ["_12FWand"] = new(74, 84),  // 法杖 [12F]
        // 前期首领后
        ["AdnachielCrossbow"] = new(42, 50),  // 弩 [安德切尔]
        ["BasaltBreaker"] = new(26, Pierce: 26),  // 熔壳碎锋
        ["BasaltBrood"] = new(6, Pierce: 26),  // 熔岩育巢
        ["BeagleWeapon"] = new(64, 72),  // 剑盾 [米格鲁]
        ["BeanstalkOrb"] = new(71, 76, 82),  // 法球 [豆苗]
        ["BeehunterBag"] = new(38, 41, 43),  // 棒球棍 [蛇屠箱]
        ["BrigandsCalling"] = new(19),  // 落草 [汤汤]
        ["CalderaBellows"] = new(13, Pierce: 12),  // 火山风箱
        ["CardiWeapon"] = new(64, 72),  // 盾牌 [卡缇]
        ["CinderTestament"] = new(55),  // 炼狱余烬录
        ["DeepcolorSketch"] = new(32, 36),  // 速写 [深海色]
        ["DobermannWhip"] = new(70, 76, 82),  // 鞭子 [杜宾]
        ["EstelleGlove"] = new(44, 47, 50),  // 手套 [艾丝黛尔]
        ["FangSpear"] = new(88),  // 长枪 [芬]
        ["KroosCrossbow"] = new(17, 21, Pierce: 8),  // 弩 [克洛丝]
        ["Lava_Dagger"] = new(34, 41, Pierce: 23),  // 匕首 [炎熔]
        ["MelanthasSword"] = new(66, 74),  // 制式长剑 [玫兰莎]
        ["MidnightSword"] = new(77, 89),  // 夜色长剑 [月见夜]
        ["OrchidUmbrellla"] = new(111),  // 伞 [梓兰]
        ["PompeiiVulcaniteLance"] = new(47, Pierce: 14),  // 火山之矛
        ["RapidAscent"] = new(30),  // 扶摇 [陈千语]
        ["RopeClaw"] = new(71, 76, 82),  // 钩爪 [暗锁]
        ["SceneCamera"] = new(14, 16, Pierce: 22),  // 摄像机 [稀音]
        ["SkadisGreatsword"] = new(59, 64, 68),  // 巨剑 [斯卡蒂]
        ["StewardStaff"] = new(36, 41),  // 法杖 [史都华德]
        ["ValarqvinWeapon"] = new(47, 54),  // 法杖 [凛视]
        // 骷髅王后
        ["AmbrielRifle"] = new(98, 107, 116),  // 远射步枪 [安比尔]
        ["BeehunterSprintFists1218"] = new(18, 20, 21, Pierce: 32),  // 猎蜂竞速拳套
        ["BubbleMaul"] = new(156, 168, 184),  // 冲撞重槌 [泡泡]
        ["CaperDisc"] = new(37, 39, 41),  // 跃跃·兔耳回旋刃
        ["CatapultLauncher"] = new(129, 143),  // 榴弹发射器 [空爆]
        ["ClickStaff"] = new(25, 26, 28),  // 取景法杖 [卡达]
        ["ContrailLauncher"] = new(66, 71, 76),  // 云迹·飞翎铳
        ["CuoraWeapon"] = new(70, 79),  // 盾牌 [蛇屠箱]
        ["CutterBlades"] = new(12, 14, 16, Pierce: 32),  // 双刃 [刻刀]
        ["DN_Weapon"] = new(70, 79),  // 剑盾 [坚雷]
        ["DeliveryGuaranteed"] = new(34),  // 使命必达 [洁尔佩塔]
        ["EarthspiritWand"] = new(75, 80, 86),  // 法杖 [地灵]
        ["EthanYoyo"] = new(145, 151, 172),  // 悠悠球 [伊桑]
        ["ForgeScathe"] = new(47),  // 熔铸火焰 [莱万汀]
        ["FrostleafAxe"] = new(74, 80, 87),  // 巨斧 [霜叶]
        ["GravelDualBlades"] = new(8, 9, 10, Pierce: 32),  // 双刀 [砾]
        ["IndigoStaff"] = new(24, 25, 26),  // 灯塔法杖 [深靛]
        ["JessicaGun"] = new(59, 64, 68),  // 枪 [杰西卡]
        ["LutonHammer"] = new(127, 137, 146),  // 铸铁重锤 [露托]
        ["MatterhornBlade"] = new(64, 70, 75),  // 山岳剑盾 [角峰]
        ["MeteorBow"] = new(30, 33, 36),  // 弓 [流星]
        ["MousseGlove"] = new(106, 115, 124),  // 手套 [慕斯]
        ["MyrtleStandard"] = new(34, 36, 39),  // 长柄军旗 [桃金娘]
        ["PineconeNailgun"] = new(4, 5, 6, Pierce: 32),  // 射钉枪 [松果]
        ["PuddingStaff"] = new(12, 13, 14, Pierce: 32),  // 电磁法杖 [布丁]
        ["QuartzGreatsword"] = new(42, 45, 48),  // 重剑 [石英]
        ["ShawAxe"] = new(140, 150, 160),  // 消防斧与水炮 [阿消]
        ["Shirayuki_Shuriken"] = new(170, 195),  // 手里剑 [白雪]
        // 困难模式初期
        ["GitanoOrb"] = new(163, 174, 185),  // 水晶球 [远山]
        ["HazeMagicBook"] = new(87, 94, 100),  // 法杖 [夜烟]
        ["HongdouLance"] = new(54, 58, 61, Pierce: 45),  // 长枪 [红豆]
        ["HumusScythe"] = new(137, 150, 164),  // 休谟斯的切割镰
        ["LupineScarlet"] = new(416),  // 狼之绯 [洛茜]
        ["MataimaruGlaive"] = new(172, 186, 199),  // 薙刀 [缠丸]
        ["StarryBeach"] = new(47),  // 沧溟星梦
        ["Tragodia"] = new(184, 202, 220),  // 权杖 [酒神]
        ["UtageKatana"] = new(135, 146, 157),  // 太刀 [宴]
        // 部分机械首领后
        ["AbsintheStaff"] = new(204, 222, 240),  // 执法法杖 [苦艾]
        ["AndreanaRifle"] = new(121, 131, 141),  // 墨色铳 [安哲拉]
        ["ArtsBlade"] = new(287),  // 剑 [德克萨斯]
        ["AsbestosBlade"] = new(280, 306, 331),  // 热障剑盾 [石棉]
        ["AshlockLauncher"] = new(91, 98, 104),  // 攻城炮盾 [灰毫]
        ["AstraSword"] = new(269, 294),  // 星辉剑 [星极]
        ["AuroraAxe"] = new(256, 274, 292),  // 冰原战斧 [极光]
        ["BasslineBlade"] = new(229, 256, 283),  // 共鸣剑盾 [响石]
        ["BeeswaxStaff"] = new(352, 376, 400),  // 守砂法杖 [蜜蜡]
        ["BibeakSword"] = new(40, 43, 46, Pierce: 55),  // 羽剑 [柏喙]
        ["BisonShield"] = new(367, 400, 433),  // 坚盾 [拜松]
        ["BlackIceCoffin"] = new(85),  // 黑冰镇棺
        ["BlitzPistol"] = new(107, 114, 122),  // 闪击枪盾 [闪击]
        ["BrigidDisc"] = new(39, 41, 43),  // 水灯心·水泽回旋刃
        ["CatastropheSalvo"] = new(85),  // 榴霰弹
        ["CementMaul"] = new(378, 408, 438),  // 基岩重槌 [洋灰]
        ["CliffheartClimbingChain"] = new(406, 441, 476),  // 崖心登山锁链
        ["ColdshotHunter"] = new(120, 125, 130),  // 冰酿·猎枪
        ["CorroserumFlamethrower"] = new(13, 14, 16, Pierce: 55),  // 净浊喷火器 [蚀清]
        ["CroissantHammer"] = new(240, 266, 291),  // 重锤与盾 [可颂]
        ["CzernyBlade"] = new(254, 280, 306),  // 奏鸣剑盾 [车尔尼]
        ["ElysiumStandard"] = new(183, 198, 212),  // 长柄军旗 [极境]
        ["ExecutorShotgun"] = new(1, 2, 3, Pierce: 25),  // 霰弹枪 [送葬人]
        ["ExtractionDirective"] = new(88, Pierce: 30),  // 逆牵战矛
        ["FEaterGauntlets"] = new(480, 518, 555),  // 铁掌动力拳套
        ["FirewhistleLauncher"] = new(151, 162, 174),  // 榴弹炮盾 [火哨]
        ["FrostNovaWhiteoutShotgun"] = new(50, Pierce: 55),  // 白障霰弹枪
        ["GraniLance"] = new(70, 76, 82, Pierce: 30),  // 折叠骑枪 [格拉尼]
        ["GreyThroatCrossbow"] = new(36, 38, 41),  // 飞羽弩 [灰喉]
        ["GreyyBeacon"] = new(132, 142, 151),  // 承曦格雷伊·雷电发射器
        ["HarbingerGuillotine"] = new(16, Pierce: 55),  // 邪兆裁断
        ["HarmonieStaff"] = new(50, 53, 56),  // 协奏法杖 [和弦]
        ["HeavyrainBlade"] = new(322, 348, 373),  // 雨幕剑盾 [暴雨]
        ["IndraFistBlades1218"] = new(102, 108, 115, Pierce: 55),  // 因陀罗拳刃
        ["JacintStandard"] = new(179, 194, 208),  // 长柄军旗 [嘉辛塔]
        ["KroosAlterCrossbow"] = new(12, 13, Pierce: 55),  // 弩 [寒芒克洛丝]
        ["LapplandSwords"] = new(266, 282, 298),  // 狼魂双剑 [拉普兰德]
        ["LeiziStaff"] = new(25, 26, 27, Pierce: 30),  // 雷法杖 [惊蛰]
        ["LeonhardtStaff"] = new(54, 60, 65, Pierce: 30),  // 法杖 [莱恩哈特]
        ["LiskarmPistol"] = new(90, 96, 101),  // 电击手枪与盾 [雷蛇]
        ["MelaniteCrossbow"] = new(126, 136, 146),  // 螺旋重弩 [玫拉]
        ["NightmareStaff"] = new(190, 208, 226),  // 梦境法杖 [夜魔]
        ["OddaHammer"] = new(55, 60, 64, Pierce: 55),  // 奥达的锻锤
        ["PhilaeBlade"] = new(331, 350, 368),  // 苇影剑盾 [菲莱]
        ["PlatinumBow"] = new(33, 37, 41, Pierce: 30),  // 逐星弓 [白金]
        ["RedDagger"] = new(28, 30, 33, Pierce: 55),  // 匕首 [红]
        ["RobinSnare"] = new(96, 103, 110),  // 罗宾·夹子
        ["RockrockStaff"] = new(36, 38, 41, Pierce: 55),  // 涡轮法杖 [洛洛]
        ["ScarletMeson"] = new(73),  // 猩红介子炮
        ["ShalemBlade"] = new(158, 173, 188),  // 暮色剑盾 [暮落]
        ["SnowhunterRepeater"] = new(108, 114, 119),  // 雪猎·风雪连弩
        ["SpecterBoneSaw"] = new(47, 50, 54, Pierce: 55),  // 圆锯 [幽灵鲨]
        ["TecnoPuppetController"] = new(193, 208, 223),  // 特克诺的提线木偶操控器
        ["TequilaLiberationBlade"] = new(477, 516, 556),  // 蓄势长刀
        ["TippiSprayer"] = new(124, 132, 140),  // 蒂比·喷绘枪
        ["ToddifonsBallista"] = new(240, 259, 278),  // 熔泉·破城重弩
        ["UnderflowBlade"] = new(258, 280, 302),  // 裂潮剑盾 [裂响]
        ["UrsusArtilleryLink"] = new(56),  // 乌萨斯单兵迫击阵地
        ["VodfoxCursedDoll"] = new(152, 161, 170),  // 巫恋的诅咒娃娃
        ["Vulcan_Weapon"] = new(224, 242, 262),  // 锤盾 [火神]
        ["WanqingStandard"] = new(180, 194, 208),  // 风筝 [万顷]
        ["WildManeLance"] = new(79, 84, 89, Pierce: 30),  // 冲锋骑枪 [野鬃]
        ["WindChimesHeavyBlade"] = new(120, 130, 139),  // 重刀 [铎铃]
        ["WinterScar"] = new(237),  // 冬痕
        ["WulfenCharge"] = new(111, 119, 127),  // 钼铅·矿石“杀手”
        ["YetiChime"] = new(16),  // 雪祀风铃
        ["YetiSnowGrenade"] = new(76),  // 雪怪冰弹
        // 三机械后
        ["DragonbloodLongblade"] = new(114),  // 血之契
        ["EnforcerImpactGun"] = new(451, 478, 505),  // 见行者冲击铳
        ["Hrafn"] = new(153),  // 赫拉芬格 [别礼]
        ["NestOfLife"] = new(103),  // 生之巢
        ["OriginSever"] = new(65, Pierce: 65),  // 起源斩
        ["RushingEnd"] = new(18, Pierce: 65),  // 血光之灾
        ["SaintBell"] = new(101, 107),  // 铃铛 [初雪]
        ["SnowsantCaptureNet"] = new(426, 460, 493),  // 雪雉伸缩式捕网器
        ["TerminusLight"] = new(36, Pierce: 65),  // 终末光
        // 世纪之花后
        ["AegisRam"] = new(247),  // 反冲臂铠
        ["ArchettoBow"] = new(43, 48, 52, Pierce: 72),  // 鸣弦弓 [空弦]
        ["ArtsTyrant"] = new(33),  // 艺术暴君 [伊冯]
        ["BagpipeSpear"] = new(118, 128, 137, Pierce: 25),  // 破城矛 [风笛]
        ["BlazeGreatsword"] = new(121, 131, 141, Pierce: 42),  // 链锯大剑 [煌]
        ["BluePoisonCrossbow"] = new(41, 44, 48),  // 淬毒弩 [蓝毒]
        ["Blueberry"] = new(496),  // 蓝莓 [缄默德克萨斯]
        ["BlueberryDarkChocolate"] = new(253),  // 蓝莓与黑巧 [缄默德克萨斯]
        ["CarnelianStaff"] = new(806, 986, 1027),  // 赤砂法杖 [卡涅利安]
        ["ChalterWatergun"] = new(6, 7, 8, Pierce: 72),  // 高压水枪 [假日威龙陈]
        ["ChenSword_Item"] = new(420, 490),  // 赤霄 [陈]
        ["ChongyueFistSeal1218"] = new(112, 120, 127, Pierce: 72),  // 重岳宗师拳印
        ["ClosureScanGun"] = new(255, 274, 292),  // 工程部特制扫描枪 [可露希尔]
        ["DarkChocolate"] = new(639),  // 黑巧 [缄默德克萨斯]
        ["DorothyResonator"] = new(135, 146, 158),  // 多萝西·共振装置
        ["EbenholzStaff"] = new(92, 100, 109),  // 奏鸣法杖 [黑键]
        ["EntelechiaScythe"] = new(171, 188, 205),  // 隐德来希的巨镰
        ["EunectesAxe"] = new(376, 406, 436),  // 丛林巨斧 [森蚺]
        ["ExusiaiVector"] = new(8, 9, Pierce: 100),  // KRISS-"Vector" [能天使]
        ["EyjafjallaStaff"] = new(199, 228, 251),  // 火山法杖 [艾雅法拉]
        ["FaithMixer"] = new(168, 181, 194),  // 信仰搅拌机
        ["FiammettaHandCannon"] = new(397, 430, 464),  // 手炮 [菲亚梅塔]
        ["FighterDispatchTerminal"] = new(14, Pierce: 72),  // 无人机调度终端
        ["FirewatchRifle"] = new(301, 324, 348),  // 林间狙击弩 [守林人]
        ["FrankaRapier"] = new(309, 334, 360),  // 热熔剑 [芙兰卡]
        ["GnosisCryoStaff"] = new(369, 404, 439),  // 灵知的低温法杖
        ["GrandVision"] = new(228),  // 宏愿 [管理员]
        ["HaakDartPistol"] = new(193, 206, 218),  // 阿的注射手枪
        ["HellagurOdachi"] = new(266, 292, 317),  // 大太刀 [赫拉格]
        ["HoedererGreatsword"] = new(87, 93, 101),  // 重剑 [赫德雷]
        ["HoolheyakWindArts"] = new(200, 228, 247),  // 御风羽饰 [霍尔海雅]
        ["HornGrenadeLauncher"] = new(236, 254, 272),  // 榴弹炮盾 [号角]
        ["HoshigumaShield"] = new(257, 277, 298),  // 般若战盾 [星熊]
        ["IfritFlamethrower"] = new(21, 22, 24, Pierce: 72),  // 焚灭喷火器 [伊芙利特]
        ["IreneSaber"] = new(78, 84, 90, Pierce: 72),  // 审判佩剑 [艾丽妮]
        ["JessicaLiberatedGun"] = new(92, 102, 113),  // 涤火枪盾 [涤火杰西卡]
        ["LaPlumaScythe"] = new(189, 204, 218),  // 羽毛笔的镰刀
        ["MaterialistEchoRifle"] = new(57),  // 空值检测器
        ["MaterialistFluxBoomerang"] = new(54, Pierce: 72),  // 电动力回旋镖
        ["MechanistGun"] = new(177, 200, 222),  // 工程枪盾 [机械师]
        ["MeteoriteCannon"] = new(676, 726, 775),  // 榴弹弩 [陨星]
        ["MiniGatling"] = new(8, Pierce: 72),  // 迷你加特林
        ["MlynarWanderersSword"] = new(716, 764, 812),  // 游侠佩剑
        ["MountainGauntlets1218"] = new(205, 222, 238, Pierce: 72),  // 山重拳护手
        ["MudrockHammer"] = new(410, 442, 473),  // 磐岩重锤 [泥岩]
        ["NarantuyaDisc"] = new(91, 99, 105),  // 娜仁图亚·恶魇回旋刃
        ["NecrassScepter"] = new(177, 191, 205, Pierce: 42),  // 复燃权杖 [死芒]
        ["NianWeapon"] = new(667, 723, 779),  // 剑盾 [年]
        ["OrbitalLaser"] = new(209),  // 轨道激光
        ["PassengerConductor"] = new(85, 89, 93),  // 电磁枢杖 [异客]
        ["PhantomDaggers"] = new(90, 96, 101),  // 镜中双刃 [傀影]
        ["PlasmaProjector"] = new(50, Pierce: 72),  // 等离子投射器
        ["PlateRelay"] = new(102),  // 战术装备·列阵
        ["ProvenceCrossbow"] = new(616, 665, 714),  // 重型弩 [普罗旺斯]
        ["PulsePack"] = new(162),  // 重震背负装置
        ["RayHunter"] = new(155, 162, 179),  // 莱伊·沙地猎枪
        ["ReedFlameShadowStaff"] = new(132, 148, 165),  // 法杖 [焰影苇草]
        ["RosaHarpoon"] = new(376, 406, 437),  // 早露·缚索弩炮
        ["RosmontisSwordShield"] = new(132, 151),  // 迷迭香的剑盾
        ["RotorBladeCraft"] = new(54, Pierce: 72),  // 旋刃飞行器
        ["SaileachStandard"] = new(287, 309, 331),  // 长柄军旗 [琴柳]
        ["SanbyBlade"] = new(291, 316, 341),  // 灼源剑盾 [珊比]
        ["SchwarzBow"] = new(107, 144),  // 弩 [黑]
        ["SilverAshWeapon"] = new(179, 208),  // 手杖 [银灰]
        ["SkyfireStaff"] = new(208, 226, 244),  // 流星法杖 [天火]
        ["SurtrLaevatain"] = new(170, 205),  // 莱万汀 [史尔特尔]
        ["SwarmHalo"] = new(52, Pierce: 72),  // 蜂群光环
        ["WisadelCannon"] = new(230),  // 祖宗发射器 [维什戴尔]
        ["YuBlade"] = new(322, 345, 368),  // 归源剑盾 [余]
        ["ZimaFuryHammer"] = new(110, 118, 126, Pierce: 42),  // 怒潮凛冬的震地锤
        // 石巨人后
        ["AzureThunder"] = new(241),  // 青霆剑 [庄方宜]
        ["GavialChainsaw"] = new(26, 28, 30, Pierce: 80),  // 链锯战斧 [百炼嘉维尔]
        ["GracebNeuralAxe"] = new(460, 492, 523),  // 聆音的神经斧
        ["HoshigumaBlazingBlade"] = new(559, 597, 629),  // 斩业战刃 [斩业星熊]
        ["MagallanController"] = new(65, 70, 74),  // 龙腾控制器 [麦哲伦]
        ["OblivionisSword"] = new(502),  // 旋律之主双剑 [丰川祥子]
        ["TalulahSword"] = new(482, 531, 562),  // 焚锋长剑【塔露拉】
        // 天界柱阶段
        ["AngelinaGravityStaff"] = new(125, 137, 144),  // 予愿安洁莉娜·重力杖
        ["AphrissaProjector"] = new(19, 20, 21, Pierce: 90),  // 折光喷射器 [谬因]
        ["FartoothRifle"] = new(531, 574, 618),  // 逐光长铳 [远牙]
        ["GladiiaAbyssalLance"] = new(842, 924, 1005),  // 歌蕾蒂娅深海长槊
        ["GoldenglowWand"] = new(152, 188, 196, Pierce: 55),  // 法杖 [澄闪]
        ["LeiziThunderbringerBlade"] = new(1880, 2032, 2184),  // 巡雷长刃
        ["LinStaff"] = new(1250, 1360, 1575),  // 琉璃法杖 [林]
        ["MostimaStaff"] = new(928, 1079, 1159),  // 法杖 [莫斯提马]
        ["NearlRadiantSword"] = new(330, 352, 380),  // 耀阳剑枪 [耀骑士临光]
        ["PepeHammer"] = new(127, 136, 146),  // 佩佩的时光重锤
        ["PozemkaCrossbow"] = new(41, 45, Pierce: 90),  // 弩 [鸿雪]
        ["ThornsWeapon"] = new(110, 120, Pierce: 54),  // 剑 [棘刺]
        ["TyphonBow"] = new(623, 670, 720),  // 弓 [提丰]
        ["UlpianusAnchor"] = new(79, 86, 92),  // 船锚 [乌尔比安]
        ["WeedyNitrogenCannon"] = new(1033, 1120, 1208),  // 温蒂液氮炮
        // 月亮领主后
        ["AbyssalSpine"] = new(1201),  // 溟海裁刃
        ["CrazelyseonCeaselessGnawing"] = new(279, Pierce: 100),  // 无尽吞噬
        ["CrazelyseonReaver"] = new(411, Pierce: 100),  // 冥界撕裂
        ["CrazelyseonSingularity"] = new(159, Pierce: 100),  // 暗星
        ["CrazelyseonVoidpiercer"] = new(1192),  // 夜晶聚星炮
        ["CrazelyseonVortex"] = new(87, Pierce: 100),  // 幽再之涡
        ["FinalTideFlute"] = new(202),  // 海渊咒典
        ["HeavensDeluge"] = new(Content.NPCs.Enemy.Isharmla.HeavensDeluge.BaseDamage),  // 终潮机枪
        ["TideIncarnation"] = new(435, Pierce: 100),  // 溟海化身
        ["TidebornStaff"] = new(190, Pierce: 100),  // 归潮音叉
    };
}
