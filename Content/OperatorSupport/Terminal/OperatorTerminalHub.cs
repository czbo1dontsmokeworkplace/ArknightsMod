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
        if (target == TerminalPage.Materials) focusStock = true;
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
        return layout.Box(18 + (SinglePage ? 0 : i * width), page is TerminalPage.Contract or TerminalPage.Materials ? 46 : 73, width - 4, 27);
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
        Label(layout, TerminalTitle, 22, 14, 1.04f, Ink, layout.Width - (page == TerminalPage.Materials ? 265 : 74));
        if (left && layout.CloseButton.Contains(pointer))
        {
            Consume();
            Close();
            return true;
        }

        if (!SinglePage || page != TerminalPage.Materials) DrawTabs(layout, pointer);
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
                RhodesUI.Surface(layout.Box(15, 109, layout.Width - 30, 155), RhodesUI.Well, RhodesUI.Line);
                string destination = Text(RhodesIslandShip.AboardLandship ? "Hub.ShipLandship" : "Hub.ShipDeck");
                Label(layout, Text("Hub.ShipAboard", destination), 27, 122, .88f, RhodesUI.Cyan, layout.Width - 54);
                if (landship)
                {
                    var home = player.GetModPlayer<RhodesHomePlayer>();
                    Label(layout, Text("Hub.Manifest", home.Crew.Count, home.Day + 1),
                        27, 302, .78f, RhodesUI.Soft, layout.Width - 54);
                }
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

}
