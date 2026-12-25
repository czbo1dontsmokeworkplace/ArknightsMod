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
        dispatcher ??= p.inventory.Take(50).Select(i => i.ModItem).OfType<OperatorDispatcher>().FirstOrDefault();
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
        if (guestContract ? target != TerminalPage.Contract : editing == null) return;
        confirmExport = false;
        notice = null;
        page = target;
        if (target == TerminalPage.Materials) focusStock = true;
        searchFocus = false;
        OperatorSkillPanel.CloseTerminalPanel();
        if (target == TerminalPage.Contract) ContractPanel.ResetDraft(Main.LocalPlayer);
        if (!guestContract)
        {
            Main.LocalPlayer.GetModPlayer<OperatorTerminalPlacement>().LastPage = target;
            RestorePosition(Main.LocalPlayer);
        }
    }

    private static string TerminalTitle =>
        Text(editing is AdvancedOperatorDispatcher ? "AdvancedTitle" : "Title");

    private static Rectangle Tab(Layout layout, int i)
    {
        int width = (layout.Width - 32) / (guestContract ? 1 : 4);
        return layout.Box(18 + (guestContract ? 0 : i * width), page == TerminalPage.Squad ? 73 : 46, width - 4, 27);
    }

    private static bool HandleTabs(Layout layout, Point hover, bool left)
    {
        if (guestContract || !left || OperatorSkillPanel.OwnsPointer()) return false;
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
            if (guestContract && !current) continue;
            var rect = Tab(layout, i);
            DrawTabSurface(rect, current, rect.Contains(hover));
            DrawCenter(rect, Text("Hub.Tab" + i), layout.Scale * .76f, Ink);
        }
    }

    internal static void DrawTabSurface(Rectangle rect, bool current, bool hover)
    {
        RhodesUI.Button(rect, hover, current);
    }

    private static void DrawCenter(Rectangle rect, string text, float scale, Color color)
    {
        scale = Math.Min(scale, (rect.Width - 6f) / Math.Max(1f, FontAssets.MouseText.Value.MeasureString(text).X));
        Utils.DrawBorderString(Main.spriteBatch, text, rect.Center.ToVector2() + new Vector2(0, MathF.Round(6 * scale)),
            color, Math.Max(.1f, scale), .5f, .5f);
    }

    private static bool HubButton(Rectangle rect, Point hover, bool click, string label, float scale, bool enabled = true)
    {
        bool over = rect.Contains(hover);
        RhodesUI.Button(rect, over, enabled: enabled);
        DrawCenter(rect, label, scale * .78f, enabled ? Ink : Color.Gray);
        if (!enabled || !over || !click) return false;
        Consume();
        SoundEngine.PlaySound(SoundID.MenuTick);
        return true;
    }

    private static bool DrawAuxiliary(Layout layout, Player player, Point pointer, bool left, bool right)
    {
        DrawFrame(layout.Bounds, layout.CloseButton, layout.CloseButton.Contains(pointer));
        if (page == TerminalPage.Ship)
            DrawCenter(layout.Box(45, 8, layout.Width - 90, 34), TerminalTitle, layout.Scale, Ink);
        else
            Label(layout, TerminalTitle, 22, 14, 1.04f, Ink, layout.Width - (page == TerminalPage.Materials ? 265 : 74));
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
            DrawBoarding(layout, player, pointer, left);
        }
        else if (page == TerminalPage.Materials) DrawMaterials(layout, player, pointer, left, right);
        return true;
    }

}
