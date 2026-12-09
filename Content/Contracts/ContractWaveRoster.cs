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
    // Ordered left/right pairs. Even-numbered waves mirror the order automatically
    // through ContractRun's lane parity. Each repeated block rotates its monster types.
    private sealed record Wave(int BaseCount, int Limit, int Interval, string Jobs);
    private static readonly Wave[][] Script =
    [
        [
            new(14, 8, 33, "FRFRFFFS"),
            new(18, 9, 31, "FSSFRAFF"),
            new(22, 10, 29, "FRASFFSA"),
            new(26, 11, 27, "EFFSRAFS")
        ],
        [
            new(18, 10, 29, "FRFFRSSA"),
            new(22, 11, 27, "FSFRSASF"),
            new(25, 12, 25, "ARFFAAFS"),
            new(29, 13, 23, "ESFRSFAR"),
            new(33, 14, 22, "ERSSFAFE")
        ],
        [
            new(22, 12, 25, "FRSFAFRS"),
            new(25, 13, 23, "FRRRASFR"),
            new(29, 14, 22, "SAFSFSSR"),
            new(32, 15, 21, "ERAAFSRF"),
            new(36, 16, 20, "ESFRFSAE"),
            new(40, 17, 19, "ERASFSRE")
        ],
        [
            new(26, 14, 22, "FSRARFRS"),
            new(29, 15, 21, "ARRFSRFA"),
            new(33, 16, 20, "SSAFEFAS"),
            new(37, 17, 19, "ERAAFSRE"),
            new(40, 18, 18, "ESRFSERA"),
            new(44, 19, 17, "ERASRFAE"),
            new(48, 20, 16, "EASRFSAE")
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
        => Math.Min(60, Script[stage][wave - 1].BaseCount + 4 * surge);
    internal static int Concurrent(int stage, int wave, int surge)
        => Math.Min(23, Script[stage][wave - 1].Limit + surge);
    internal static int DeployEvery(int stage, int wave) => Script[stage][wave - 1].Interval;

    // Opening packets retain the wave's identity. Later packets braid the main
    // formation with a role-specific reserve and a rotated echo. This makes a
    // ranged opening turn into a charge or vice versa without changing caps.
    private static string Packet(int stage, int wave, int block)
    {
        string opening = Script[stage][wave - 1].Jobs;
        if (stage == 0 || block == 0)
            return opening;
        if (block % 3 == 1)
            return stage switch
            {
                1 => wave == Waves(stage) ? "RSFESFRF" : wave % 2 == 0 ? "FRFSRRFA" : "FSFASRFS",
                2 => wave >= Waves(stage) - 1 ? "ASFERRSF" : wave % 2 == 0 ? "RFSRASFF" : "FSFRASAS",
                _ => wave >= Waves(stage) - 2 ? "ESRFRASE" : wave % 2 == 0 ? "ARFSAFRE" : "FSREASAF"
            };

        // Shift by an odd number, so repeat formations switch lanes. Strong
        // formations deliberately never roll consecutive Elites on each lane.
        int offset = 1 + 2 * ((stage + wave + block) % 4);
        return opening[offset..] + opening[..offset];
    }

    internal static Unit Plan(int stage, int wave, int index)
    {
        const int packetSize = 8;
        int block = index / packetSize, cell = index % packetSize;
        string packet = Packet(stage, wave, block);
        char code = packet[cell];
        byte job = code switch { 'R' => Runner, 'S' => Shooter, 'A' => Flyer, 'E' => Elite, _ => Foot };
        int occurrence = 0;
        for (int i = 0; i < cell; i++)
            if (packet[i] == code) occurrence++;
        for (int b = 0; b < block; b++)
            foreach (char role in Packet(stage, wave, b))
                if (role == code) occurrence++;

        var pool = Roster[stage][job];
        // Repeats advance across packets regardless of formation.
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
