using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.Localization;
using static ArknightsMod.Content.OperatorSupport.AdvancedOperatorDispatcher;

namespace ArknightsMod.Content.OperatorSupport;

public sealed partial class OperatorTerminalPanel
{
    private static bool DrawAdvanced(AdvancedOperatorDispatcher terminal, int parent, Player player, Layout layout,
        Point mouse, bool left, bool right)
    {
        var orders = player.GetModPlayer<OperatorAttackOrderPlayer>();
        bool input = !dragging && !handledDrag && !OperatorSkillPanel.OwnsPointer();
        left &= input;
        right &= input;
        bool direct = layout.AttackModeButton(true).Contains(mouse);
        bool command = layout.AttackModeButton(false).Contains(mouse);
        bool clear = layout.EjectButton.Contains(mouse);
        if (left && layout.CloseButton.Contains(mouse))
        {
            Consume();
            Close();
            SoundEngine.PlaySound(SoundID.MenuClose);
            return true;
        }
        if (left && (direct || command || clear))
        {
            Consume();
            if (direct || command) orders.SetDirectAttack(direct);
            else
            {
                terminal.ClearSelection();
                Sync(player, parent);
            }
            notice = null;
            SoundEngine.PlaySound(SoundID.MenuTick);
        }
        int hover = -1;
        for (int i = 0; i < Roster.Length && input; i++)
        {
            if (layout.SkillButton(i).Contains(mouse) && left)
            {
                Consume();
                OperatorSkillPanel.Open(Roster[i], true);
                break;
            }
            if (!layout.Slot(i).Contains(mouse)) continue;
            hover = i;
            if (left || right)
            {
                Consume();
                if (terminal.Toggle(i))
                {
                    Sync(player, parent);
                    notice = null;
                    SoundEngine.PlaySound(SoundID.MenuTick);
                }
                else Warn("AdvancedFull");
            }
            break;
        }

        var edge = new Color(87, 115, 135);
        var cyan = new Color(100, 231, 238);
        Fill(layout.Bounds, new Color(14, 24, 36, 248));
        Border(layout.Bounds, edge);
        Fill(layout.Box(0, 0, 6, 66), cyan);
        Label(layout, Text("AdvancedTitle"), 22, 10, 1.04f, Ink, 320);
        Label(layout, Text("AdvancedCount", terminal.Count, MaxActive), 22, 40, .78f, cyan, 265);
        for (int i = 0; i < MaxActive; i++)
            Fill(layout.Box(273 + i*25, 50, 21, 5), i < terminal.Count ? cyan : edge);
        Main.spriteBatch.Draw(closeArt.Value, layout.Box(layout.Width - 30, 17, 16, 18), Color.White);
        DrawAttackMode(layout, false, !orders.HasOverrides && !orders.DirectAttack, command);
        DrawAttackMode(layout, true, !orders.HasOverrides && orders.DirectAttack, direct);
        DrawTabs(layout, mouse);

        for (int i = 0; i < Roster.Length; i++)
        {
            int id = Roster[i];
            if (!OperatorCatalog.TryGet(id, out var op)) continue;
            int x = 20 + i % 7 * 92, y = 109 + i / 7 * 122;
            var accent = AdvancedEffects.Tint(id);
            bool selected = terminal.Enabled(i), over = hover == i;
            var card = layout.Slot(i);
            Fill(card, Color.Lerp(new Color(25, 36, 51), accent, selected ? .24f : over ? .16f : .055f));
            Border(card, selected ? cyan : over ? Ink : new Color(46, 62, 79));
            Card(id, layout.Box(x + 3, y + 1, 76, 70), selected || over ? Color.White : Color.White * .82f);
            Fill(layout.Box(x+1,y+70,80,2), selected ? accent : edge);
            if (selected)
            {
                Fill(layout.Box(x+2,y+2,16,16), cyan);
                Fill(layout.Box(x+5,y+9,3,3), Color.Black);
                Fill(layout.Box(x+7,y+11,3,3), Color.Black);
                for(int j=0;j<6;j++) Fill(layout.Box(x+9+j,y+10-j,2,3), Color.Black);
            }
            string name = Language.GetTextValue(op.NameKey);
            Label(layout, name, x+1, y+73, .72f, selected ? cyan : Ink, 80, true);
            bool button = input && layout.SkillButton(i).Contains(mouse);
            Fill(layout.SkillButton(i), button ? edge : new Color(36, 56, 76));
            int choice = OperatorSkillSettings.Preference(player, id);
            string option = choice == 0 ? OperatorSkillPanel.Text("AutoShort") : OperatorSkillPanel.Text("FixedShort", choice);
            string label = OperatorSkillSettings.AvailableMask(id) == 0 ? OperatorSkillPanel.Text("SettingsShort")
                : OperatorSkillPanel.Text("SkillButton", option);
            Label(layout, label, x+3, y+95, .64f, Ink, 76, true);
            if (over) Main.instance.MouseText(name + "  ·  " + Text("SentryAttack", Data(id).Attack) +
                "\n" + Text(selected ? "PutOnStandby" : terminal.Count >= MaxActive ? "AdvancedFull" : "DeployOne"));
        }
        bool warned = notice != null && OperatorPanelClock.Now < noticeExpires;
        Label(layout, warned ? notice : Text("AdvancedControls"), 20, layout.Height-35, .74f, warned ? Amber : Dim, layout.Width-160);
        Fill(layout.EjectButton, clear ? edge : new Color(39, 63, 81));
        Label(layout, Text("StandbyAll"), layout.Width-123, layout.Height-39, .77f, Ink, 100, true);
        if (command || direct) Main.instance.MouseText(Text(direct ? "SentryDirect" : "SentryCommand") + " " + Text("AttackModeApplyAll"));
        return true;
    }
}
