using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.GameContent;
using Terraria.GameInput;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.OperatorSupport;

public sealed partial class OperatorTerminalPanel
{
    private enum MaterialFilter { All, Stocked, Missing }
    private static MaterialFilter filter;
    private static Item[] catalog;
    private static bool focusStock, confirmExport;
    private static int highlighted;
    private static long highlightUntil;
    private static readonly List<Item> visible = new();
    private static readonly Dictionary<int, (Item stack, long total)> stacks = new();

    private static void ResetMaterials()
    {
        confirmExport = false;
        highlighted = 0;
        highlightUntil = 0;
        visible.Clear();
        stacks.Clear();
        materialPage = 0;
        search = "";
        filter = MaterialFilter.All;
    }

    private static int FilterMaterials(RhodesMaterialWarehouse stock)
    {
        catalog ??= ContentSamples.ItemsByType.Values.Where(RhodesMaterialWarehouse.Accepts)
            .OrderBy(i => i.type).ToArray();
        // Count all stacks of a type, but only withdraw from a real warehouse stack.
        stacks.Clear();
        foreach (var item in stock.Items)
        {
            stacks.TryGetValue(item.type, out var old);
            stacks[item.type] = (old.stack == null || item.stack > old.stack.stack ? item : old.stack,
                old.total + item.stack);
        }

        visible.Clear();
        int found = 0;
        foreach (var item in catalog)
        {
            bool known = stock.Discovered(item);
            if (known) found++;
            if (filter == MaterialFilter.Stocked && !stacks.ContainsKey(item.type) ||
                filter == MaterialFilter.Missing && known) continue;
            if (search.Length > 0 && !item.Name.Contains(search, StringComparison.CurrentCultureIgnoreCase) &&
                !item.ModItem.Name.Contains(search, StringComparison.OrdinalIgnoreCase)) continue;
            visible.Add(item);
        }
        return found;
    }

    private static void DrawMaterials(Layout layout, Player player, Point pointer, bool left, bool right)
    {
        var stock = player.GetModPlayer<RhodesMaterialWarehouse>();
        int w = layout.Width;
        const int top = 79;
        bool confirming = confirmExport;
        Point cursor = pointer;
        bool confirmClick = confirming && left;
        if (confirming)
        {
            searchFocus = false;
            if (right) { Consume(); confirmExport = false; }
            left = right = false;
            pointer = new Point(-1, -1);
        }
        var searchBox = layout.Box(20, top, 445, 30);
        RhodesUI.Surface(searchBox, RhodesUI.Well, searchFocus ? RhodesUI.Cyan : RhodesUI.Line);
        if (left) searchFocus = searchBox.Contains(pointer);
        if (search.Length > 0 && HubButton(layout.Box(435, top + 3, 26, 24), pointer, left, "×", layout.Scale))
        {
            search = "";
            materialPage = 0;
            searchFocus = false;
        }
        if (searchFocus)
        {
            PlayerInput.WritingText = true;
            Main.instance.HandleIME();
            string updated = Main.GetInputText(search);
            if (updated.Length > 64) updated = updated[..64];
            if (updated != search) { search = updated; materialPage = 0; }
            if (Main.inputTextEnter) searchFocus = false;
        }
        Label(layout, searchFocus ? search + "|" : search.Length == 0 ? Text("Hub.Search") : search,
            32, top + 6, .80f, searchFocus || search.Length > 0 ? Ink : RhodesUI.Soft, 396);
        if (HubButton(layout.Box(472, top, 162, 30), pointer, left,
            Text(stock.AutoDeposit ? "Hub.AutoOn" : "Hub.AutoOff"), layout.Scale))
            stock.AutoDeposit = !stock.AutoDeposit;

        for (int i = 0; i < 3; i++)
        {
            Rectangle tab = layout.Box(20 + 149 * i, top + 36, 144, 27);
            bool over = tab.Contains(pointer);
            DrawTabSurface(tab, (int)filter == i, over);
            DrawCenter(tab, Text("Hub.Filter" + i), layout.Scale * .75f, (int)filter == i ? RhodesUI.Cyan : Ink);
            if (!over || !left) continue;
            Consume();
            filter = (MaterialFilter)i;
            materialPage = 0;
        }
        if (HubButton(layout.Box(472, top + 36, 162, 27), pointer, left, Text("Hub.Deposit"), layout.Scale,
            RhodesMaterialWarehouse.Accepts(Main.mouseItem) && !Main.mouseItem.favorited) && stock.Deposit(Main.mouseItem))
        {
            highlighted = Main.mouseItem.type;
            highlightUntil = OperatorPanelClock.Now + 1000;
            focusStock = true;
            filter = MaterialFilter.All;
            search = "";
            Main.mouseItem.TurnToAir();
            player.inventory[58] = Main.mouseItem;
            Sync(player, PlayerItemSlotID.InventoryMouseItem);
            Recipe.FindRecipes();
        }

        int found = FilterMaterials(stock);
        Label(layout, Text("Hub.Collection", found, catalog.Length), w - 249, 11, .78f, RhodesUI.Cyan, 189, true);
        Fill(layout.Box(w - 249, 32, 189, 4), RhodesUI.Well);
        if (found > 0) Fill(layout.Box(w - 249, 32, Math.Max(1, 189 * found / catalog.Length), 4), RhodesUI.Cyan);

        const int columns = 11, capacity = columns * 4;
        // Keep the atlas order fixed. Open on an occupied page even when the
        // player's first material happens to be at the end of the catalogue.
        if (focusStock && filter == MaterialFilter.All && search.Length == 0)
        {
            int first = visible.FindIndex(i => highlighted != 0 ? i.type == highlighted : stacks.ContainsKey(i.type));
            materialPage = Math.Max(0, first) / capacity;
        }
        focusStock = false;
        int last = Math.Max(0, (visible.Count - 1) / capacity);
        const int y0 = 150;
        var grid = layout.Box(18, y0 - 5, 618, 229);
        RhodesUI.Surface(grid, RhodesUI.Well, RhodesUI.Line);
        if (grid.Contains(pointer)) materialPage -= Math.Sign(PlayerInput.ScrollWheelDelta);
        materialPage = Math.Clamp(materialPage, 0, last);
        string detail = Text("Hub.InStock", stacks.Count);
        for (int i = 0; i < capacity; i++)
        {
            int x = 26 + i % columns * 55, y = y0 + i / columns * 55;
            int index = materialPage * capacity + i;
            Rectangle slot = layout.Box(x, y, 52, 52);
            if (index >= visible.Count)
            {
                RhodesUI.Slot(slot, false, false);
                continue;
            }
            var sample = visible[index];
            bool known = stock.Discovered(sample);
            bool over = slot.Contains(pointer);
            bool owned = stacks.TryGetValue(sample.type, out var entry);
            RhodesUI.Slot(slot, known, over);
            if (sample.type == highlighted && OperatorPanelClock.Now < highlightUntil)
            {
                float fade = Math.Clamp((highlightUntil - OperatorPanelClock.Now) / 1000f, 0f, 1f);
                RhodesUI.Surface(slot, Color.Lerp(RhodesUI.Indigo, RhodesUI.Active, fade), RhodesUI.Cyan * fade);
            }
            DrawItem(sample, layout.Box(x + 6, y + 5, 40, 40),
                owned ? Color.White : known ? new Color(169, 184, 210) : new Color(92, 109, 134));
            if (known)
            {
                Fill(layout.Box(x + 5, y + 4, 10, 2), RhodesUI.Cyan);
                Fill(layout.Box(x + 4, y + 5, 2, 8), RhodesUI.Cyan);
                string count = entry.total.ToString();
                float scale = Math.Min(.78f * layout.Scale, (slot.Width - 4) /
                    Math.Max(1f, FontAssets.MouseText.Value.MeasureString(count).X));
                Utils.DrawBorderString(Main.spriteBatch, count, layout.Box(x + 48, y + 33, 1, 1).TopLeft(),
                    owned ? Ink : RhodesUI.Soft, scale, 1f, 0f);
            }
            if (!over) continue;
            detail = sample.Name + "   " + (owned ? "× " + entry.total : Text(known ? "Hub.Used" : "Hub.Missing"));
            if (Main.mouseItem.IsAir) Main.instance.MouseText(detail);
            if (!owned || !(left || right)) continue;
            Consume();
            if (stock.Withdraw(entry.stack, right)) Recipe.FindRecipes();
            else Warn("PackFull");
        }
        if (visible.Count == 0) DrawCenter(grid, Text("Hub.Empty"), layout.Scale * .85f, Ink);
        if (HubButton(layout.Box(20, 386, 44, 30), pointer, left, "<", layout.Scale, materialPage > 0))
            materialPage--;
        if (HubButton(layout.Box(w - 64, 386, 44, 30), pointer, left, ">", layout.Scale, materialPage < last))
            materialPage++;
        DrawCenter(layout.Box(70, 376, w - 140, 24), detail, layout.Scale * .79f, RhodesUI.Cyan);
        DrawCenter(layout.Box(70, 398, w - 140, 24),
            notice != null && OperatorPanelClock.Now < noticeExpires ? notice : Text("Hub.Withdraw", materialPage + 1, last + 1),
            layout.Scale * .73f, RhodesUI.Soft);
        var export = layout.Box(20, 427, 302, 31);
        var transfer = layout.Box(332, 427, 302, 31);
        bool multiplayer = Main.netMode == NetmodeID.MultiplayerClient;
        if (confirming)
        {
            Fill(layout.Box(14, 76, w - 28, 266), Color.Black * .56f);
            RhodesUI.Surface(layout.Box(13, 342, w - 26, 123), RhodesUI.Back, Amber);
            DrawCenter(layout.Box(24, 354, w - 48, 29), Text("Hub.ExportWarning"), layout.Scale * .89f, Amber);
            DrawCenter(layout.Box(24, 388, w - 48, 26), Text("Hub.ExportDetail"), layout.Scale * .77f, Ink);
            if (HubButton(transfer, cursor, confirmClick, Text("Hub.Cancel"), layout.Scale) ||
                confirmClick && !export.Contains(cursor))
            {
                Consume();
                confirmExport = false;
            }
        }
        else
        {
            if (transfer.Contains(cursor)) Main.instance.MouseText(Text(multiplayer ? "Hub.TransferNetTip" : "Hub.TransferTip"));
            if (export.Contains(cursor)) Main.instance.MouseText(Text("Hub.ExportTip"));
            if (HubButton(transfer, pointer, left, Text("Hub.Transfer"), layout.Scale, stacks.Count > 0))
            {
                int moved = stock.TransferNearby();
                Warn(multiplayer ? moved > 0 ? "Hub.Requested" : "Hub.NoStaging" :
                    moved == 0 ? "Hub.NoChest" : stock.Items.Any() ? "Hub.ChestPartial" : "Hub.Transferred");
            }
        }
        if (HubButton(export, cursor, left || confirmClick, Text(confirming ? "Hub.ConfirmExport" : "Hub.Export"),
            layout.Scale, confirming || stacks.Count > 0))
        {
            searchFocus = false;
            confirmExport = !stock.ExportAll(confirming, out int dropped);
            if (confirmExport) inputGate.Open(Main.mouseLeft, Main.mouseRight);
            else Warn(stock.Items.Any() ? "Hub.Partial" : dropped > 0 ? "Hub.Spilled" : "Hub.Exported");
        }
    }
}
