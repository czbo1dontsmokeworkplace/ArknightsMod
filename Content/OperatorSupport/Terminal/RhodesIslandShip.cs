using InnoVault.Scenarios;
using InnoVault.Scenarios.Presets;
using Terraria;
using Terraria.GameContent.Events;
using Terraria.ID;
using Terraria.IO;
using Terraria.Localization;
using Terraria.WorldBuilding;

namespace ArknightsMod.Content.OperatorSupport;

/// <summary>Editable character staging area; deliberately does not install any contract rules or protection.</summary>
public sealed class RhodesIslandShip : VaultScenario
{
    private const int Width = 300, Height = 260, Deck = 109;
    internal static bool AboardLandship => ScenarioDirector.IsIn<RhodesIslandLandship>();
    internal static bool IsAboard => AboardLandship || ScenarioDirector.IsIn<RhodesIslandShip>();

    internal static string BlockReason(Player p)
    {
        if (Main.netMode != NetmodeID.SinglePlayer) return "ShipSinglePlayer";
        if (ScenarioDirector.IsTraveling) return "ShipBusy";
        if (IsAboard) return null;
        if (ScenarioDirector.InSession && !ScenarioDirector.IsHome) return "ShipHomeOnly";
        if (p.dead || DD2Event.Ongoing || Main.invasionType > 0 || Main.snowMoon || Main.pumpkinMoon)
            return "ShipBusy";
        foreach (NPC npc in Main.ActiveNPCs)
            if (npc.boss) return "ShipBusy";
        return ScenarioDirector.TravelAvailability == ScenarioRejectReason.None ? null : "ShipUnavailable";
    }

    internal static bool Travel(bool returning, bool landship)
    {
        if (returning)
        {
            bool leaving = ScenarioDirector.ReturnHome().Accepted;
            if (leaving) RhodesVoice.Stop();
            return leaving;
        }
        if (!landship) return ScenarioDirector.Travel<RhodesIslandShip>(ScenarioAnchors.Entry).Accepted;
        return RhodesIslandLandship.HasBlueprint &&
            ScenarioDirector.Travel<RhodesIslandLandship>(ScenarioAnchors.Entry).Accepted;
    }

    protected override void Compose(ScenarioComposer composer)
    {
        var anchors = new ScenarioAnchors();
        anchors.Add(ScenarioAnchors.Entry, Width / 2, Deck - 1);
        anchors.Add(ScenarioAnchors.Spawn, Width / 2, Deck - 1);
        composer.Add(new ScenarioStage(Width, Height)
        {
            Persistence = StagePersistence.Persistent,
            DisplayName = Language.GetText("Mods.ArknightsMod.OperatorTerminal.Hub.Tab2"),
            SurfaceLevel = Deck + 16, RockLevel = Deck + 62, NoUnderworld = true,
            SettleLiquids = false, Passes = passes => passes.Add(new BuildDeck())
        }).Add(anchors)
          .Add(new ScenarioRules { NoNaturalSpawns = true, NoEvents = true, NoWeather = true })
          .Add(new InheritVanillaProgress { WriteBack = false })
          .Add(new PauseMenuReturn
          {
              Text = Language.GetText("Mods.ArknightsMod.OperatorTerminal.Hub.ShipReturn")
          });
    }

    private sealed class BuildDeck() : GenPass("Rhodes Island landing deck", 1f)
    {
        protected override void ApplyPass(GenerationProgress progress, GameConfiguration configuration)
        {
            Main.spawnTileX = Width / 2;
            Main.spawnTileY = Deck - 1;
            for (int x = 8; x < Width - 8; x++)
            {
                int offset = System.Math.Abs(x - Width / 2);
                // Leave navigable and buildable space both above and within the hull.
                int hull = Deck + 27 - offset / 14;
                for (int y = Deck - 11; y <= hull + 3; y++)
                {
                    var tile = Main.tile[x, y];
                    if (y == Deck || y == hull || ((x == 13 || x == Width - 14) && y > Deck && y < hull))
                    {
                        tile.HasTile = true;
                        tile.TileType = y == Deck ? TileID.GrayBrick : TileID.IronBrick;
                    }
                    else if (x > 13 && x < Width - 14 && y > Deck && y < hull)
                        tile.WallType = WallID.GrayBrick;
                    else if (offset < 34 && y >= Deck - 9 && y < Deck)
                        tile.WallType = y >= Deck - 5 && y < Deck - 2 ? WallID.Glass : WallID.GrayBrick;
                }
                if (offset is 36 or 68 or 99)
                    for (int y = Deck - 3; y <= Deck - 1; y++)
                    {
                        var tile = Main.tile[x, y];
                        tile.HasTile = true;
                        tile.TileType = TileID.GrayBrick;
                    }
                progress.Set(x / (float)Width);
            }
        }
    }
}
