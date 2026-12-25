using System;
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
    // Squad arts reuse the corresponding skill family or the operator's own
    // weapon art. Stance-only weapons have no native SkillData for some modes.
    internal static Texture2D SkillIcon(OperatorProfile profile, int option)
    {
        var native = OperatorSkillSettings.NativeSkill(profile.Id, option)?.Icon?.Value;
        if (native != null) return native;
        const string icons = "ArknightsMod/Common/UI/SkillIcons/";
        string art = (profile.Id, option) switch
        {
            (1, 1) => icons + "VanillaAxe_1", // Charge
            (7, 1) => icons + "PlumePike_1",  // Swift Strike
            (25, 2) => "ArknightsMod/Content/Buffs/ArmorSets/LapplandSilenceDebuff",
            (27, 1) => icons + "OblivionisSword_1",
            (27, 2) => icons + "OblivionisSword_2",
            (27, 3) => icons + "OblivionisSword_3",
            (43, 1) => "ArknightsMod/Content/Projectiles/Sniper/Wisadel/Wisdel_Probe0",
            _ => null
        };
        if (art != null) return ModContent.Request<Texture2D>(art, AssetRequestMode.ImmediateLoad).Value;
        int symbol = (profile.Id, option) switch
        {
            (25, 1) => ItemID.Sundial,
            (27, 4) => ItemID.FetidBaghnakhs,
            _ => profile.WeaponType
        };
        Main.instance.LoadItem(symbol);
        return TextureAssets.Item[symbol].Value;
    }

    private static void DrawSkillRow(Layout layout, Player player, int index, OperatorProfile profile,
        Point pointer, bool over, bool left, bool right)
    {
        int id = profile.Id, mask = OperatorSkillSettings.AvailableMask(id);
        Rectangle row = layout.SkillButton(index);
        if (over && (right || left && mask == 0))
        {
            Consume();
            OperatorSkillPanel.Open(id, true);
        }
        if (mask == 0)
        {
            RhodesUI.Button(row, over);
            DrawCenter(row, OperatorSkillPanel.Text("SettingsShort"), .67f * layout.Scale, Ink);
            return;
        }

        int count = System.Numerics.BitOperations.PopCount((uint)mask);
        int size = Math.Min(26, (84 / count) - 2);
        int x = 20 + index % layout.Columns * 92 + (84 - count * (size + 2)) / 2;
        int y = 204 + index / layout.Columns * layout.RowHeight + (28 - size) / 2;
        bool canCast = OperatorSkillSettings.CanCommand(id);
        int choice = canCast ? OperatorSkillSettings.Selected(player, id) : OperatorSkillSettings.Preference(player, id);
        for (int option = 1; option <= OperatorSkillSettings.MaxSkillOptions; option++)
        {
            if ((mask & (1 << (option - 1))) == 0) continue;
            Rectangle box = layout.Box(x, y, size, size);
            x += size + 2;
            bool chosen = choice == option, hot = over && box.Contains(pointer);
            RhodesUI.Surface(box, chosen ? RhodesUI.Active : RhodesUI.Well,
                chosen ? RhodesUI.Cyan : hot ? Ink : RhodesUI.Line);
            Rectangle image = box;
            int inset = Math.Max(1, (int)MathF.Round(2 * layout.Scale));
            image.Inflate(-inset, -inset);
            var icon = SkillIcon(profile, option);
            Main.spriteBatch.Draw(icon, OperatorCatalog.FitPortrait(icon.Width, icon.Height, image),
                chosen || hot ? Color.White : new Color(130, 146, 152));
            if (chosen) Fill(new Rectangle(box.X + 2, box.Bottom - 2, box.Width - 4, 2), RhodesUI.Cyan);
            if (!hot) continue;

            bool manual = canCast && OperatorSkillSettings.IsManual(player, id);
            var runtime = canCast ? OperatorWeaponRuntime.Deployed(player, id) : null;
            string tip = "S" + option + "   " + OperatorSkillSettings.SkillName(id, option);
            if (chosen && canCast)
                tip += " · " + OperatorSkillPanel.CastState(runtime?.Status() ?? default, choice, false);
            Main.instance.MouseText(tip + "\n" + Text(chosen && manual ? "SkillOrder" : "SkillPick"));
            if (!left) continue;
            Consume();
            if (chosen)
            {
                if (manual && runtime?.Command(player) == true) SoundEngine.PlaySound(SoundID.MenuTick);
            }
            else if (OperatorSkillSettings.SetPreference(player, id, option))
            {
                runtime?.CancelCommand();
                SoundEngine.PlaySound(SoundID.MenuTick);
            }
        }
    }

    private static void DrawCastButton(Layout layout, Player player, OperatorDispatcher dispatcher, Point mouse, bool left)
    {
        bool auto = false, manual = false;
        for (int i = 0; i < OperatorDispatcher.SlotCount; i++)
        {
            if (!OperatorDispatcher.TryProfile(dispatcher.Stored(i), out var profile) ||
                !OperatorSkillSettings.CanCommand(profile.Id)) continue;
            if (OperatorSkillSettings.IsManual(player, profile.Id)) manual = true;
            else auto = true;
        }
        var button = layout.CastButton;
        if (button.Contains(mouse)) Main.instance.MouseText(Text("CastAllHint"));
        if (!HubButton(button, mouse, left, Text(auto && manual ? "CastMixed" : manual ? "CastManual" : "CastAuto"),
            layout.Scale, manual || auto)) return;

        for (int i = 0; i < OperatorDispatcher.SlotCount; i++)
        {
            if (!OperatorDispatcher.TryProfile(dispatcher.Stored(i), out var profile) ||
                !OperatorSkillSettings.SetManual(player, profile.Id, auto)) continue;
            OperatorWeaponRuntime.Deployed(player, profile.Id)?.CancelCommand();
        }
    }
}
