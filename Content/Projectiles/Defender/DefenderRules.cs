using ArknightsMod.Content.Items.Weapons.Defender;
using ArknightsMod.Content.Items.Weapons.Defender.Horn;
using ArknightsMod.Players;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.Defender;

internal static class DefenderRules
{
    private const string Art = "ArknightsMod/Content/Projectiles/Defender/";
    internal static bool IsWeapon(Item item) => item.ModItem is DefenderWeapon or HornGrenadeLauncher;
    internal static bool IsFortress(Item item) => item.ModItem is HornGrenadeLauncher or FirewhistleLauncher;
    internal static bool IsDuelist(Item item) => DefenderRouteCatalog.Find(item)?.Branch == "Duelist";
    internal static bool IsSentinel(Item item) => DefenderRouteCatalog.Find(item)?.Branch == "SentinelProtector";
    internal static bool IsPrimal(Item item) => DefenderRouteCatalog.Find(item)?.Branch == "PrimalProtector";
    internal static bool SkillActive(Player player) => IsWeapon(player.HeldItem)
        && (player.whoAmI == Main.myPlayer
            ? player.GetModPlayer<WeaponPlayer>() is { SkillActive: true } skills
                && skills.CurrentSkill?.Key.Item == player.HeldItem.ModItem.Name
            : player.GetModPlayer<DefenderCombatPlayer>() is var remote && remote.RemoteSkill >= 0
                && remote.RemoteItem == player.HeldItem.type && Main.GameUpdateCount <= remote.RemoteUntil);
    internal static int SkillIndex(Player player) => player.whoAmI == Main.myPlayer
        ? player.GetModPlayer<WeaponPlayer>().Skill : player.GetModPlayer<DefenderCombatPlayer>().RemoteSkill;
    internal static int SkillTime(Player player) => player.whoAmI == Main.myPlayer
        ? player.GetModPlayer<WeaponPlayer>().SkillTimer : player.GetModPlayer<DefenderCombatPlayer>().RemoteTime;
    internal static bool Skill(Player player, int index) => SkillActive(player)
        && SkillIndex(player) == index;
    internal static float WeaponLength(Item item) => item.ModItem?.Name switch
    {
        "CardiWeapon" => 52.56f,
        "CuoraWeapon" => 70.92f,
        "DN_Weapon" => 59.60f,
        "Vulcan_Weapon" => 36f,
        "CroissantHammer" => 80f,
        "HeavyrainBlade" => 82f,
        "LutonHammer" => 48f,
        "MudrockHammer" => 99f,
        "CzernyBlade" => 45f,
        "HoshigumaBlazingBlade" => 85f,
        "AuroraAxe" => 84f,
        "CementMaul" => 88f,
        "EunectesAxe" => 93f,
        "MatterhornBlade" => 48f,
        "PhilaeBlade" => 74f,
        "BasslineBlade" => 45f,
        "UnderflowBlade" => 57f,
        "YuBlade" => 52f,
        "SanbyBlade" => 55f,
        "NianWeapon" => 118f,
        _ => item.ModItem is RoutedDefenderWeapon ? 65f : 60f
    };
    internal static DamageClass AttackClass(Player player) => IsFortress(player.HeldItem) ? DamageClass.Ranged
        : IsSentinel(player.HeldItem) ? DamageClass.Magic
        : DefenderRouteCatalog.Find(player.HeldItem)?.Branch == "ArtsProtector" && SkillActive(player) ? DamageClass.Magic
        : player.HeldItem.ModItem?.Name == "YuBlade" && Skill(player, 1) ? DamageClass.Magic
        : player.HeldItem.ModItem?.Name == "NianWeapon" && Skill(player, 0) ? DamageClass.Magic : DamageClass.Melee;
    private const string ItemArt = "ArknightsMod/Content/Items/Weapons/Defender/";
    // A null hand is intentional. A shield bash, for instance, needs no sword on the back.
    internal static string MainArt(Item item) => MainArt(item.ModItem?.Name);
    internal static string ShieldArt(Item item) => ShieldArt(item.ModItem?.Name);
    internal static string Icon(string name) => name switch
    {
        "AuroraAxe" => ShieldArt(name),
        "HeavyrainBlade" or "UnderflowBlade" => ShieldArt(name),
        _ => MainArt(name) ?? ShieldArt(name)
    };
    private static string MainArt(string name) => name switch
    {
        "BeagleWeapon" => Art + "Beagle/MGL_Sword",
        "CardiWeapon" => Art + "Caridgan/Cardi_Sword",
        "CuoraWeapon" => Art + "Cuora/Cuora_Bat",
        "CroissantHammer" => Art + "Equipment/05Main",
        "HeavyrainBlade" => Art + "Equipment/07Main",
        "NianWeapon" => Art + "Nian/NianSword",
        "LutonHammer" => Art + "Equipment/10Main",
        "Vulcan_Weapon" => Art + "Vulcan/Vulcan_Hammer",
        "MudrockHammer" => Art + "Equipment/12Main",
        "LiskarmPistol" => Art + "Equipment/13Main",
        "BlitzPistol" => Art + "Equipment/14Main",
        "JessicaLiberatedGun" => Art + "Equipment/15Main",
        "MechanistGun" => Art + "Equipment/16Main",
        "FaithMixer" => Art + "Equipment/17Main",
        "DN_Weapon" => Art + "Durnar/DN_Sword",
        "CzernyBlade" => Art + "Equipment/21Main",
        "HoshigumaBlazingBlade" => Art + "Equipment/22Main",
        "FirewhistleLauncher" => Art + "Equipment/23Main",
        "AshlockLauncher" => Art + "Equipment/24Main",
        "HornGrenadeLauncher" => ItemArt + "Horn/HornMortar",
        "AuroraAxe" => Art + "Equipment/27Main",
        "CementMaul" => Art + "Equipment/28Main",
        "EunectesAxe" => Art + "Equipment/29Main",
        "MatterhornBlade" => Art + "Equipment/30Main",
        "PhilaeBlade" => Art + "Equipment/31Main",
        "BasslineBlade" => Art + "Equipment/32Main",
        "UnderflowBlade" => Art + "Equipment/33Main",
        "YuBlade" => Art + "Equipment/34Main",
        "SanbyBlade" => Art + "Equipment/35Main",
        _ => null
    };
    private static string ShieldArt(string name) => name switch
    {
        "NoirShield" => Art + "NoirCorne/NoirShield_Projectile",
        "BeagleWeapon" => Art + "Beagle/MGL_Shield",
        "CardiWeapon" => Art + "Caridgan/Cardi_Shield",
        "CuoraWeapon" => Art + "Cuora/Cuora_Shield",
        "CroissantHammer" => Art + "Equipment/05Shield",
        "BisonShield" => Art + "Equipment/06Shield",
        "HeavyrainBlade" => Art + "Equipment/07Shield",
        "HoshigumaShield" => ItemArt + "HoshigumaShield",
        "NianWeapon" => Art + "Nian/NianShield",
        "LutonHammer" => Art + "Equipment/10Shield",
        "Vulcan_Weapon" => Art + "Vulcan/Vulcan_Shield",
        "LiskarmPistol" => Art + "Equipment/13Shield",
        "BlitzPistol" => Art + "Equipment/14Shield",
        "JessicaLiberatedGun" => Art + "Equipment/15Shield",
        "DN_Weapon" => Art + "Durnar/DN_Shield",
        "AsbestosBlade" => Art + "Equipment/19Shield",
        "ShalemBlade" => Art + "Equipment/20Shield",
        "CzernyBlade" => Art + "Equipment/21Shield",
        "HoshigumaBlazingBlade" => Art + "Equipment/22Shield",
        "FirewhistleLauncher" => Art + "Equipment/23Shield",
        "AshlockLauncher" => Art + "Equipment/24Shield",
        "HornGrenadeLauncher" => ItemArt + "Horn/HornShield",
        "BubbleMaul" => Art + "Equipment/26Shield",
        "AuroraAxe" => Art + "Equipment/27Shield",
        "MatterhornBlade" => Art + "Equipment/30Shield",
        "PhilaeBlade" => Art + "Equipment/31Shield",
        "BasslineBlade" => Art + "Equipment/32Shield",
        "UnderflowBlade" => Art + "Equipment/33Shield",
        "YuBlade" => Art + "Equipment/34Shield",
        "SanbyBlade" => Art + "Equipment/35Shield",
        _ => null
    };
    internal static Color Color(Item item) => item.ModItem?.Name switch
    {
        "BisonShield" => new Color(112, 158, 191),
        "HeavyrainBlade" => new Color(166, 197, 172),
        "HoshigumaShield" => new Color(120, 182, 155),
        "LutonHammer" => new Color(119, 187, 221),
        "BlitzPistol" => new Color(255, 227, 160),
        "JessicaLiberatedGun" => new Color(222, 176, 118),
        "MechanistGun" => new Color(128, 207, 206),
        "FaithMixer" => new Color(240, 211, 145),
        "AsbestosBlade" => new Color(142, 214, 189),
        "ShalemBlade" => new Color(185, 90, 145),
        "CzernyBlade" => new Color(226, 207, 156),
        "HoshigumaBlazingBlade" => new Color(244, 126, 89),
        "AshlockLauncher" => new Color(213, 186, 149),
        "BubbleMaul" => new Color(202, 178, 135),
        "AuroraAxe" => new Color(164, 222, 237),
        "CementMaul" => new Color(201, 180, 155),
        "MatterhornBlade" => new Color(182, 193, 161),
        "PhilaeBlade" => new Color(172, 122, 205),
        "BasslineBlade" => new Color(228, 193, 110),
        "UnderflowBlade" => new Color(182, 156, 195),
        "YuBlade" => new Color(240, 155, 95),
        "SanbyBlade" => new Color(164, 215, 154),
        "DN_Weapon" or "LiskarmPistol" => new Color(135, 180, 255),
        "NianWeapon" => new Color(255, 100, 80),
        "Vulcan_Weapon" or "MudrockHammer" => new Color(195, 160, 115),
        "EunectesAxe" => new Color(145, 235, 120),
        _ => DefenderRouteCatalog.Find(item)?.Branch switch {
            "PrimalProtector" => new Color(180, 130, 220),
            "ArtsProtector" => new Color(170, 130, 240),
            "SentinelProtector" => new Color(135, 200, 255),
            "Duelist" => new Color(150, 220, 185),
            _ => new Color(255, 205, 135)
        }
    };
}
