using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.GameInput;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.UI;

namespace ArknightsMod.Content.NPCs.Friendly;

internal sealed class OperatorShopUI : ModSystem
{
    public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers)
    {
        int inventory = layers.FindIndex(layer => layer.Name == "Vanilla: Inventory");
        if (inventory >= 0)
            layers.Insert(inventory + 1, new LegacyGameInterfaceLayer("Arknights: Operator shop pages", Draw, InterfaceScaleType.UI));
    }

    private static bool Draw()
    {
        if (Main.dedServ || Main.gameMenu || !Main.playerInventory || Main.recBigList || Main.npcShop == 0)
            return true;

        Player player = Main.LocalPlayer;
        int index = player.talkNPC;
        if ((uint)index >= Main.maxNPCs)
            return true;
        NPC npc = Main.npc[index];
        if (!npc.active || npc.ModNPC is not OperatorVendor vendor)
            return true;

        int y = Main.instance.invBottom + 106;
        int direction = DrawArrow(player, new Rectangle(504, y, 34, 31), "<", -1);
        direction += DrawArrow(player, new Rectangle(544, y, 34, 31), ">", 1);
        if (direction != 0)
        {
            Main.mouseLeftRelease = false;
            vendor.TurnPage(direction);
            Main.instance.shop[Main.npcShop].SetupShop(NPCShopDatabase.GetShopName(npc.type, vendor.CurrentShop), npc);
            SoundEngine.PlaySound(SoundID.MenuTick);
        }
        Utils.DrawBorderString(Main.spriteBatch, vendor.CurrentLabel, new Vector2(504, y + 35),
            Color.Wheat, .74f);
        return true;
    }

    private static int DrawArrow(Player player, Rectangle button, string label, int direction)
    {
        bool hovered = button.Contains(Main.mouseX, Main.mouseY) && !PlayerInput.IgnoreMouseInterface;
        Main.spriteBatch.Draw(TextureAssets.MagicPixel.Value, button,
            hovered ? new Color(111, 63, 63) : new Color(46, 31, 38, 234));
        Utils.DrawBorderString(Main.spriteBatch, label, new Vector2(button.Center.X, button.Y + 5),
            hovered ? Color.Gold : Color.White, .85f, .5f);
        if (hovered)
            player.mouseInterface = true;
        return hovered && Main.mouseLeft && Main.mouseLeftRelease ? direction : 0;
    }
}
