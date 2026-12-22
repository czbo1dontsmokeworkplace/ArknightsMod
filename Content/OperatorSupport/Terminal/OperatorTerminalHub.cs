using System;
using System.Linq;
using ArknightsMod.Content.Contracts;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.GameInput;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.UI;

namespace ArknightsMod.Content.OperatorSupport;

internal enum TerminalPage { Squad, Materials, Ship, Contract }

public sealed partial class OperatorTerminalPanel
{
    private static TerminalPage page;
    private static bool guestContract, searchFocus;
    private static string search = "";
    private static int materialPage;
    internal static ModKeybind OpenKey { get; private set; }

    internal static bool TryHotkey(Player player)
    {
        if (OpenKey?.JustPressed != true || player.whoAmI != Main.myPlayer || player.dead ||
            searchFocus || Main.blockInput || Main.drawingPlayerChat || Main.mapFullscreen || player.talkNPC >= 0)
            return false;
        if (player.GetModPlayer<OperatorTerminalPlayer>().Equipped is not OperatorDispatcher dispatcher)
            return false;
        Open(dispatcher);
        return true;
    }

    internal static void CloseContractPage()
    {
        if (page == TerminalPage.Contract) Close();
    }

    internal static void OpenContractFromWisadel()
    {
        RhodesHomePanel.Dismiss();
        var p = Main.LocalPlayer;
        var dispatcher = p.GetModPlayer<OperatorTerminalPlayer>().Equipped;
        if (dispatcher?.Supports(TerminalPage.Contract) != true)
            dispatcher = p.inventory.Take(50).Select(i => i.ModItem).OfType<OperatorDispatcher>()
                .FirstOrDefault(t => t.Supports(TerminalPage.Contract));
        if (!OpenSquad(dispatcher))
        {
            Close();
            guestContract = true;
            inputGate.Open(Main.mouseLeft, Main.mouseRight);
            Main.playerInventory = true;
        }
        SwitchPage(TerminalPage.Contract);
    }

    private static void SwitchPage(TerminalPage target)
    {
        if (guestContract ? target != TerminalPage.Contract : editing?.Supports(target) != true) return;
        page = target;
        searchFocus = false;
        OperatorSkillPanel.CloseTerminalPanel();
        if (target == TerminalPage.Contract) ContractPanel.ResetDraft(Main.LocalPlayer);
        if (!guestContract)
        {
            if (editing.DedicatedPage == null)
                Main.LocalPlayer.GetModPlayer<OperatorTerminalPlacement>().LastPage = target;
            RestorePosition(Main.LocalPlayer);
        }
    }

    private static bool SinglePage => guestContract || editing?.DedicatedPage != null;
    private static string TerminalTitle => editing?.DedicatedPage != null ? editing.DisplayName.Value :
        Text(editing is AdvancedOperatorDispatcher ? "AdvancedTitle" : "Title");

    private static Rectangle Tab(Layout layout, int i)
    {
        int width = (layout.Width - 32) / (SinglePage ? 1 : 4);
        return layout.Box(18 + (SinglePage ? 0 : i * width), page == TerminalPage.Contract ? 44 : 73, width - 4, 27);
    }

    private static bool HandleTabs(Layout layout, Point hover, bool left)
    {
        if (SinglePage || !left || OperatorSkillPanel.OwnsPointer()) return false;
        for (int i = 0; i < 4; i++)
        {
            if (!Tab(layout, i).Contains(hover)) continue;
            Consume();
            if (page != (TerminalPage)i) SwitchPage((TerminalPage)i);
            SoundEngine.PlaySound(SoundID.MenuTick);
            return true;
        }
        return false;
    }

    private static void DrawTabs(Layout layout, Point hover)
    {
        for (int i = 0; i < 4; i++)
        {
            bool current = page == (TerminalPage)i;
            if (SinglePage && !current) continue;
            var rect = Tab(layout, i);
            DrawTabSurface(rect, current, rect.Contains(hover));
            DrawCenter(rect, Text("Hub.Tab" + i), layout.Scale * .76f, Ink);
        }
    }

    internal static void DrawTabSurface(Rectangle rect, bool current, bool hover)
    {
        Fill(rect, current ? new Color(46, 80, 104) :
            hover ? new Color(55, 66, 80) : new Color(34, 43, 54));
        if (current) Border(rect, new Color(125, 198, 227));
    }

    private static void DrawCenter(Rectangle rect, string text, float scale, Color color)
    {
        scale = Math.Min(scale, (rect.Width - 6f) / Math.Max(1f, FontAssets.MouseText.Value.MeasureString(text).X));
        Utils.DrawBorderString(Main.spriteBatch, text, rect.Center.ToVector2(), color, Math.Max(.1f, scale), .5f, .5f);
    }

    private static bool HubButton(Rectangle rect, Point hover, bool click, string label, float scale, bool enabled = true)
    {
        bool over = rect.Contains(hover);
        Fill(rect, over && enabled ? new Color(55, 86, 109) : new Color(38, 52, 69));
        Border(rect, over && enabled ? new Color(128, 195, 221) : new Color(75, 95, 115));
        DrawCenter(rect, label, scale * .78f, enabled ? Ink : Color.Gray);
        if (!enabled || !over || !click) return false;
        Consume();
        SoundEngine.PlaySound(SoundID.MenuTick);
        return true;
    }

    private static bool DrawAuxiliary(Layout layout, Player player, Point pointer, bool left, bool right)
    {
        DrawFrame(layout.Bounds, layout.Box(layout.Width - 30, 17, 16, 18), true);
        Label(layout, TerminalTitle, 22, 14, 1.04f, Ink, layout.Width - 74);
        if (left && layout.CloseButton.Contains(pointer))
        {
            Consume();
            Close();
            return true;
        }

        DrawTabs(layout, pointer);
        if (page == TerminalPage.Contract)
        {
            if (ContractPanel.DrawEmbedded(layout.Box(15, 73, 760, 500), layout.Scale, pointer, left, right))
                Close();
        }
        else if (page == TerminalPage.Ship)
        {
            bool aboard = RhodesIslandShip.IsAboard;
            string problem = RhodesIslandShip.BlockReason(player);
            bool travel;
            bool landship = RhodesIslandShip.AboardLandship;
            if (aboard)
            {
                string destination = Text(RhodesIslandShip.AboardLandship ? "Hub.ShipLandship" : "Hub.ShipDeck");
                Label(layout, Text("Hub.ShipAboard", destination), 22, 125, .88f, Ink, layout.Width - 44);
                if (landship && HubButton(layout.Box(22, 154, layout.Width - 44, 38), pointer, left,
                    RhodesHomePlayer.Text("OpenJournal"), layout.Scale))
                {
                    Close();
                    Main.playerInventory = false;
                    RhodesHomePanel.Open();
                    return true;
                }
                travel = HubButton(layout.Box(22, landship ? 204 : 176, layout.Width - 44, 43), pointer, left,
                    Text("Hub.ShipReturn"), layout.Scale, problem == null) && RhodesIslandShip.Travel(true, false);
            }
            else
            {
                Label(layout, Text("Hub.ShipIntro"), 22, 108, .88f, Ink, layout.Width - 44);
                bool blueprint = RhodesIslandLandship.HasBlueprint;
                travel = HubButton(layout.Box(22, 138, layout.Width - 44, 36), pointer, left,
                    Text("Hub.ShipLandship"), layout.Scale, problem == null && blueprint) &&
                    RhodesIslandShip.Travel(false, true);
                Label(layout, Text(blueprint ? "Hub.ShipLandshipDesc" : "Hub.ShipMissing"), 22, 177, .72f,
                    blueprint ? Ink : Amber, layout.Width - 44);
                travel |= HubButton(layout.Box(22, 203, layout.Width - 44, 36), pointer, left,
                    Text("Hub.ShipDeck"), layout.Scale, problem == null) && RhodesIslandShip.Travel(false, false);
                Label(layout, Text("Hub.ShipDeckDesc"), 22, 242, .72f, Ink, layout.Width - 44);
                if (HubButton(layout.Box(22, 300, layout.Width - 44, 34), pointer, left,
                    RhodesHomePlayer.Text("OpenJournal"), layout.Scale))
                {
                    Close();
                    Main.playerInventory = false;
                    RhodesHomePanel.Open();
                    return true;
                }
            }
            if (problem != null)
                Label(layout, Text("Hub." + problem), 22, 270, .76f, Amber, layout.Width - 44);
            if (travel)
            {
                Main.playerInventory = false;
                Close();
            }
        }
        else if (page == TerminalPage.Materials) DrawMaterials(layout, player, pointer, left, right);
        return true;
    }

    private static void DrawMaterials(Layout layout, Player player, Point pointer, bool left, bool right)
    {
        var stock = player.GetModPlayer<RhodesMaterialWarehouse>();
        int w = layout.Width;
        var searchBox = layout.Box(20, 110, w - 192, 30);
        Fill(searchBox, new Color(26, 37, 50));
        Border(searchBox, searchFocus ? new Color(128, 195, 221) : new Color(75, 95, 115));
        if (left) searchFocus = searchBox.Contains(pointer);
        if (searchFocus)
        {
            // Reuse vanilla text handling, including native IME composition.
            PlayerInput.WritingText = true;
            Main.instance.HandleIME();
            string updated = Main.GetInputText(search);
            if (updated.Length > 64) updated = updated[..64];
            if (updated != search) { search = updated; materialPage = 0; }
            if (Main.inputTextEnter) searchFocus = false;
        }
        DrawCenter(searchBox, search.Length == 0 ? Text("Hub.Search") : search, layout.Scale * .74f, Ink);
        if (HubButton(layout.Box(w - 160, 110, 140, 30), pointer, left,
            Text(stock.AutoDeposit ? "Hub.AutoOn" : "Hub.AutoOff"), layout.Scale))
            stock.AutoDeposit = !stock.AutoDeposit;

        if (HubButton(layout.Box(20, 147, w - 40, 28), pointer, left, Text("Hub.Deposit"), layout.Scale,
            RhodesMaterialWarehouse.Accepts(Main.mouseItem) && !Main.mouseItem.favorited) && stock.Deposit(Main.mouseItem))
        {
            Main.mouseItem.TurnToAir();
            player.inventory[58] = Main.mouseItem;
            Sync(player, PlayerItemSlotID.InventoryMouseItem);
            Recipe.FindRecipes();
        }

        int rows = Math.Max(2, (layout.Height - 224) / 27);
        var items = stock.Items.Where(i => i.Name.Contains(search, StringComparison.CurrentCultureIgnoreCase))
            .OrderBy(i => i.Name, StringComparer.CurrentCultureIgnoreCase).ThenBy(i => i.type).ToArray();
        int last = Math.Max(0, (items.Length - 1) / rows);
        materialPage = Math.Clamp(materialPage, 0, last);
        for (int row = 0; row < rows && materialPage * rows + row < items.Length; row++)
        {
            Item item = items[materialPage * rows + row];
            var rect = layout.Box(20, 181 + 27 * row, w - 40, 25);
            bool over = rect.Contains(pointer);
            Fill(rect, over ? new Color(55, 78, 99) : new Color(30, 46, 61));
            Main.instance.LoadItem(item.type);
            var sprite = TextureAssets.Item[item.type].Value;
            Main.spriteBatch.Draw(sprite, new Vector2(rect.X + 15 * layout.Scale, rect.Center.Y),
                null, Color.White, 0f, sprite.Size() * .5f, 19 * layout.Scale / Math.Max(sprite.Width, sprite.Height),
                Microsoft.Xna.Framework.Graphics.SpriteEffects.None, 0f);
            Label(layout, item.Name + "  ×" + item.stack, 51, 181 + 27 * row, .70f, Ink, w - 88);
            if (over && (left || right))
            {
                Consume();
                if (stock.Withdraw(item, right)) Recipe.FindRecipes();
                else Warn("PackFull");
            }
        }
        if (items.Length == 0) Label(layout, Text("Hub.Empty"), 23, 185, .74f, Dim, w - 46);
        if (HubButton(layout.Box(20, layout.Height - 37, 40, 25), pointer, left, "<", layout.Scale, materialPage > 0))
            materialPage--;
        if (HubButton(layout.Box(w - 60, layout.Height - 37, 40, 25), pointer, left, ">", layout.Scale, materialPage < last))
            materialPage++;
        DrawCenter(layout.Box(65, layout.Height - 37, w - 130, 25),
            notice != null && OperatorPanelClock.Now < noticeExpires ? notice : Text("Hub.Withdraw", materialPage + 1, last + 1),
            layout.Scale * .65f, Dim);
    }
}
