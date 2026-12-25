using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
using ReLogic.Content;

namespace ArknightsMod.Content.OperatorSupport;

public sealed partial class OperatorTerminalPanel
{
    private static void DrawBoarding(Layout layout, Player player, Point pointer, bool left)
    {
        bool aboard = RhodesIslandShip.IsAboard, landship = RhodesIslandShip.AboardLandship;
        string problem = RhodesIslandShip.BlockReason(player);
        bool available = problem == null;
        var center = layout.Box(20, 77, layout.Width - 40, 26);
        DrawCenter(center, aboard ? Text("Hub.ShipAboard", Text(landship ? "Hub.ShipLandship" : "Hub.ShipDeck"))
            : Text("Hub.ShipIntro"), layout.Scale * .81f, aboard ? RhodesUI.Cyan : Ink);

        bool journal = false, travel = false;
        if (!aboard)
        {
            bool built = RhodesIslandLandship.HasBlueprint;
            if (BoardingCard(layout, pointer, left, 20, true, "ShipLandship", built ? "ShipLandshipDesc" : "ShipMissing",
                ItemID.GPS, available && built))
                travel = RhodesIslandShip.Travel(false, true);
            if (BoardingCard(layout, pointer, left, 332, false, "ShipDeck", "ShipDeckDesc", ItemID.WoodenHammer, available))
                travel = RhodesIslandShip.Travel(false, false);
            journal = HubButton(layout.Box(107, 293, 440, 34), pointer, left,
                RhodesHomePlayer.Text("OpenJournal"), layout.Scale);
        }
        else
        {
            BoardingPreview(layout.Box(177, 111, 300, 80), landship, true);
            if (landship)
            {
                var home = player.GetModPlayer<RhodesHomePlayer>();
                DrawCenter(layout.Box(20, 206, 614, 28), Text("Hub.Manifest", home.Crew.Count, home.Day + 1),
                    layout.Scale * .82f, RhodesUI.Soft);
                journal = HubButton(layout.Box(20, 274, 302, 42), pointer, left,
                    RhodesHomePlayer.Text("OpenJournal"), layout.Scale);
            }
            travel = HubButton(layout.Box(landship ? 332 : 176, 274, 302, 42), pointer, left,
                Text("Hub.ShipReturn"), layout.Scale, available) && RhodesIslandShip.Travel(true, false);
        }
        if (!available)
            DrawCenter(layout.Box(20, aboard ? 238 : 263, 614, 25), Text("Hub." + problem), .77f * layout.Scale, Amber);
        if (!travel && !journal) return;
        Close();
        Main.playerInventory = false;
        if (journal) RhodesHomePanel.Open();
    }

    private static bool BoardingCard(Layout layout, Point pointer, bool left, int x, bool landship,
        string title, string detail, int icon, bool enabled)
    {
        var bounds = layout.Box(x, 109, 302, 151);
        bool over = enabled && bounds.Contains(pointer);
        RhodesUI.Button(bounds, over, enabled: enabled);
        BoardingPreview(layout.Box(x + 5, 114, 292, 78), landship, enabled);
        Main.instance.LoadItem(icon);
        var art = TextureAssets.Item[icon].Value;
        Main.spriteBatch.Draw(art, OperatorCatalog.FitPortrait(art.Width, art.Height, layout.Box(x + 15, 201, 22, 22)),
            enabled ? Color.White : Color.Gray);
        DrawCenter(layout.Box(x + 40, 194, 222, 36), Text("Hub." + title),
            layout.Scale * .91f, enabled ? RhodesUI.Cyan : Color.Gray);
        DrawCenter(layout.Box(x + 8, 227, 286, 24), Text("Hub." + detail),
            layout.Scale * .73f, detail == "ShipMissing" ? Amber : RhodesUI.Soft);
        if (!over || !left) return false;
        Consume();
        SoundEngine.PlaySound(SoundID.MenuTick);
        return true;
    }

    private static void BoardingPreview(Rectangle rect, bool landship, bool enabled)
    {
        const string path = "ArknightsMod/Content/OperatorSupport/Terminal/";
        var art = ModContent.Request<Texture2D>(path + (landship ? "LandshipPreview" : "DeckPreview"),
            AssetRequestMode.ImmediateLoad).Value;
        Main.spriteBatch.Draw(art, rect, enabled ? Color.White : Color.Gray);
    }
}
