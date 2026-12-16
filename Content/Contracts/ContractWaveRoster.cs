using System;
using Terraria.ModLoader;
using static ArknightsMod.Content.Contracts.ContractRules;
using Reunion = ArknightsMod.Content.NPCs.Enemy.ThroughChapter4;
using Tundra = ArknightsMod.Content.NPCs.Enemy.Chapter6;
using Sea = ArknightsMod.Content.NPCs.Enemy.Seamonster;
using Colossus = ArknightsMod.Content.NPCs.Enemy.OF.Mudstone_Colossus.Mudstone_Colossus;
using AcidSlug = ArknightsMod.Content.NPCs.Enemy.GT.AcidOgSlug;
using Rioter = ArknightsMod.Content.NPCs.Enemy.Rioter.Rioter;
using Eraser = ArknightsMod.Content.NPCs.Enemy.OF.Red_label_Erase.Red_label_Erasee;
using Penetrator = ArknightsMod.Content.NPCs.Enemy.OF.Red_Label_Penetration.Red_Label_Penetration;
using Raptor = ArknightsMod.Content.NPCs.Enemy.ThroughChapter4.RaptorDrone.RaptorDrone;
using Zombie = ArknightsMod.Content.NPCs.Enemy.TillChapter7.InsaneZombieL;
using Mutant = ArknightsMod.Content.NPCs.Friendly.CannotOriginiutant;

namespace ArknightsMod.Content.Contracts;

internal static class ContractWaveRoster
{
    // F = foot, R = runner, S = shooter, A = airborne, E = elite. Adjacent entries
    // enter as a pair from opposite portals. Even waves mirror their order.
    // Every four-unit reinforcement group is balanced on its own and arrives
    // before the last formation, so higher risk preserves the intended finish.
    private const string Ground = "FRRFFSSFRFFR", Mixed = "FRRFSAASRFFR", Guard = "FRRFFSSFEAAE",
        Column = "RAAREFFESRRS", Heavy = "ERRESAASEFFE";

    private sealed record Wave(int Limit, int Interval, string Opening, string Middle, string Finish, string Reserve)
    {
        internal readonly string[] Formations =
        [
            Opening + Middle + Finish,
            Opening + Middle + Reserve[..4] + Finish,
            Opening + Middle + Reserve[..8] + Finish,
            Opening + Middle + Reserve + Finish
        ];
    }

    private static readonly Wave[][] Script =
    [
        // Teach ground combat, then air cover, then a single elite before the pincer.
        [
            new(8, 33, "FFFRRF", "FRSF", "FSFF", Ground),
            new(9, 31, "FFFRSF", "FSSFRA", "SFARFS", Mixed),
            new(10, 29, "RSSFARRA", "SFRAFRES", "SFFSAR", Mixed),
            new(11, 27, "RSAFFARF", "SFFSAERF", "ERFAFSSRFE", Guard)
        ],
        // Introduce elite escorts under air cover before the final shield line.
        [
            new(10, 29, "RFFRRS", "SRFSAF", "SAAFFR", Mixed),
            new(11, 27, "RSARSFFR", "SFFSRAAF", "SARSFF", Mixed),
            new(12, 25, "FASRAFSA", "ASRAARRF", "ESFRAFFSR", Guard),
            new(13, 23, "ARRFFFSRRA", "ARSFFSSRAE", "RSFFEARSE", Guard),
            new(14, 22, "FAASSRRASF", "ERAERAFSFRSF", "EFAERFSEESR", Column)
        ],
        // Alternate rushes and ranged pressure. Save the dense ground formation for the end.
        [
            new(12, 25, "AFFRRSSR", "FSRFSAAF", "FARSSF", Mixed),
            new(13, 23, "RRSFRRFA", "RRFSRRFA", "RSSFARRFA", Mixed),
            new(14, 22, "SAFRASFRAS", "SAASFFSARS", "SFAFESSRR", Guard),
            new(15, 21, "SRRFERRAAF", "RAARSFFSAE", "FASRFSRFERRE", Guard),
            new(16, 20, "RFARRSASRAFR", "RFARESRAFESR", "EFSEARSEFASR", Column),
            new(17, 19, "RAAEFARFSRSF", "FREFAEEARAFRSS", "ASEFFEESAERFES", Column)
        ],
        // Use fast flanks and fliers in wave six, then concentrate elites in the last push.
        [
            new(14, 22, "SRFAAFRAFR", "RSFFARSA", "FSAFRESA", Guard),
            new(15, 21, "RFRASRRFFR", "SEFRRSARFA", "FSAFRFSRE", Guard),
            new(16, 20, "SERSFARSFAAS", "EAFSARSFAR", "SFRRAESFEFS", Column),
            new(17, 19, "RASRRFSEFASR", "ASFRESFAASRE", "EFSARESFARESR", Column),
            new(18, 18, "EFSRARRARSSF", "ASRFSEFRAEESAF", "SREAREERRSFAFE", Column),
            new(19, 17, "AARFRRAEERRFAS", "SAFERREFASARSE", "EARRSESAESRREAFR", Column),
            new(20, 16, "FEAFFFSRAERASSER", "FEEAASRFEASSREFR", "ERAEEAFSEFSERFEA", Heavy)
        ]
    ];

    // Type resolution is deliberately deferred until use (tML content IDs are not
    // assigned when static members are initialized). Boss-bound summons, timed
    // sortie NPCs, passive critters and placeable/quest NPCs stay out of these pools.
    private static Func<int> N<T>() where T : ModNPC => ModContent.NPCType<T>;
    private static readonly Func<int>[][][] Roster =
    [
        [
            [N<Reunion.OriginiumSlug>(), N<Reunion.OriginiumSlugAlpha>(), N<Reunion.OriginiumSlugBeta>(),
             N<AcidSlug>(), N<Reunion.Soldier>(), N<Reunion.LightShield>(), N<Reunion.RockCrab>(), N<Rioter>()],
            [N<Reunion.Hound>(), N<Reunion.HoundPro>(), N<Reunion.DoubleSword>()],
            [N<Reunion.Crossbowman>(), N<Reunion.Caster>(), N<Reunion.CrossbowmanLeader>(), N<Reunion.FieryOriginiumSlugNPC>(), N<Penetrator>()],
            [N<Reunion.Drone>(), N<Reunion.DroneII>()],
            [N<Reunion.ShieldGuard>(), N<Reunion.SoldierLeader>()]
        ],
        [
            [N<Tundra.SnowSoldier>(), N<Reunion.Soldier>(), N<Reunion.LightShield>(), N<Reunion.RockCrab>()],
            [N<Tundra.SnowHound>(), N<Reunion.HoundPro>(), N<Reunion.DoubleSword>()],
            [N<Tundra.SnowSniper>(), N<Tundra.SnowCaster>(), N<Reunion.CrossbowmanLeader>(), N<Reunion.Seniorcaster>(), N<Reunion.MortarGunner>(), N<Penetrator>()],
            [N<Reunion.DroneII>(), N<Reunion.ArtsMasterA1>()],
            [N<Tundra.IceCleaver>(), N<Reunion.ShieldGuard>(), N<Eraser>(), N<Reunion.SoldierLeader>()]
        ],
        [
            [N<Sea.PocketSeaCrawler>(), N<Tundra.SnowSoldier>(), N<Reunion.Soldier>()],
            [N<Sea.ShellSeaRunner>(), N<Tundra.SnowHound>(), N<Reunion.DoubleSword>()],
            [N<Sea.DeepSeaSlider>(), N<Tundra.SnowSniper>(), N<Reunion.MortarGunner>(), N<Tundra.SnowCaster>(), N<Sea.NourishedPiercer>(), N<Penetrator>()],
            [N<Sea.FloatingSeaDrifter>(), N<Reunion.ArtsMasterA1>(), N<Reunion.ArtsMasterA2>()],
            [N<Tundra.IceCleaver>(), N<Mutant>(), N<Sea.PrimalSeaPiercer>(), N<Eraser>()]
        ],
        [
            [N<Sea.PocketSeaCrawler>(), N<Zombie>(), N<Tundra.SnowSoldier>()],
            [N<Sea.BasinSeaReaper>(), N<Sea.ShellSeaRunner>(), N<Tundra.SnowHound>(), N<Reunion.DoubleSword>()],
            [N<Sea.NourishedPiercer>(), N<Sea.DeepSeaSlider>(), N<Reunion.Seniorcaster>(), N<Reunion.MortarGunner>(), N<Penetrator>()],
            [N<Sea.FloatingSeaDrifter>(), N<Reunion.ArtsMasterA2>(), N<Raptor>()],
            [N<Sea.PrimalSeaPiercer>(), N<Mutant>(), N<Tundra.IceCleaver>(), N<Eraser>(), N<Colossus>()]
        ]
    ];

    internal static int Waves(int stage) => Script[stage].Length;
    internal static int Count(int stage, int wave, int surge)
        => Script[stage][wave - 1].Formations[surge].Length;
    internal static int Concurrent(int stage, int wave, int surge)
        => Math.Min(23, Script[stage][wave - 1].Limit + surge);

    // Values are idle ticks after a pair. A full field consumes the pause too.
    internal static int DelayAfter(int stage, int wave, int surge, int spawned)
    {
        var row = Script[stage][wave - 1];
        if (spawned == row.Opening.Length)
            return 59;
        if (spawned == row.Formations[surge].Length - row.Finish.Length)
            return wave == Waves(stage) ? 119 : 74;
        return row.Interval;
    }

    internal static Unit Plan(int stage, int wave, int surge, int index)
    {
        string formation = Script[stage][wave - 1].Formations[surge];
        char code = formation[index];
        byte job = code switch
        {
            'F' => Foot, 'R' => Runner, 'S' => Shooter, 'A' => Flyer, 'E' => Elite,
            _ => throw new InvalidOperationException($"Unknown contract role {code}")
        };
        int occurrence = 0;
        for (int i = 0; i < index; i++)
            if (formation[i] == code) occurrence++;

        var pool = Roster[stage][job];
        return new Unit(pool[(wave - 1 + occurrence) % pool.Length](), job);
    }

    internal readonly record struct EnemyStats(int Life, int Defense);
    private readonly record struct Band(int MinLife, int MaxLife, float NativeLife, int Armor, int NativeArmorCap, int Power);
    private static readonly Band[] Bands =
    [
        new(38, 100, .75f, 1, 7, 8),
        new(130, 265, 1.35f, 5, 11, 19),
        new(350, 610, 2.15f, 12, 16, 33),
        new(780, 1250, 3.4f, 22, 22, 52)
    ];

    internal static EnemyStats Stats(int stage, int wave, byte job, int nativeLife, int nativeDefense)
    {
        var band = Bands[stage];
        float weight = job switch { Runner => .78f, Shooter => .85f, Flyer => .88f, Elite => 1.95f, _ => 1f };
        float waveScale = 1f + (wave - 1) * .09f;
        int life = (int)(Math.Clamp(nativeLife * band.NativeLife, band.MinLife, band.MaxLife) * weight * waveScale);
        int defense = band.Armor + Math.Clamp(nativeDefense, 0, band.NativeArmorCap) + (wave - 1) / 2
            + (job == Elite ? 4 + stage * 2 : 0);
        return new EnemyStats(life, defense);
    }

    internal static float DamageScale(int stage, int wave, int raw, int rank)
    {
        if (raw <= 0) return 1f;
        var band = Bands[stage];
        // Retain a dangerous hit's advantage over a weak shot, without passing
        // unbounded native damage into an earlier progression band.
        float target = band.Power * (.74f + .53f * raw / (raw + 16f))
            * (1f + (wave - 1) * .045f);
        return target * Pressure(rank) / raw;
    }
}
