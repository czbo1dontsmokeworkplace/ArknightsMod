using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Runtime.InteropServices;
using ArknightsMod.Content.Tiles;
using ArknightsMod.Content.Tiles.Infrastructure.Elevators;
using Terraria.DataStructures;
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
    // Third base revision: inclusive source rectangle (4126,114)..(5433,416).
    // The stage key changes once with this blueprint. Retain the previous deck,
    // including player construction and storage, under its original save key.
    public override string Key => base.Key + "_BaseV3";
    private const int Width = 1800, Height = 700, Ground = 463;
    private const int BlueprintWidth = 1308, BlueprintHeight = 303;
    internal const int OriginX = Width / 2 - BlueprintWidth / 2, OriginY = Ground - BlueprintHeight;
    internal const int EntryX = OriginX + 475, EntryY = OriginY + 127;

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

            var tileIds = ReadPalette(reader, name => ModContent.TryFind<ModTile>(name, out var modTile)
                ? (ushort)modTile.Type : throw new InvalidDataException($"Unknown Rhodes Island landship tile: {name}"));
            var wallIds = ReadPalette(reader, name => ModContent.TryFind<ModWall>(name, out var modWall)
                ? (ushort)modWall.Type : throw new InvalidDataException($"Unknown Rhodes Island landship wall: {name}"));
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

            int elevator = ModContent.TileType<ElevatorTile>();
            var cabins = new List<Point16>();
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
                    if (tile.HasTile && tile.TileType == elevator && tile.TileFrameX == 0 && tile.TileFrameY == 0)
                        cabins.Add(new Point16(OriginX + x, OriginY + y));
                }
                progress.Set(.50f + .49f * (x + 1) / BlueprintWidth);
            }

            // This export contains the cabin tiles but no entity data. Discover
            // stops only after every shaft, platform and button has been restored.
            foreach (Point16 pos in cabins)
            {
                // The designer placed a call button only at the upper landing.
                // Each lower deck has the same clear 2x3 bay beside the cabin.
                foreach (int offset in new[] { 128, 170, 212, 253, 297 })
                {
                    int floor = OriginY + offset;
                    for (int dx = 0; dx < 2; dx++)
                    for (int dy = 0; dy < 3; dy++)
                    {
                        Tile button = Main.tile[pos.X + 4 + dx, floor - 3 + dy];
                        button.HasTile = true;
                        button.TileType = (ushort)ModContent.TileType<ElevatorButtonTile>();
                        button.TileFrameX = (short)(17 * dx);
                        button.TileFrameY = (short)(17 * dy);
                    }
                }
                if (TileEntity.ByPosition.ContainsKey(pos)) continue;
                int id = ModContent.GetInstance<TEElevator>().Place(pos.X, pos.Y);
                if (TileEntity.ByID.TryGetValue(id, out var entity) && entity is TEElevator cabin)
                    cabin.ScanFloors();
            }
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
