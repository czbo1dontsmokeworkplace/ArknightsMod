using System.Linq;
using Terraria;
namespace ArknightsMod.Content.Items.Weapons.Defender;

// One authoritative DAG for recipes, progression and profession membership.
internal sealed record DefenderRouteNode(string Name, string Operator, string Branch,
    int Tier, string[] Parents, int Interval);
internal static class DefenderRouteCatalog
{
    internal static readonly DefenderRouteNode[] Nodes = [
        new("NoirShield", "黑角", "Protector", 0, [], 36),
        new("BeagleWeapon", "米格鲁", "Protector", 1, [], 25),
        new("CardiWeapon", "卡缇", "Protector", 1, [], 25),
        new("CuoraWeapon", "蛇屠箱", "Protector", 2, [], 25),
        new("CroissantHammer", "可颂", "Protector", 3, ["CuoraWeapon"], 36),
        new("BisonShield", "拜松", "Protector", 3, ["CuoraWeapon"], 30),
        new("HeavyrainBlade", "暴雨", "Protector", 3, ["CuoraWeapon"], 26),
        new("HoshigumaShield", "星熊", "Protector", 4, ["CroissantHammer", "BisonShield", "HeavyrainBlade"], 8),
        new("NianWeapon", "年", "Protector", 4, [], 45),
        new("LutonHammer", "露托", "Juggernaut", 2, ["BeagleWeapon", "CardiWeapon"], 38),
        new("Vulcan_Weapon", "火神", "Juggernaut", 3, ["LutonHammer"], 35),
        new("MudrockHammer", "泥岩", "Juggernaut", 4, ["Vulcan_Weapon"], 42),
        new("LiskarmPistol", "雷蛇", "SentinelProtector", 3, ["CuoraWeapon"], 24),
        new("BlitzPistol", "闪击", "SentinelProtector", 3, ["CuoraWeapon"], 28),
        new("JessicaLiberatedGun", "涤火杰西卡", "SentinelProtector", 4, ["LiskarmPistol", "BlitzPistol"], 20),
        new("MechanistGun", "机械师", "SentinelProtector", 4, ["LiskarmPistol", "BlitzPistol"], 28),
        new("FaithMixer", "信仰搅拌机", "SentinelProtector", 4, ["LiskarmPistol", "BlitzPistol"], 24),
        new("DN_Weapon", "坚雷", "ArtsProtector", 2, [], 25),
        new("AsbestosBlade", "石棉", "ArtsProtector", 3, ["DN_Weapon"], 34),
        new("ShalemBlade", "暮落", "ArtsProtector", 3, ["DN_Weapon"], 36),
        new("CzernyBlade", "车尔尼", "ArtsProtector", 3, ["DN_Weapon"], 28),
        new("HoshigumaBlazingBlade", "斩业星熊", "ArtsProtector", 4, ["AsbestosBlade", "ShalemBlade", "CzernyBlade"], 34),
        new("FirewhistleLauncher", "火哨", "Fortress", 2, ["BeagleWeapon", "CardiWeapon"], 48),
        new("AshlockLauncher", "灰毫", "Fortress", 3, ["FirewhistleLauncher"], 38),
        new("HornGrenadeLauncher", "号角", "Fortress", 4, [], 42),
        new("BubbleMaul", "泡泡", "Duelist", 2, ["BeagleWeapon", "CardiWeapon"], 38),
        new("AuroraAxe", "极光", "Duelist", 3, ["BubbleMaul"], 40),
        new("CementMaul", "洋灰", "Duelist", 3, ["BubbleMaul"], 46),
        new("EunectesAxe", "森蚺", "Duelist", 4, ["AuroraAxe", "CementMaul"], 38),
        new("MatterhornBlade", "角峰", "PrimalProtector", 2, ["BeagleWeapon", "CardiWeapon"], 34),
        new("PhilaeBlade", "菲莱", "PrimalProtector", 3, ["MatterhornBlade"], 30),
        new("BasslineBlade", "响石", "PrimalProtector", 3, ["MatterhornBlade"], 34),
        new("UnderflowBlade", "裂响", "PrimalProtector", 3, ["MatterhornBlade"], 36),
        new("YuBlade", "余", "PrimalProtector", 4, ["PhilaeBlade", "BasslineBlade", "UnderflowBlade"], 30),
        new("SanbyBlade", "珊比", "PrimalProtector", 4, ["PhilaeBlade", "BasslineBlade", "UnderflowBlade"], 26),
    ];
    internal static DefenderRouteNode Find(Item item) => item.ModItem?.Mod.Name == "ArknightsMod"
        ? Nodes.FirstOrDefault(n => n.Name == item.ModItem.Name) : null;
    internal static DefenderRouteNode Find(string name) => Nodes.FirstOrDefault(n => n.Name == name);
}
