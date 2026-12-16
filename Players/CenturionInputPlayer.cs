using ArknightsMod.Common.GlobalItems;
using Terraria;
using Terraria.ModLoader;
using Terraria.ID;
using Terraria.DataStructures;
using Microsoft.Xna.Framework;

namespace ArknightsMod.Players;

// Both buttons enter the same native item-use pipeline and spawn the same holdout.
public sealed class CenturionInputPlayer : ModPlayer
{
    private bool rightHeld;
    private bool previousRightHeld;
    private Item preparedItem;
    private int preparedAxe;

    public override void SetControls()
    {
        rightHeld = false;
        if (OperatorBranchTraits.Branch(Player.HeldItem) != "Centurion")
        {
            previousRightHeld = false;
            return;
        }

        RouteSawInput();
    }

    private bool OverStorage()
    {
        bool Storage(int x, int y)
        {
            if (!WorldGen.InWorld(x, y, 1) || !Player.IsInTileInteractionRange(x, y, TileReachCheckSettings.Simple)) return false;
            Tile t = Main.tile[x, y];
            if (!t.HasTile) return false;
            int type = t.TileType;
            return TileID.Sets.BasicChest[type] || TileID.Sets.BasicChestFake[type] || TileID.Sets.BasicDresser[type]
                || Main.tileContainer[type] || type is TileID.PiggyBank or TileID.Safes or TileID.DefendersForge or TileID.VoidVault;
        }
        Point cursor = Main.MouseWorld.ToTileCoordinates();
        return Storage(cursor.X, cursor.Y) || (Main.SmartInteractShowingGenuine && Storage(Main.SmartInteractX, Main.SmartInteractY));
    }

    private void RouteSawInput()
    {
        if (Player.whoAmI != Main.myPlayer || !Player.controlUseTile || Player.mouseInterface ||
            Player.dead || Player.noItems || Player.CCed || Main.blockInput || Main.blockMouse ||
            Main.gameMenu || Main.mapFullscreen || Main.drawingPlayerChat || !Main.hasFocus ||
            Player.talkNPC >= 0 || Player.sign >= 0 || Player.tileInteractionHappened || OverStorage()) return;

        rightHeld = true;
        Player.controlUseItem = true;
        Player.controlUseTile = false;
        if (!previousRightHeld && Player.itemAnimation == 0)
            Player.releaseUseItem = true;
    }

    public override bool PreItemCheck()
    {
        if (OperatorBranchTraits.Branch(Player.HeldItem) == "Centurion")
        {
            // Other input hooks can write the raw buttons again after SetControls.
            // Normalize once more just before vanilla starts a use or cancels channeling.
            RouteSawInput();
            previousRightHeld = rightHeld;
            preparedItem = Player.HeldItem;
            preparedAxe = preparedItem.axe;
            if (!rightHeld) preparedItem.axe = 0;
        }
        return true;
    }

    public override void PostItemCheck()
    {
        if (preparedItem != null) preparedItem.axe = preparedAxe;
        preparedItem = null;
    }
}
