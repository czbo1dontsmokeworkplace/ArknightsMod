using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Runtime.InteropServices;
using ArknightsMod.Content.Tiles.Infrastructure;
using InnoVault.Scenarios;
using InnoVault.Scenarios.Presets;
using Terraria;
using Terraria.ID;
using Terraria.IO;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.WorldBuilding;

namespace ArknightsMod.Content.OperatorSupport;

/// <summary>The original designed landship, in a separate persistent stage from the legacy deck.</summary>
public sealed class RhodesIslandLandship : VaultScenario
{
    internal const string AssetPath = "Assets/Structures/RhodesIslandLandship.shstruct";
    private const int Width = 1200, Height = 500, Ground = 300;
    private const int BlueprintWidth = 391, BlueprintHeight = 108;
    private const int OriginX = Width / 2 - BlueprintWidth / 2, OriginY = Ground - BlueprintHeight;
    // Use the original arrival point inside the ship. The blueprint has an open
    // three-tile-high corridor here, above the next solid layer.
    private const int EntryX = Width / 2, EntryY = Ground - 12;

    internal static bool HasBlueprint => ModContent.GetInstance<ArknightsMod>().FileExists(AssetPath);

    protected override void Compose(ScenarioComposer composer)
    {
        var anchors = new ScenarioAnchors();
        anchors.Add(ScenarioAnchors.Entry, EntryX, EntryY);
        anchors.Add(ScenarioAnchors.Spawn, EntryX, EntryY);
        composer.Add(new ScenarioStage(Width, Height)
        {
            Persistence = StagePersistence.Persistent,
            DisplayName = Language.GetText("Mods.ArknightsMod.OperatorTerminal.Hub.ShipLandship"),
            SurfaceLevel = Ground, RockLevel = Height - 26, NoUnderworld = true, SettleLiquids = false,
            Passes = passes => passes.Add(new RestoreBlueprint())
        }).Add(anchors)
          .Add(new ScenarioRules { NoNaturalSpawns = true, NoEvents = true, NoWeather = true })
          .Add(new InheritVanillaProgress { WriteBack = false })
          .Add(new PauseMenuReturn { Text = Language.GetText("Mods.ArknightsMod.OperatorTerminal.Hub.ShipReturn") });
    }

    // A narrow importer for our baked, checked-in 3.1 export. No third-party mod
    // is loaded, no external files are read and the original frames are kept.
    private sealed class RestoreBlueprint() : GenPass("Restore Rhodes Island landship", 1f)
    {
        protected override void ApplyPass(GenerationProgress progress, GameConfiguration configuration)
        {
            using var file = ModContent.GetInstance<ArknightsMod>().GetFileStream(AssetPath);
            using var unzip = new GZipStream(file, CompressionMode.Decompress);
            using var reader = new BinaryReader(unzip);
            if (reader.ReadString() != "STRUCTURE_HELPER_STRUCTURE" ||
                reader.ReadInt32() != BlueprintWidth || reader.ReadInt32() != BlueprintHeight ||
                !reader.ReadBoolean() || reader.ReadString() != "3.1.0")
                throw new InvalidDataException("Wrong Rhodes Island landship export.");

            const ushort oldNonSolid = 695, oldSolid = 697;
            var tileIds = ReadPalette(reader, name =>
            {
                if (name == "ModLoader/UnloadedNonSolidTile") return (ushort)0;
                if (name == "ModLoader/UnloadedSolidTile")
                    return (ushort)ModContent.TileType<BlackBridgeStructureTile>();
                return ModContent.TryFind<ModTile>(name, out var modTile)
                    ? (ushort)modTile.Type : throw new InvalidDataException($"Unknown Rhodes Island landship tile: {name}");
            });
            var wallIds = ReadPalette(reader, name => ModContent.TryFind<ModWall>(name, out var modWall)
                ? (ushort)modWall.Type : throw new InvalidDataException($"Unknown Rhodes Island landship wall: {name}"));
            // This 3.1.0 export has 270 cells of the original missing-wall placeholder
            // without a palette record. Raw 347 is not a vanilla wall, and has no
            // TileIO lookup entry in a newly generated scenario.
            wallIds.TryAdd(347, (ushort)ModContent.WallType<BridgeStructureWall>());
            for (int x = 0; x < BlueprintWidth; x++)
                if (reader.ReadBoolean()) throw new InvalidDataException("Unexpected null-column rules in landship export.");

            const int cells = BlueprintWidth * BlueprintHeight;
            if (reader.ReadInt32() != 5 || !BitConverter.IsLittleEndian)
                throw new InvalidDataException("Unexpected landship data layout.");
            var chunks = new Dictionary<string, byte[]>(StringComparer.Ordinal);
            for (int i = 0; i < 5; i++)
            {
                string name = reader.ReadString();
                int expected = name switch
                {
                    "Terraria/TileTypeData" or "Terraria/WallTypeData" or "Terraria/LiquidData" => cells * 2,
                    "Terraria/TileWallBrightnessInvisibilityData" => cells,
                    "Terraria/TileWallWireStateData" => cells * 8,
                    _ => -1
                };
                if (expected < 0 || reader.ReadInt32() != expected)
                    throw new InvalidDataException($"Unexpected landship column {name}.");
                byte[] bytes = new byte[expected];
                reader.BaseStream.ReadExactly(bytes);
                chunks.Add(name, bytes);
            }

            byte[] tiles = chunks["Terraria/TileTypeData"], walls = chunks["Terraria/WallTypeData"];
            byte[] fluids = chunks["Terraria/LiquidData"], coats = chunks["Terraria/TileWallBrightnessInvisibilityData"];
            byte[] frames = chunks["Terraria/TileWallWireStateData"];
            Main.spawnTileX = EntryX;
            Main.spawnTileY = EntryY;
            for (int x = 0; x < Width; x++)
            {
                for (int y = Ground; y < Height; y++)
                {
                    Tile stone = Main.tile[x, y];
                    stone.HasTile = true;
                    stone.TileType = TileID.Stone;
                }
                progress.Set(.50f * (x + 1) / Width);
            }

            for (int x = 0; x < BlueprintWidth; x++)
            {
                for (int y = 0; y < BlueprintHeight; y++)
                {
                    // StructureHelper 3.1 writes columns from top to bottom.
                    int i = x * BlueprintHeight + y;
                    ushort tileId = BinaryPrimitives.ReadUInt16LittleEndian(tiles.AsSpan(2 * i, 2));
                    ushort wallId = BinaryPrimitives.ReadUInt16LittleEndian(walls.AsSpan(2 * i, 2));
                    Tile tile = Main.tile[OriginX + x, OriginY + y];
                    tile.TileType = tileIds.GetValueOrDefault(tileId, tileId);
                    tile.WallType = wallIds.GetValueOrDefault(wallId, wallId);
                    tile.Get<TileWallWireStateData>() = MemoryMarshal.Read<TileWallWireStateData>(frames.AsSpan(i * 8, 8));
                    tile.Get<TileWallBrightnessInvisibilityData>() =
                        MemoryMarshal.Read<TileWallBrightnessInvisibilityData>(coats.AsSpan(i, 1));
                    tile.Get<LiquidData>() = MemoryMarshal.Read<LiquidData>(fluids.AsSpan(i * 2, 2));
                    if (tileId == oldNonSolid) tile.HasTile = false;
                    if (tileId == oldSolid) { tile.TileFrameX = 0; tile.TileFrameY = 0; }
                }
                progress.Set(.50f + .49f * (x + 1) / BlueprintWidth);
            }

            // The verified historical NBT contains exactly one empty dresser.
            // Recreate its inventory without requiring StructureHelper's NBT class.
            const int DresserX = OriginX + 243, DresserY = OriginY + 46;
            if (Main.tile[DresserX, DresserY].HasTile && Main.tile[DresserX, DresserY].TileType == TileID.Dressers &&
                Chest.FindChest(DresserX, DresserY) < 0)
                Chest.CreateChest(DresserX, DresserY);
            progress.Set(1f);
        }

        private static Dictionary<ushort, ushort> ReadPalette(BinaryReader reader, Func<string, ushort> resolve)
        {
            int count = reader.ReadInt32();
            if (count < 0 || count > 128) throw new InvalidDataException("Unexpected landship palette size.");
            var palette = new Dictionary<ushort, ushort>(count);
            for (int i = 0; i < count; i++) palette.Add(reader.ReadUInt16(), resolve(reader.ReadString()));
            return palette;
        }
    }
}
