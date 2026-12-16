namespace ArknightsMod.Content.NPCs.Friendly;

public sealed partial class ExusiaiAmmoVendor
{
    // Prices in copper per round. Preserve the original source tier and exclude infinite pouches and coin ammo. Redemption energy packs are reusable.
    private static readonly (string,int,Unlock)[] Vanilla=[
        ("MusketBall",8,Unlock.Base),("SilverBullet",18,Unlock.Evil),("TungstenBullet",18,Unlock.Evil),
        ("MeteorShot",22,Unlock.Evil),("PartyBullet",30,Unlock.Base),("CrystalBullet",38,Unlock.Hardmode),
        ("CursedBullet",40,Unlock.Hardmode),("IchorBullet",46,Unlock.Hardmode),("HighVelocityBullet",44,Unlock.Hardmode),
        ("ExplodingBullet",48,Unlock.Hardmode),("GoldenBullet",42,Unlock.Hardmode),("NanoBullet",65,Unlock.Plantera),
        ("VenomBullet",65,Unlock.Plantera),("ChlorophyteBullet",75,Unlock.AllMechs),("MoonlordBullet",100,Unlock.MoonLord),
        ("WoodenArrow",5,Unlock.Base),("FlamingArrow",9,Unlock.Base),("FrostburnArrow",9,Unlock.Base),
        ("UnholyArrow",18,Unlock.Evil),("JestersArrow",23,Unlock.Evil),("HellfireArrow",34,Unlock.Skeletron),
        ("BoneArrow",30,Unlock.Skeletron),("CursedArrow",42,Unlock.Hardmode),("IchorArrow",46,Unlock.Hardmode),
        ("HolyArrow",44,Unlock.Hardmode),("ChlorophyteArrow",75,Unlock.AllMechs),("VenomArrow",65,Unlock.Plantera),
        ("MoonlordArrow",100,Unlock.MoonLord),
        ("Seed",8,Unlock.Base),("SandBlock",12,Unlock.Base),("Gel",12,Unlock.Base),("Flare",12,Unlock.Base),
        ("BlueFlare",12,Unlock.Base),("PoisonDart",18,Unlock.Evil),("CrystalDart",40,Unlock.Hardmode),
        ("CursedDart",38,Unlock.Hardmode),("IchorDart",44,Unlock.Hardmode),
        ("RocketI",55,Unlock.Plantera),("RocketII",80,Unlock.Plantera),("RocketIII",90,Unlock.Golem),
        ("RocketIV",110,Unlock.Martians),("ClusterRocketI",120,Unlock.Martians),("ClusterRocketII",150,Unlock.Martians),
        ("MiniNukeI",205,Unlock.Martians),("MiniNukeII",260,Unlock.Martians),
        ("DryRocket",65,Unlock.Plantera),("WetRocket",65,Unlock.Plantera),("LavaRocket",85,Unlock.Plantera),("HoneyRocket",85,Unlock.Plantera),
        ("Stake",55,Unlock.Plantera),("Nail",65,Unlock.Plantera),("CandyCorn",55,Unlock.Plantera),
        ("ExplosiveJackOLantern",85,Unlock.Plantera),("StyngerBolt",65,Unlock.Golem),
        ("GreenSolution",150,Unlock.AnyMech),("BlueSolution",180,Unlock.AnyMech),
        ("PurpleSolution",180,Unlock.AnyMech),("RedSolution",180,Unlock.AnyMech),("DarkBlueSolution",180,Unlock.AnyMech)
    ];

    private static readonly (string,int,Unlock)[] CalamityAmmo=[
        ("FlashRound",20,Unlock.Base),("CinderArrow",50,Unlock.Hardmode),("MarksmanRound",55,Unlock.Hardmode),
        ("VeriumBolt",56,Unlock.Cryogen),("HallowPointRound",58,Unlock.AnyMech),
        ("IcicleArrow",66,Unlock.Plantera),("HailstormBullet",66,Unlock.Plantera),
        ("SproutingArrow",65,Unlock.Plantera),("DryadsTear",65,Unlock.Plantera),
        ("MortarRound",70,Unlock.Golem),("RubberMortarRound",74,Unlock.Golem),("HyperiusBullet",78,Unlock.Golem),
        ("BubonicRound",84,Unlock.Plaguebringer),("HolyFireBullet",125,Unlock.MoonLord),("ElysianArrow",125,Unlock.MoonLord),
        ("BloodfireBullet",145,Unlock.Providence),("BloodfireArrow",145,Unlock.Providence),
        ("GodSlayerSlug",210,Unlock.Devourer),("VanquisherArrow",210,Unlock.Devourer)
    ];

    private static readonly (string,int,Unlock)[] RedemptionAmmo=[
        ("AquaArrow",16,Unlock.Base),("MoonflareArrow",25,Unlock.Thorn),("XenomiteBullet",27,Unlock.Thorn),
        ("BileArrow",58,Unlock.Janitor),("BileBullet",62,Unlock.Janitor),("EnergyPack",140,Unlock.Volt)
    ];
}
