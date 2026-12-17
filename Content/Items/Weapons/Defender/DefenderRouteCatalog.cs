using System.Linq;
using Terraria;
namespace ArknightsMod.Content.Items.Weapons.Defender;

// One authoritative DAG for recipes, progression and profession membership.
internal sealed record DefenderRouteNode(string Name, string Operator, string Branch,
    int Tier, string[] Parents, int Damage, int Interval);
internal static class DefenderRouteCatalog
{
    internal static readonly DefenderRouteNode[] Nodes = [
        new("NoirShield", "黑角", "Protector", 0, [], 44, 36),
        new("BeagleWeapon", "米格鲁", "Protector", 1, ["NoirShield"], 37, 25),
        new("CardiWeapon", "卡缇", "Protector", 1, ["NoirShield"], 37, 25),
        new("CuoraWeapon", "蛇屠箱", "Protector", 2, ["BeagleWeapon", "CardiWeapon"], 38, 25),
        new("CroissantHammer", "可颂", "Protector", 3, ["CuoraWeapon"], 224, 36),
        new("BisonShield", "拜松", "Protector", 3, ["CuoraWeapon"], 192, 30),
        new("HeavyrainBlade", "暴雨", "Protector", 3, ["CuoraWeapon"], 167, 26),
        new("HoshigumaShield", "星熊", "Protector", 4, ["CroissantHammer", "BisonShield", "HeavyrainBlade"], 350, 32),
        new("NianWeapon", "年", "Protector", 4, ["CroissantHammer", "BisonShield", "HeavyrainBlade"], 397, 45),
        new("LutonHammer", "露托", "Juggernaut", 2, ["BeagleWeapon", "CardiWeapon"], 73, 38),
        new("Vulcan_Weapon", "火神", "Juggernaut", 3, ["LutonHammer"], 216, 35),
        new("MudrockHammer", "泥岩", "Juggernaut", 4, ["Vulcan_Weapon"], 377, 42),
        new("LiskarmPistol", "雷蛇", "SentinelProtector", 3, ["CuoraWeapon"], 80, 24),
        new("BlitzPistol", "闪击", "SentinelProtector", 3, ["CuoraWeapon"], 92, 28),
        new("JessicaLiberatedGun", "涤火杰西卡", "SentinelProtector", 4, ["LiskarmPistol", "BlitzPistol"], 79, 20),
        new("MechanistGun", "机械师", "SentinelProtector", 4, ["LiskarmPistol", "BlitzPistol"], 162, 28),
        new("FaithMixer", "信仰搅拌机", "SentinelProtector", 4, ["LiskarmPistol", "BlitzPistol"], 135, 24),
        new("DN_Weapon", "坚雷", "ArtsProtector", 2, ["BeagleWeapon", "CardiWeapon"], 45, 25),
        new("AsbestosBlade", "石棉", "ArtsProtector", 3, ["DN_Weapon"], 218, 34),
        new("ShalemBlade", "暮落", "ArtsProtector", 3, ["DN_Weapon"], 207, 36),
        new("CzernyBlade", "车尔尼", "ArtsProtector", 3, ["DN_Weapon"], 159, 28),
        new("HoshigumaBlazingBlade", "斩业星熊", "ArtsProtector", 4, ["AsbestosBlade", "ShalemBlade", "CzernyBlade"], 490, 34),
        new("FirewhistleLauncher", "火哨", "Fortress", 2, ["BeagleWeapon", "CardiWeapon"], 74, 48),
        new("AshlockLauncher", "灰毫", "Fortress", 3, ["FirewhistleLauncher"], 101, 38),
        new("HornGrenadeLauncher", "号角", "Fortress", 4, ["AshlockLauncher"], 181, 42),
        new("BubbleMaul", "泡泡", "Duelist", 2, ["BeagleWeapon", "CardiWeapon"], 31, 38),
        new("AuroraAxe", "极光", "Duelist", 3, ["BubbleMaul"], 106, 40),
        new("CementMaul", "洋灰", "Duelist", 3, ["BubbleMaul"], 108, 46),
        new("EunectesAxe", "森蚺", "Duelist", 4, ["AuroraAxe", "CementMaul"], 190, 38),
        new("MatterhornBlade", "角峰", "PrimalProtector", 2, ["BeagleWeapon", "CardiWeapon"], 49, 34),
        new("PhilaeBlade", "菲莱", "PrimalProtector", 3, ["MatterhornBlade"], 153, 30),
        new("BasslineBlade", "响石", "PrimalProtector", 3, ["MatterhornBlade"], 184, 34),
        new("UnderflowBlade", "裂响", "PrimalProtector", 3, ["MatterhornBlade"], 172, 36),
        new("YuBlade", "余", "PrimalProtector", 4, ["PhilaeBlade", "BasslineBlade", "UnderflowBlade"], 238, 30),
        new("SanbyBlade", "珊比", "PrimalProtector", 4, ["PhilaeBlade", "BasslineBlade", "UnderflowBlade"], 238, 26),
    ];
    internal static DefenderRouteNode Find(Item item) => item.ModItem?.Mod.Name == "ArknightsMod"
        ? Nodes.FirstOrDefault(n => n.Name == item.ModItem.Name) : null;
    internal static DefenderRouteNode Find(string name) => Nodes.FirstOrDefault(n => n.Name == name);
}
