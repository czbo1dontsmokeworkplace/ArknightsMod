using System;
using InnoVault.Scenarios;
using InnoVault.Scenarios.Presets;
using Terraria;
using Terraria.ID;
using Terraria.IO;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.WorldBuilding;

namespace ArknightsMod.Content.Contracts;

internal static class ContractPocketBridge
{
    internal static bool InOtherWorld() => ScenarioDirector.InSession && !ScenarioDirector.IsHome;
    internal static bool InContract() => ScenarioDirector.IsIn<ContractPocket>();
    internal static bool Traveling => ScenarioDirector.IsTraveling;
    internal static bool Available => ScenarioDirector.TravelAvailability == ScenarioRejectReason.None;
    internal static bool Enter() => ScenarioDirector.Travel<ContractPocket>(ScenarioAnchors.Entry).Accepted;
    internal static bool Exit() => ScenarioDirector.ReturnHome().Accepted;
}

/// <summary>A single-use Rhodes Island exercise arena in the native InnoVault scenario framework.</summary>
public sealed class ContractPocket : VaultScenario
{
    internal const int ArenaWidth = 420, ArenaHeight = 300, Floor = 120, PortalOffset = 43;

    protected override void Compose(ScenarioComposer composer)
    {
        var anchors = new ScenarioAnchors();
        anchors.Add(ScenarioAnchors.Entry, ArenaWidth / 2, Floor - 1);
        anchors.Add(ScenarioAnchors.Spawn, ArenaWidth / 2, Floor - 1);
        composer
            .Add(new ScenarioStage(ArenaWidth, ArenaHeight)
            {
                Persistence = StagePersistence.Transient,
                DisplayName = Language.GetText("Mods.ArknightsMod.Subworlds.ContractPocket.DisplayName"),
                SurfaceLevel = Floor + 8,
                RockLevel = Floor + 32,
                NoUnderworld = true,
                SettleLiquids = false,
                Passes = passes => passes.Add(new BuildField())
            })
            .Add(anchors)
            .Add(new ScenarioRules
            {
                FixedDayTime = true, FixedTime = 25000, NoNaturalSpawns = true,
                NoEvents = true, NoWeather = true, NoTownNPCs = true,
                FreezeTiles = true, FreezeLiquids = true, FreezeWiring = true
            })
            // Scenarios scopes every edit guard to this arena and leaves
            // weapon/projectile damage and potion use alone. This includes
            // blocks, back walls, slopes, item placement, drills, and blasts.
            .Add(ScenarioProtection.Full())
            .Add(new InheritVanillaProgress { WriteBack = false })
            .Add(new PauseMenuReturn
            {
                Text = Language.GetText("Mods.ArknightsMod.ContractBoard.PocketReturn")
            });
    }

    protected override void OnStart() => Main.NewText(ContractRules.Text("NoArenaEdits"));

    protected override void OnDeactivate(ScenarioTransition transition) => ContractRun.PocketExited(transition);

    private sealed class BuildField() : GenPass("Rhodes Island training field", 1f)
    {
        protected override void ApplyPass(GenerationProgress progress, GameConfiguration configuration)
        {
            progress.Message = ContractRules.Text("Generating");
            Main.spawnTileX = ArenaWidth / 2;
            Main.spawnTileY = Floor - 1;

            // This pass runs only against InnoVault's allocated stage map.
            for (int x = 0; x < ArenaWidth; x++)
            {
                for (int y = Floor; y < ArenaHeight; y++)
                {
                    Tile tile = Main.tile[x, y];
                    tile.HasTile = true;
                    tile.TileType = y < Floor + 4 ? TileID.GrayBrick : TileID.Stone;
                }
                if (Math.Abs(x - ArenaWidth / 2) < 82)
                    for (int y = Floor - 5; y < Floor; y++)
                        Main.tile[x, y].WallType = WallID.GrayBrick;
                progress.Set((x + 1f) / ArenaWidth);
            }
        }
    }
}

/// <summary>Covers direct placement from projectiles and modded tools, which can skip TileLoader.CanPlace.</summary>
public sealed class ContractWorldPlacementGuard : ModSystem
{
    private static bool Locked => ContractPocketBridge.InContract() && !ContractPocketBridge.Traveling
        && !ScenarioProtection.Bypassed;

    public override void Load()
    {
        On_WorldGen.PlaceTile += PlaceTile;
        On_WorldGen.PlaceObject += PlaceObject;
        On_WorldGen.PlaceWall += PlaceWall;
        On_WorldGen.ReplaceTile += ReplaceTile;
        On_WorldGen.ReplaceWall += ReplaceWall;
        On_WorldGen.SlopeTile += SlopeTile;
        On_WorldGen.PoundTile += PoundTile;
    }

    public override void Unload()
    {
        On_WorldGen.PlaceTile -= PlaceTile;
        On_WorldGen.PlaceObject -= PlaceObject;
        On_WorldGen.PlaceWall -= PlaceWall;
        On_WorldGen.ReplaceTile -= ReplaceTile;
        On_WorldGen.ReplaceWall -= ReplaceWall;
        On_WorldGen.SlopeTile -= SlopeTile;
        On_WorldGen.PoundTile -= PoundTile;
    }

    private static bool PlaceTile(On_WorldGen.orig_PlaceTile orig, int x, int y, int type,
        bool mute, bool forced, int player, int style)
        => !Locked && orig(x, y, type, mute, forced, player, style);
    private static bool PlaceObject(On_WorldGen.orig_PlaceObject orig, int x, int y, int type,
        bool mute, int style, int alternate, int random, int direction)
        => !Locked && orig(x, y, type, mute, style, alternate, random, direction);
    private static void PlaceWall(On_WorldGen.orig_PlaceWall orig, int x, int y, int type, bool mute)
    {
        if (!Locked) orig(x, y, type, mute);
    }

    private static bool ReplaceTile(On_WorldGen.orig_ReplaceTile orig, int x, int y, ushort type, int style)
        => !Locked && orig(x, y, type, style);
    private static bool ReplaceWall(On_WorldGen.orig_ReplaceWall orig, int x, int y, ushort type)
        => !Locked && orig(x, y, type);
    private static bool SlopeTile(On_WorldGen.orig_SlopeTile orig, int x, int y, int slope, bool noEffects)
        => !Locked && orig(x, y, slope, noEffects);
    private static bool PoundTile(On_WorldGen.orig_PoundTile orig, int x, int y)
        => !Locked && orig(x, y);
}