using Terraria;
using Terraria.GameInput;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ObjectData;

namespace ArknightsMod.Common.UI;

public sealed class NamedChestHover : ModSystem
{
    private int chestIndex = -1;
    private uint observedUpdate;

    public override void Load()
    {
        if (!Main.dedServ) On_Main.DrawMouseOver += DrawMouseOver;
    }

    public override void Unload()
    {
        if (!Main.dedServ) On_Main.DrawMouseOver -= DrawMouseOver;
    }

    public override void OnWorldUnload() => chestIndex = -1;

    private void DrawMouseOver(On_Main.orig_DrawMouseOver orig, Main self)
    {
        // This layer still has world-space mouse coordinates. Vanilla can subsequently
        // suppress the interaction for an overlapping item, player or NPC as usual.
        RestoreNamedChest(Main.LocalPlayer);
        orig(self);
    }

    private void RestoreNamedChest(Player player)
    {
        // With frame skip off, Main clears cursor state before its 60 Hz accumulator
        // can return early. Only bridge extra draws of the very same gameplay update.
        int previous = chestIndex;
        chestIndex = -1;
        bool named = player.cursorItemIconEnabled && player.cursorItemIconID == -1
            && !string.IsNullOrEmpty(player.cursorItemIconText);
        bool cleared = !player.cursorItemIconEnabled && player.cursorItemIconID == 0
            && string.IsNullOrEmpty(player.cursorItemIconText);
        if (!named && !(cleared && previous >= 0 && observedUpdate == Main.GameUpdateCount)) return;
        if (Main.gameMenu || Main.mapFullscreen || Main.gamePaused || Main.editChest || Main.blockMouse
            || Main.mouseText || Main.mouseItem.type > 0 || player.mouseInterface || player.dead || player.ghost
            || PlayerInput.UsingGamepad) return;

        var tile = Main.MouseWorld.ToTileCoordinates();
        if (!WorldGen.InWorld(tile.X, tile.Y, 1)) return;
        Tile hovered = Main.tile[tile.X, tile.Y];
        if (!hovered.HasTile || !TileID.Sets.BasicChest[hovered.TileType]) return;
        var origin = TileObjectData.TopLeft(tile.X, tile.Y);
        int index = named ? Chest.FindChest(origin.X, origin.Y) : previous;
        if (index < 0 || Main.chest[index] is not Chest chest || chest.x != origin.X || chest.y != origin.Y
            || string.IsNullOrEmpty(chest.name) || named && player.cursorItemIconText != chest.name) return;

        chestIndex = index;
        observedUpdate = Main.GameUpdateCount;
        if (named) return;
        player.cursorItemIconEnabled = true;
        player.cursorItemIconID = -1;
        player.cursorItemIconText = chest.name;
    }
}
