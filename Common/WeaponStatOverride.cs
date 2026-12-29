using System;
using System.Collections.Generic;


namespace ArknightsMod.Common
{
	// 基础伤害只在具体武器的 SetDefaults 中设置 Item.damage。调平时直接改该值。
	// 覆写属性结构体，所有字段为 nullable，null 表示不覆写
	public struct WeaponStats
	{
		// 使用间隔(tick)
		public int? UseTime;
		// 动画时长(tick)
		public int? UseAnimation;
		// 弹幕射速
		public float? ShootSpeed;
		// 击退
		public float? KnockBack;
		// 暴击率(不含默认4)
		public int? Crit;
		// 魔力消耗
		public int? Mana;
	}

	public static class WeaponStatOverride
	{
		// ══════════════════════════════════════════════════════════════════
		//  全局覆写表
		//  修改字段值即可覆写对应武器的属性，null 字段不生效
		// ══════════════════════════════════════════════════════════════════
		internal static readonly Dictionary<string, int> MinimumArmorPenetration = new()
		{
			["BasaltBreaker"] = 26,
			["BasaltBrood"] = 26,
			["CalderaBellows"] = 12,
			["KroosCrossbow"] = 8,
			["Lava_Dagger"] = 23,
			["PompeiiVulcaniteLance"] = 14,
			["SceneCamera"] = 22,
			["BeehunterSprintFists1218"] = 32,
			["CutterBlades"] = 32,
			["GravelDualBlades"] = 32,
			["PineconeNailgun"] = 32,
			["PuddingStaff"] = 32,
			["HongdouLance"] = 45,
			["BibeakSword"] = 55,
			["CorroserumFlamethrower"] = 55,
			["ExecutorShotgun"] = 25,
			["ExtractionDirective"] = 30,
			["FrostNovaWhiteoutShotgun"] = 55,
			["GraniLance"] = 30,
			["HarbingerGuillotine"] = 55,
			["IndraFistBlades1218"] = 55,
			["KroosAlterCrossbow"] = 55,
			["LeiziStaff"] = 30,
			["LeonhardtStaff"] = 30,
			["OddaHammer"] = 55,
			["PlatinumBow"] = 30,
			["RedDagger"] = 55,
			["RockrockStaff"] = 55,
			["SpecterBoneSaw"] = 55,
			["WildManeLance"] = 30,
			["OriginSever"] = 65,
			["RushingEnd"] = 65,
			["TerminusLight"] = 65,
			["ArchettoBow"] = 72,
			["BagpipeSpear"] = 25,
			["BlazeGreatsword"] = 42,
			["ChalterWatergun"] = 72,
			["ChongyueFistSeal1218"] = 72,
			["ExusiaiVector"] = 100,
			["FighterDispatchTerminal"] = 72,
			["IfritFlamethrower"] = 72,
			["IreneSaber"] = 72,
			["MaterialistFluxBoomerang"] = 72,
			["MiniGatling"] = 72,
			["MountainGauntlets1218"] = 72,
			["NecrassScepter"] = 42,
			["PlasmaProjector"] = 72,
			["RotorBladeCraft"] = 72,
			["SwarmHalo"] = 72,
			["ZimaFuryHammer"] = 42,
			["GavialChainsaw"] = 80,
			["AphrissaProjector"] = 90,
			["GoldenglowWand"] = 55,
			["PozemkaCrossbow"] = 90,
			["ThornsWeapon"] = 54,
			["CrazelyseonCeaselessGnawing"] = 100,
			["CrazelyseonReaver"] = 100,
			["CrazelyseonSingularity"] = 100,
			["CrazelyseonVortex"] = 100,
			["TideIncarnation"] = 100,
			["TidebornStaff"] = 100,
		};

		public static readonly Dictionary<Type, WeaponStats> Overrides = new()
		{
			// ══════════════════════════════════════════════════════════════
			//  Guard (近卫)
			// ══════════════════════════════════════════════════════════════

			// BeehunterBag - 蜜蜂猎手 - 蜂袋
			[typeof(Content.Items.Weapons.Guard.Beehunter.BeehunterBag)] = new() {
				UseTime = 20, UseAnimation = 20, KnockBack = 4f
			},

			// ChenSword_Item - 陈 - 赤霄
			[typeof(Content.Items.Weapons.Guard.Chen.ChenSword_Item)] = new() {
				UseTime = 39, UseAnimation = 39, KnockBack = 9f
			},

			// DobermannWhip - 杜宾 - 长鞭
			[typeof(Content.Items.Weapons.Guard.Dobermann.DobermannWhip)] = new() {
				UseTime = 38, UseAnimation = 38, KnockBack = 4f, ShootSpeed = 6f
			},

			// EstelleGlove - 艾丝黛拉 - 拳套
			[typeof(Content.Items.Weapons.Guard.Estelle.EstelleGlove)] = new() {
				UseTime = 22, UseAnimation = 22, KnockBack = 5f, ShootSpeed = 16f
			},

			// FrostleafAxe - 霜叶 - 战斧
			[typeof(Content.Items.Weapons.Guard.Frostleaf.FrostleafAxe)] = new() {
				UseTime = Content.Projectiles.Guard.BladeRoutes.BladeRouteRules.LordTicks, UseAnimation = Content.Projectiles.Guard.BladeRoutes.BladeRouteRules.LordTicks, KnockBack = 7f
			},

			[typeof(Content.Items.Weapons.Guard.Hongdou.HongdouLance)] = new() {
				UseTime = 28, UseAnimation = 28, KnockBack = 4f, ShootSpeed = 1f
			},

			// LupineScarlet - 狼德 - 赤红
			[typeof(Content.Items.Weapons.Guard.Lupine.LupineScarlet)] = new() {
				UseTime = 30, UseAnimation = 30, KnockBack = 6f
			},

			// 每圈时长由 DreadnoughtSwing 管理。
			[typeof(Content.Items.Weapons.Guard.Matoimaru.MataimaruGlaive)] = new() {
				UseTime = 28, UseAnimation = 28, KnockBack = 6f
			},

			// 每圈时长由 DreadnoughtSwing 管理。
			[typeof(Content.Items.Weapons.Guard.Melantha.MelanthasSword)] = new() {
				UseTime = 28, UseAnimation = 28, KnockBack = 6f, ShootSpeed = 16f
			},

			// MousseGlove - 慕斯 - 拳套
			[typeof(Content.Items.Weapons.Guard.Mousse.MousseGlove)] = new() {
				UseTime = 22, UseAnimation = 22, KnockBack = 4f, ShootSpeed = 16f
			},

			// OblivionisSword - 乌萨斯教官 - 之剑
			[typeof(Content.Items.Weapons.Guard.Oblivionis.OblivionisSword)] = new() {
				UseTime = 18, UseAnimation = 18, KnockBack = 5f, ShootSpeed = 6f
			},

			// SilverAshWeapon - 银灰 - 真银斩
			[typeof(Content.Items.Weapons.Guard.SilverAsh.SilverAshWeapon)] = new() {
				UseTime = Content.Projectiles.Guard.BladeRoutes.BladeRouteRules.LordTicks, UseAnimation = Content.Projectiles.Guard.BladeRoutes.BladeRouteRules.LordTicks, KnockBack = 2f, ShootSpeed = 4f
			},

			// SkadisGreatsword - 斯卡蒂 - 巨剑
			[typeof(Content.Items.Weapons.Guard.Skadi.SkadisGreatsword)] = new() {
				UseTime = 40, UseAnimation = 40, KnockBack = 8f
			},

			// SurtrLaevatain - 史尔特尔 - 炎阳之剑
			[typeof(Content.Items.Weapons.Guard.Surtr.SurtrLaevatain)] = new() {
				UseTime = 15, UseAnimation = 15, KnockBack = 10f
			},

			// ThornsWeapon - 棘刺 - 至高之术
			[typeof(Content.Items.Weapons.Guard.Thorns.ThornsWeapon)] = new() {
				UseTime = Content.Projectiles.Guard.BladeRoutes.BladeRouteRules.LordTicks, UseAnimation = Content.Projectiles.Guard.BladeRoutes.BladeRouteRules.LordTicks, KnockBack = 2f, ShootSpeed = 16f
			},

			// ══════════════════════════════════════════════════════════════
			//  Sniper (狙击)
			// ══════════════════════════════════════════════════════════════

			// AdnachielCrossbow - 安德切尔 - 十字弩
			[typeof(Content.Items.Weapons.Sniper.Adnachiel.AdnachielCrossbow)] = new() {
				UseTime = 30, UseAnimation = 30, KnockBack = 2f, ShootSpeed = 15f
			},

			// ExusiaiVector - 能天使 - Vector冲锋枪
			[typeof(Content.Items.Weapons.Sniper.Exusiai.ExusiaiVector)] = new() {
				KnockBack = 5f, ShootSpeed = 16f
			},

			// JessicaGun - 杰西卡 - 手枪
			[typeof(Content.Items.Weapons.Sniper.Jessica.JessicaGun)] = new() {
				UseTime = 30, UseAnimation = 30, KnockBack = 3f, ShootSpeed = 14f
			},

			// KroosCrossbow - 克洛丝 - 十字弩
			[typeof(Content.Items.Weapons.Sniper.Kroos.KroosCrossbow)] = new() {
				UseTime = 10, UseAnimation = 10, KnockBack = 2f, ShootSpeed = 9f, Crit = 16
			},

			// KroosAlterCrossbow - 克洛丝(寒芒) - 十字弩
			[typeof(Content.Items.Weapons.Sniper.KroosAlter.KroosAlterCrossbow)] = new() {
				UseTime = 10, UseAnimation = 10, KnockBack = 3f, ShootSpeed = 21f
			},

			// MeteorBow - 流星 - 弓
			[typeof(Content.Items.Weapons.Sniper.Meteor.MeteorBow)] = new() {
				UseTime = 15, UseAnimation = 15, KnockBack = 2f, ShootSpeed = 15f, Crit = 4
			},

			// PozemkaCrossbow - 帕捷契卡 - 十字弩
			[typeof(Content.Items.Weapons.Sniper.Pozemka.PozemkaCrossbow)] = new() {
				UseTime = 10, UseAnimation = 10, KnockBack = 5f, ShootSpeed = 20f
			},

			// RangersBow - 猎人 - 弓
			[typeof(Content.Items.Weapons.Sniper.Rangers.RangersBow)] = new() {
				UseTime = 17, UseAnimation = 17, KnockBack = 4f, ShootSpeed = 13f, Crit = 2
			},

			// SchwarzBow - 黑 - 弩
			[typeof(Content.Items.Weapons.Sniper.Schwarz.SchwarzBow)] = new() {
				UseTime = 45, UseAnimation = 45, KnockBack = 10f, ShootSpeed = 20f
			},

			// Shirayuki_Shuriken - 白雪 - 飞镖
			[typeof(Content.Items.Weapons.Sniper.Shirayuki.Shirayuki_Shuriken)] = new() {
				UseTime = 84, UseAnimation = 84, KnockBack = 1f, ShootSpeed = 16f
			},

			// TyphonBow - 提丰 - 弓
			[typeof(Content.Items.Weapons.Sniper.Typhon.TyphonBow)] = new() {
                UseTime = 36, UseAnimation = 36, KnockBack = 6f, ShootSpeed = 20f
			},

			// WisadelCannon - 维什戴尔 - 祖宗发射器(炮台)
			[typeof(Content.Items.Weapons.Sniper.Wisadel.WisadelCannon)] = new() {
				UseTime = 30, UseAnimation = 30, KnockBack = 15f, ShootSpeed = 16f, Crit = 20
			},

			// ══════════════════════════════════════════════════════════════
			//  Caster (术师)
			// ══════════════════════════════════════════════════════════════

			// _12FWand - 12F - 法杖
			[typeof(Content.Items.Weapons.Caster._12F._12FWand)] = new() {
				UseTime = 87, UseAnimation = 87, KnockBack = 4f, Mana = 8
			},

			// DurinWand - 杜林 - 法杖
			[typeof(Content.Items.Weapons.Caster.Durin.DurinWand)] = new() {
				UseTime = 45, UseAnimation = 45, KnockBack = 4f, ShootSpeed = 16f, Mana = 9, Crit = 2
			},

			// GoldenglowWand - 澄闪 - 月后持续闪电法杖
			// 与手持弹幕的持续耗蓝一致；实际放电周期由 MechAccordStaffBase.Cycle 控制。
			[typeof(Content.Items.Weapons.Caster.Goldenglow.GoldenglowWand)] = new() {
				UseTime = 12, UseAnimation = 12, KnockBack = 6f, ShootSpeed = 1f, Mana = 6, Crit = 4
			},

			// 夜烟：中坚术师路线的困难模式初期法杖，保留旧内部名称兼容存档。
			[typeof(Content.Items.Weapons.Caster.Haze.HazeMagicBook)] = new() {
				UseTime = 25, UseAnimation = 25, KnockBack = 3f, ShootSpeed = 8f, Mana = 8
			},

			// Lava_Dagger - 炎熔 - 直接施放的扩散术师武器
			// 与物品基础值保持一致，避免开启全局覆写后恢复旧蓄力数值。
			[typeof(Content.Items.Weapons.Caster.Lava.Lava_Dagger)] = new() {
				UseTime = 65, UseAnimation = 65, KnockBack = 3f, ShootSpeed = 12f
			},

			// StewardStaff - 史都华德 - 法杖
			[typeof(Content.Items.Weapons.Caster.Steward.StewardStaff)] = new() {
				UseTime = 26, UseAnimation = 26, KnockBack = 2f, ShootSpeed = 11f, Mana = 7, Crit = 4
			},

			// ValarqvinWeapon - 瓦尔薇 - 法杖
			[typeof(Content.Items.Weapons.Caster.Valarqvin.ValarqvinWeapon)] = new() {
				UseTime = 48, UseAnimation = 48, KnockBack = 2f, ShootSpeed = 13f
			},

			// ══════════════════════════════════════════════════════════════
			//  Defender (重装)
			// ══════════════════════════════════════════════════════════════

			// BeagleWeapon - 米格鲁 - 盾牌
			[typeof(Content.Items.Weapons.Defender.Beagle.BeagleWeapon)] = new() {
				UseTime = 25, UseAnimation = 25, KnockBack = 7f, Crit = 2
			},

			// CuoraWeapon - 蛇屠箱 - 盾牌
			[typeof(Content.Items.Weapons.Defender.Cuora.CuoraWeapon)] = new() {
				UseTime = 25, UseAnimation = 25, KnockBack = 7f, Crit = 2
			},

			// DN_Weapon - 杜纳 - 盾牌
			[typeof(Content.Items.Weapons.Defender.Durnar.DN_Weapon)] = new() {
				UseTime = 25, UseAnimation = 25, KnockBack = 7f, Crit = 2
			},

			// NianWeapon - 年 - 棱镜
			[typeof(Content.Items.Weapons.Defender.Nian.NianWeapon)] = new() {
				UseTime = 45, UseAnimation = 45, KnockBack = 2.5f, Crit = 21
			},

			// NoirShield - 黑角 - 盾牌
			[typeof(Content.Items.Weapons.Defender.NoirCorne.NoirShield)] = new() {
				UseTime = 36, UseAnimation = 36, KnockBack = 12f, Crit = 2
			},

			// ══════════════════════════════════════════════════════════════
			//  Vanguard (先锋)
			// ══════════════════════════════════════════════════════════════

			// BagpipeSpear - 棒棒 - 长枪
			[typeof(Content.Items.Weapons.Vanguard.Bagpipe.BagpipeSpear)] = new() {
				UseTime = 30, UseAnimation = 30, KnockBack = 2f, ShootSpeed = 9f
			},

			// FangSpear - 芬 - 长枪
			[typeof(Content.Items.Weapons.Vanguard.Fang.FangSpear)] = new() {
				UseTime = 33, UseAnimation = 20, KnockBack = 1f, ShootSpeed = 3f
			},

			// PlumePike - 普莉姆 - 长枪
			[typeof(Content.Items.Weapons.Vanguard.Plume.PlumePike)] = new() {
				UseTime = 24, UseAnimation = 24, KnockBack = 5f, ShootSpeed = 3f
			},

			// ArtsBlade - 德克萨斯 - 法术之刃
			[typeof(Content.Items.Weapons.Vanguard.Texas.ArtsBlade)] = new() {
				UseTime = 33, UseAnimation = 33, KnockBack = 3f
			},

			// VanillaAxe - 香草 - 斧头
			[typeof(Content.Items.Weapons.Vanguard.Vanilla.VanillaAxe)] = new() {
				UseTime = 30, UseAnimation = 30, KnockBack = 5f
			},

			// YatoKatana - 夜刀 - 太刀
			[typeof(Content.Items.Weapons.Vanguard.Yato.YatoKatana)] = new() {
				UseTime = 33, UseAnimation = 33, KnockBack = 4f
			},

			// ══════════════════════════════════════════════════════════════
			//  Specialist (特种)
			// ══════════════════════════════════════════════════════════════

			// GravelDualBlades - 砾 - 双刀
			// 持握体决定出刀频率；两技能只提供防御。
			[typeof(Content.Items.Weapons.Specialist.Gravel.GravelDualBlades)] = new() {
				UseTime = 22, UseAnimation = 22, KnockBack = 3f, ShootSpeed = 1f
			},

			// RopeClaw - 暗锁 - 钩爪
			[typeof(Content.Items.Weapons.Specialist.Rope.RopeClaw)] = new() {
				UseTime = 32, UseAnimation = 32, KnockBack = 4f, ShootSpeed = 6f
			},

			// SceneCamera - 稀音 - 相机
			[typeof(Content.Items.Weapons.Specialist.Scene.SceneCamera)] = new() {
				UseTime = 30, UseAnimation = 30, KnockBack = 0f, ShootSpeed = 11f, Mana = 8
			},

			// ShawAxe - 阿消 - 消防斧与水炮
			[typeof(Content.Items.Weapons.Specialist.Shaw.ShawAxe)] = new() {
				UseTime = Content.Items.Weapons.Specialist.Shaw.ShawAxe.SwingTime,
				UseAnimation = Content.Items.Weapons.Specialist.Shaw.ShawAxe.SwingTime, KnockBack = 6f
			},

			// DarkChocolate - 德克萨斯(异格) - 黑巧克力
			[typeof(Content.Items.Weapons.Specialist.TexasAlter.DarkChocolate)] = new() {
				UseTime = 36, UseAnimation = 36, KnockBack = 6f, ShootSpeed = 2f
			},

			// BlueberryDarkChocolate - 德克萨斯(异格) - 蓝莓黑巧克力
			[typeof(Content.Items.Weapons.Specialist.TexasAlter.BlueberryDarkChocolate)] = new() {
				UseTime = 28, UseAnimation = 28, KnockBack = 6f, ShootSpeed = 2f
			},

			// Blueberry - 德克萨斯(异格) - 蓝莓
			[typeof(Content.Items.Weapons.Specialist.TexasAlter.Blueberry)] = new() {
				UseTime = 28, UseAnimation = 28, KnockBack = 6f, ShootSpeed = 2f
			},

			// ══════════════════════════════════════════════════════════════
			//  Supporter (辅助)
			// ══════════════════════════════════════════════════════════════

			// BeanstalkOrb - 豆苗 - 法球
			[typeof(Content.Items.Weapons.Supporter.Beanstalk.BeanstalkOrb)] = new() {
				UseTime = 37, UseAnimation = 37, KnockBack = 2f, ShootSpeed = 9f, Mana = 11
			},

			// DeepcolorSketch - 深海色 - 素描
			[typeof(Content.Items.Weapons.Supporter.Deepcolor.DeepcolorSketch)] = new() {
				UseTime = 30, UseAnimation = 30, KnockBack = 2f, ShootSpeed = 0f, Mana = 10
			},

			// EarthspiritWand - 地灵 - 法杖
			[typeof(Content.Items.Weapons.Supporter.Earthspirit.EarthspiritWand)] = new() {
				UseTime = 29, UseAnimation = 29, KnockBack = 2f, ShootSpeed = 9f, Mana = 7
			},

			// OrchidUmbrellla - 梓兰 - 雨伞
			[typeof(Content.Items.Weapons.Supporter.Orchid.OrchidUmbrellla)] = new() {
				UseTime = 57, UseAnimation = 57, KnockBack = 0f, ShootSpeed = 8f, Mana = 1
			},

			// SaintBell - 普罗姆 - 圣铃
			[typeof(Content.Items.Weapons.Supporter.Pramanix.SaintBell)] = new() {
				UseTime = 32, UseAnimation = 32, KnockBack = 0f, ShootSpeed = 0f, Mana = 12
			},
		};
	}
}
