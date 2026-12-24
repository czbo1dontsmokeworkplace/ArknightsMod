using System;
using System.Collections.Generic;
using System.Linq;
using ArknightsMod.Common.Configs;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using ReLogic.Content;
using ReLogic.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.GameInput;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.UI;

namespace ArknightsMod.Content.OperatorSupport;

/// <summary>The original landship's optional dashboard; it never gates travel or the ordinary deck.</summary>
public sealed partial class RhodesHomePanel : ModSystem
{
    private const string Key = "Mods.ArknightsMod.RhodesHomeUI.";
    private const string WheelLock = "ArknightsMod/RhodesHome";
    private const int W = 754, H = 506, Rows = 8;
    private static readonly Color White = new(249, 248, 245);
    private static readonly Color Dim = RhodesUI.Soft;
    private static readonly Color Ink = White;
    private static readonly Color Muted = RhodesUI.Soft;
    private static readonly Color Edge = RhodesUI.Active;
    private static readonly Color Paper = RhodesUI.Face;
    private static readonly Color Silver = RhodesUI.Well;
    private static readonly Color Rule = RhodesUI.Line;
    private static bool opened, registry, searchFocus;
    private static string search = "";
    private static int tab, selected, page;
    private static string notice;
    private static int? tracked;
    private static long noticeUntil;
    private static OperatorPanelInputGate gate;

    internal static void Open() => OpenCore(null);
    internal static void Open(int operatorId) => OpenCore(operatorId);
    internal static void Dismiss() => Close();

    private static void OpenCore(int? operatorId)
    {
        if (Main.dedServ || Main.gameMenu || Main.LocalPlayer.dead) return;
        OperatorTerminalPanel.CloseForShipLog();
        opened = true;
        tab = operatorId.HasValue ? 1 : 0;
        selected = operatorId ?? -1;
        EndConversation();
        calendarDay = calendarBed = 0;
        registry = false;
        searchFocus = false;
        search = "";
        page = 0;
        notice = null;
        gate.Open(Main.mouseLeft, Main.mouseRight);
    }

    private static void Close() { EndConversation(); opened = false; searchFocus = false; }
    public override void OnWorldUnload() { Close(); RhodesVoice.Reset(); notice = null; tracked = null; }
    public override void Unload() { Close(); RhodesVoice.Reset(); notice = null; tracked = null; }

    public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers)
    {
        int at = layers.FindIndex(x => x.Name == "Vanilla: Mouse Text");
        if (at >= 0)
            layers.Insert(at, new LegacyGameInterfaceLayer("ArknightsMod: Rhodes Island crew log", Draw, InterfaceScaleType.UI));
    }

    private static bool CanDraw => !Main.dedServ && !Main.gameMenu && !Main.mapFullscreen &&
        Main.LocalPlayer is { active: true, dead: false } && !Main.drawingPlayerChat &&
        !InnoVault.Scenarios.ScenarioDirector.IsTraveling;

    public override void UpdateUI(GameTime gameTime)
    {
        RhodesVoice.Update();
        if (opened && (!CanDraw || (Main.keyState.IsKeyDown(Keys.Escape) && Main.oldKeyState.IsKeyUp(Keys.Escape))))
            Close();
        if (!CanDraw) return;
        gate.Observe(Main.mouseLeft, Main.mouseRight);
        var layout = Layout.Create();
        Point p = Pointer();
        if ((opened && layout.Bounds.Contains(p)) ||
            (!opened && RhodesIslandShip.AboardLandship &&
                (Hud(layout).Contains(p) || (tracked.HasValue && Tracker(layout).Contains(p)))))
            LockPointer();
    }

    private static Point Pointer()
    {
        double scale = Math.Max(.01d, Main.UIScale);
        return new((int)Math.Floor(PlayerInput.MouseX / scale), (int)Math.Floor(PlayerInput.MouseY / scale));
    }

    private static void LockPointer()
    {
        Main.LocalPlayer.mouseInterface = true;
        PlayerInput.LockVanillaMouseScroll(WheelLock);
    }

    private readonly record struct Layout(Rectangle Bounds, float Scale, int Width, int Height)
    {
        internal static Layout Create()
        {
            var back = Main.instance?.GraphicsDevice?.PresentationParameters;
            float sw = (back?.BackBufferWidth ?? Main.screenWidth) / Math.Max(.01f, Main.UIScale);
            float sh = (back?.BackBufferHeight ?? Main.screenHeight) / Math.Max(.01f, Main.UIScale);
            return Arrange(sw, sh);
        }

        internal static Layout Arrange(float sw, float sh)
        {
            int height = talking == 0 ? H : 244;
            float sc = Math.Min(1f, Math.Min(Math.Max(1, sw - 24) / W, Math.Max(1, sh - 32) / height));
            int y = (int)(sh - height * sc) / 2;
            if (talking != 0)
            {
                // Vanilla chat starts at UI y=100. Keep the entire panel accessible on short screens.
                y = ModContent.GetInstance<RhodesVoiceConfig>().DialoguePosition == RhodesDialoguePosition.Bottom
                    ? (int)(sh - height * sc - 16)
                    : Math.Min(100, y);
            }
            var rect = new Rectangle((int)(sw - W * sc) / 2, y, (int)(W * sc), (int)(height * sc));
            return new Layout(rect, sc, (int)sw, (int)sh);
        }

        internal Rectangle Box(int x, int y, int w, int h)
        {
            int l = Bounds.X + (int)MathF.Round(x * Scale), t = Bounds.Y + (int)MathF.Round(y * Scale);
            return new Rectangle(l, t, Math.Max(1, Bounds.X + (int)MathF.Round((x + w) * Scale) - l),
                Math.Max(1, Bounds.Y + (int)MathF.Round((y + h) * Scale) - t));
        }
    }

    private sealed class Frame(Layout layout)
    {
        internal readonly Layout L = layout;
        internal readonly Point Pointer = RhodesHomePanel.Pointer();
        internal bool Click = Main.mouseLeft && Main.mouseLeftRelease && gate.LeftReady;

        internal bool Take(Rectangle r)
        {
            if (!Click || !r.Contains(Pointer)) return false;
            Click = false;
            Main.mouseLeftRelease = Main.mouseRightRelease = false;
            SoundEngine.PlaySound(SoundID.MenuTick);
            return true;
        }

        internal bool Button(Rectangle r, string label, bool on = true, bool current = false, bool action = false)
        {
            bool over = on && r.Contains(Pointer);
            RhodesUI.Button(r, over, current, on);
            Center(r, label, L.Scale * .77f, !on ? Color.Gray : current || action ? RhodesUI.Cyan : Ink);
            return on && Take(r);
        }

        internal void Label(int x, int y, int width, string label, float scale, Color color)
            => FitText(L.Box(x, y, width, 1).Location.ToVector2(), label, L.Scale * scale, width * L.Scale, color);

        internal void Paragraph(int x, int y, int width, string content, Color color, int maxLines = 5)
            => WrapText(L.Box(x, y, width, 1).Location.ToVector2(), content, L.Scale * .76f, width * L.Scale, color, maxLines);
    }

    private static Rectangle Hud(Layout l) => new(18, Math.Max(10, l.Height - 59), Math.Min(272, l.Width - 36), 36);

    private static Rectangle Tracker(Layout l)
    {
        Rectangle r = Hud(l);
        return new(r.X, r.Y - 31, r.Width, 26);
    }

    private static string Location(int id)
    {
        if (!RhodesHomeCrew.TryLocate(id, out Vector2 position)) return Text("Locating");
        Vector2 change = (position - Main.LocalPlayer.Center) / 16f;
        int x = (int)MathF.Round(Math.Abs(change.X)), y = (int)MathF.Round(Math.Abs(change.Y));
        if (x <= 4 && y <= 4) return Text("Nearby");
        string horizontal = x < 2 ? "" : Text(change.X < 0 ? "West" : "East", x);
        string vertical = y < 2 ? "" : Text(change.Y < 0 ? "Up" : "Down", y);
        return horizontal.Length == 0 ? vertical : vertical.Length == 0 ? horizontal : horizontal + "  /  " + vertical;
    }

    private static bool Draw()
    {
        if (!CanDraw) return true;
        bool aboard = RhodesIslandShip.AboardLandship;
        if (!opened && !aboard) return true;
        var layout = Layout.Create();
        if (aboard) DrawSpeech(layout);
        var f = new Frame(layout);
        if (!opened)
        {
            if (!aboard) return true;
            var r = Hud(layout);
            if (r.Contains(f.Pointer)) LockPointer();
            var first = new Rectangle(r.X, r.Y, r.Width * 3 / 5, r.Height);
            var second = new Rectangle(first.Right + 5, r.Y, r.Width - first.Width - 5, r.Height);
            if (f.Button(first, Text("Hud"), current: true)) Open();
            if (f.Button(second, Text("Leave"), RhodesIslandShip.BlockReason(Main.LocalPlayer) == null)) Leave();
            if (tracked is int id)
            {
                var marker = Tracker(layout);
                if (marker.Contains(f.Pointer)) LockPointer();
                if (f.Button(marker, Text("Tracker", RhodesHomePlayer.Name(id), Location(id)), true, true))
                    tracked = null;
            }
            else if (notice != null && OperatorPanelClock.Now < noticeUntil)
                FitText(new Vector2(r.X, r.Y - 20), notice, .70f, r.Width, White);
            return true;
        }

        if (layout.Bounds.Contains(f.Pointer)) LockPointer();
        var home = Main.LocalPlayer.GetModPlayer<RhodesHomePlayer>();
        if (talking != 0) return Conversation(f, home);
        var close = layout.Box(W - 38, 10, 30, 30);
        OperatorTerminalPanel.DrawFrame(layout.Bounds, close, close.Contains(f.Pointer));
        f.Label(22, 14, 390, Text("Title"), 1.04f, White);
        f.Label(22, 44, 440, Text(aboard ? "StatusAboard" : "StatusShore"), .76f, White);
        Fill(layout.Box(20, 66, W - 40, 1), Rule);
        if (aboard && f.Button(layout.Box(W - 160, 11, 108, 28), Text("Leave"),
                RhodesIslandShip.BlockReason(Main.LocalPlayer) == null, action: true))
        {
            Leave();
            return true;
        }
        if (f.Take(close))
        {
            Close();
            return true;
        }

        for (int i = 0; i < 5; i++)
        {
            var button = layout.Box(20 + i * 144, 73, 138, 31);
            OperatorTerminalPanel.DrawTabSurface(button, tab == i, button.Contains(f.Pointer));
            Center(button, Text("Tab" + i), layout.Scale * .78f, White);
            if (f.Take(button))
            {
                tab = i;
                searchFocus = false;
                notice = null;
                if (i == 1) page = 0;
            }

        }

        var sheet = layout.Box(14, 112, W - 28, 342);
        RhodesUI.Surface(sheet, Silver, Rule);
        switch (tab)
        {
            case 0: Overview(f, home, aboard); break;
            case 1: Roster(f, home, aboard); break;
            case 2: Support(f, home, aboard); break;
            case 3: Duties(f, home, aboard); break;
            case 4: Calendar(f, home); break;
        }

        f.Label(22, 472, W - 44, notice != null && OperatorPanelClock.Now < noticeUntil
            ? notice : Text("Footer", home.VisitCount, home.Registered.Count), .73f, White);
        if (layout.Bounds.Contains(f.Pointer) && f.Click) f.Take(layout.Bounds);
        return true;
    }

    private static void Overview(Frame f, RhodesHomePlayer home, bool aboard)
    {
        var l = f.L;
        Fill(l.Box(24, 123, W - 48, 119), Paper);
        f.Label(38, 148, W - 76, Text(aboard ? "Welcome" : "Shore"), 1.05f, Ink);
        f.Paragraph(38, 184, W - 76, Text(aboard ? "WelcomeBody" : "ShoreBody"), Muted, 2);
        var crew = home.Crew;
        int staff = crew.Count(e => e.Role == RhodesCrewRole.Staff);
        int pins = crew.Count(e => e.Role == RhodesCrewRole.Pinned);
        int visits = crew.Count(e => e.Role == RhodesCrewRole.Visitor);
        string[] names = { Text("Staff"), Text("Pinned"), Text("Visitor") };
        int[] counts = { staff, pins, visits };
        for (int i = 0; i < 3; i++)
        {
            int x = 20 + i * 240;
            if (i > 0) Fill(l.Box(x - 3, 261, 1, 72), Rule);
            f.Label(x + 14, 271, 203, names[i], .75f, Muted);
            f.Label(x + 14, 298, 203, counts[i].ToString(), 1.17f, RhodesUI.Cyan);
        }
        Fill(l.Box(25, 341, W - 50, 1), Rule);
        f.Label(29, 350, W - 58, Text("Rotation", home.Day + 1, home.NextRotationIn), .78f, Ink);
        f.Label(29, 377, 510, Text(home.DutyStage < 3 ? "MedbayLocked" : !aboard
            ? "MedbayAway" : home.CanRest ? "MedbayReady" : "MedbayUsed"), .70f, Muted);
        if (f.Button(l.Box(548, 373, 186, 25), Text("MedbayAction"), aboard && home.CanRest, action: true))
            SetNotice(home.TryRest() ? "Rested" : "RestUnavailable");
        if (f.Button(l.Box(20, 406, 230, 32), Text("Tab1"))) { tab = 1; page = 0; }
        if (f.Button(l.Box(262, 406, 230, 32), Text("Tab2"))) tab = 2;
        if (f.Button(l.Box(504, 406, 230, 32), Text("Tab3"))) tab = 3;
    }

    private static void Roster(Frame f, RhodesHomePlayer home, bool aboard)
    {
        var l = f.L;
        if (f.Button(l.Box(20, 133, 132, 30), Text("OnDuty"), true, !registry)) { registry = false; searchFocus = false; page = 0; }
        if (f.Button(l.Box(157, 133, 132, 30), Text("Registered"), true, registry)) { registry = true; page = 0; }
        IReadOnlyList<RhodesCrewEntry> crew = home.Crew;
        if (registry)
        {
            var field = l.Box(20, 169, 269, 28);
            if (f.Click) searchFocus = field.Contains(f.Pointer);
            if (searchFocus)
            {
                PlayerInput.WritingText = true;
                Main.instance.HandleIME();
                string next = Main.GetInputText(search);
                if (next.Length > 48) next = next[..48];
                if (next != search) { search = next; page = 0; }
                if (Main.inputTextEnter) searchFocus = false;
            }
            Fill(field, RhodesUI.Well);
            Border(field, searchFocus ? Ink : Rule);
            f.Label(27, 174, 255, search.Length == 0 && !searchFocus ? Text("Search") : search + (searchFocus ? "|" : ""), .72f, Muted);
            f.Take(field);
        }
        int rows = registry ? 7 : Rows;
        int[] ids = registry
            ? home.Registered.Where(id => RhodesHomePlayer.Name(id).Contains(search, StringComparison.CurrentCultureIgnoreCase)).ToArray()
            : crew.OrderBy(e => e.Slot).Select(e => e.Id).ToArray();
        int last = Math.Max(0, (ids.Length - 1) / rows);
        page = Math.Clamp(page, 0, last);
        if (!ids.Contains(selected) && ids.Length != 0) selected = ids[page * rows];
        for (int i = 0; i < rows && page * rows + i < ids.Length; i++)
        {
            int id = ids[page * rows + i];
            int y = (registry ? 202 : 172) + i * 30;
            var r = l.Box(20, y, 269, 28);
            RhodesCrewEntry entry = crew.FirstOrDefault(e => e.Id == id);
            bool here = crew.Any(e => e.Id == id);
            bool active = id == selected;
            Fill(r, active ? Edge : r.Contains(f.Pointer) ? RhodesUI.Hover : Paper);
            Portrait(id, l.Box(26, y + 3, 22, 22));
            f.Label(56, y + 6, 154, RhodesHomePlayer.Name(id), .78f, active ? White : Ink);
            f.Label(215, y + 7, 67, Text(here ? entry.Role.ToString() : "OffDuty"), .68f, active ? Dim : Muted);
            if (f.Take(r)) { selected = id; notice = null; }
        }
        if (f.Button(l.Box(20, 419, 50, 25), "<", page > 0)) page--;
        if (f.Button(l.Box(239, 419, 50, 25), ">", page < last)) page++;
        Center(l.Box(73, 419, 163, 25), Text("Page", page + 1, last + 1), l.Scale * .65f, Muted);

        bool onDuty = crew.Any(e => e.Id == selected);
        var duty = crew.FirstOrDefault(e => e.Id == selected);
        bool met = home.HasMet(selected);
        bool pinned = home.IsPinned(selected);
        var panel = l.Box(302, 133, 432, 311);
        Fill(panel, Paper);
        if (ids.Length == 0) { f.Label(318, 152, 397, Text("NoResults"), .82f, Muted); return; }
        RhodesUI.Slot(l.Box(313, 145, 72, 72), true, false);
        Portrait(selected, l.Box(317, 149, 64, 64));
        f.Label(393, 151, 328, RhodesHomePlayer.Name(selected), 1.03f, Ink);
        f.Label(394, 180, 322, onDuty ? Text("Station", Text("Zone" + duty.Zone), Text(duty.Role.ToString()))
            : Text("OffDuty"), .72f, Ink);
        f.Label(394, 202, 322, Text(met ? "Known" : "Unknown"), .67f, Muted);
        Fill(l.Box(318, 221, 398, 1), Rule);
        f.Paragraph(318, 226, 398, met ? home.Dialogue(selected) : Text(onDuty ? "MeetHint" : "InviteHint"), Muted, 3);
        if (onDuty)
        {
            var offer = home.Quote(selected);
            string product = Text("Trade", Lang.GetItemNameValue(offer.item), offer.count, offer.silver);
            if (f.Button(l.Box(318, 288, 398, 27), product, met && aboard && home.CanMeet(selected), action: true))
                SetNotice(home.Trade(selected));
        }
        f.Paragraph(318, 322, 398, home.IsRegistered(selected) ? home.SupportText(selected) : Text("Unregistered"), Ink, 2);
        if (aboard && onDuty)
        {
            f.Label(318, 362, 192, Location(selected), .68f, Muted);
            if (f.Button(l.Box(519, 354, 199, 30), Text(tracked == selected ? "StopTracking" : "Track"), true, tracked == selected))
            {
                if (tracked == selected) tracked = null;
                else { tracked = selected; Close(); }
            }
        }
        if (f.Button(l.Box(318, 397, 190, 32), Text("Talk"), aboard && onDuty && home.CanMeet(selected)))
            Converse(selected);
        if (f.Button(l.Box(519, 397, 199, 32), Text(pinned ? "Unpin" : "Pin"),
            home.IsRegistered(selected) && (!onDuty || duty.Role != RhodesCrewRole.Staff), pinned))
            SetNotice(home.TryTogglePin(selected) ? (pinned ? "Unpinned" : "PinnedNotice") : "PinUnavailable");
    }

    private static void Support(Frame f, RhodesHomePlayer home, bool aboard)
    {
        var l = f.L;
        var active = home.Registered.Where(home.IsSupport).Distinct().Take(2).ToArray();
        f.Label(22, 136, W - 44, Text("SupportTitle", active.Length), .90f, Ink);
        f.Paragraph(22, 167, W - 44, Text(aboard ? "SupportIntro" : "SupportShore"), Muted, 2);
        for (int i = 0; i < 2; i++)
        {
            int x = 20 + i * 360;
            Fill(l.Box(x, 213, 354, 70), Paper);
            if (i >= active.Length) { f.Label(x + 14, 229, 327, Text("Vacant", i + 1), .81f, Muted); continue; }
            int id = active[i];
            Portrait(id, l.Box(x + 12, 226, 43, 43));
            f.Label(x + 64, 226, 203, RhodesHomePlayer.Name(id), .84f, Ink);
            f.Label(x + 64, 250, 271, home.SupportText(id), .65f, Muted);
            if (f.Button(l.Box(x + 269, 221, 73, 24), Text("Remove"), aboard))
                SetNotice(home.TryToggleSupport(id) ? "Removed" : "ActionUnavailable");
        }
        var available = home.Crew.Select(e => e.Id).Where(id => home.IsRegistered(id) && home.HasMet(id) && !home.IsSupport(id)).Distinct().ToArray();
        f.Label(22, 297, W - 44, Text("Available"), .75f, Ink);
        for (int i = 0; i < available.Length && i < 12; i++)
        {
            int id = available[i], x = 20 + i % 4 * 180, y = 325 + i / 4 * 42;
            if (f.Button(l.Box(x, y, 174, 34), RhodesHomePlayer.Name(id), home.CanAssignSupport(id)))
                SetNotice(home.TryToggleSupport(id) ? "SupportAdded" : "ActionUnavailable");
        }
        if (available.Length == 0) f.Label(22, 329, W - 44, Text("NoSupport"), .72f, Muted);
    }

    private static void Duties(Frame f, RhodesHomePlayer home, bool aboard)
    {
        var l = f.L;
        f.Label(21, 135, W - 44, Text("DutyHeadline"), .93f, Ink);
        f.Paragraph(22, 167, W - 44, Text("DutyIntro"), Muted, 2);
        int stage = home.DutyStage;
        int[] stageX = { 20, 260, 500 };
        for (int i = 0; i < 3; i++)
        {
            bool done = i < stage, current = i == stage;
            int x = stageX[i];
            Fill(l.Box(x, 211, 234, 70), current ? Edge : Paper);
            f.Label(x + 13, 221, 209, Text("Duty" + i), .79f, current ? White : Ink);
            f.Label(x + 13, 249, 209, Text(done ? "Done" : current ? "Current" : "Later"), .68f, current ? Dim : Muted);
        }
        Fill(l.Box(20, 294, 714, 93), Paper);
        f.Paragraph(34, 306, 682, home.DutyText, Ink, 2);
        f.Label(34, 362, 540, home.ErrandNote, .77f, Ink);
        if (home.ErrandTarget is int target && f.Button(l.Box(580, 352, 136, 32), Text("Track"), aboard))
        {
            tracked = target;
            Close();
        }
        if (f.Button(l.Box(20, 404, 270, 34), Text(stage >= 3 ? "DutyComplete" : "ReportDuty"), aboard && stage < 3, action: true))
            SetNotice(home.TryAdvanceDuty() ? "DutySaved" : "DutyNotReady");
        if (f.Button(l.Box(463, 404, 271, 34), Text("Tab1"))) { tab = 1; registry = false; page = 0; }
    }

    private static void Leave()
    {
        if (RhodesIslandShip.Travel(true, false))
        {
            Main.playerInventory = false;
            tracked = null;
            Close();
        }
        else SetNotice("TravelBusy");
    }

    private static void SetNotice(string key)
    {
        notice = Text(key);
        noticeUntil = OperatorPanelClock.Now + OperatorPanelClock.NoticeDuration;
    }

    private static string Text(string name, params object[] args) => Language.GetTextValue(Key + name, args);

    private static void Portrait(int id, Rectangle r)
    {
        Texture2D t;
        if (id == -1 && ModContent.RequestIfExists<Texture2D>(
            "ArknightsMod/Content/Items/Armor/Caster/Amiya/AmiyaHead", out var art, AssetRequestMode.ImmediateLoad))
            t = art.Value;
        else if (!OperatorCatalog.TryGet(id, out var profile) || !OperatorCatalog.TryLoadPortrait(profile, out t))
        {
            Center(r, "•", .72f, Ink);
            return;
        }
        Main.spriteBatch.Draw(t, OperatorCatalog.FitPortrait(t.Width, t.Height, r), Color.White);
    }

    private static void Fill(Rectangle r, Color c) => Main.spriteBatch.Draw(TextureAssets.MagicPixel.Value, r, c);

    private static void Border(Rectangle r, Color c)
    {
        Fill(new Rectangle(r.X, r.Y, r.Width, 1), c);
        Fill(new Rectangle(r.X, r.Bottom - 1, r.Width, 1), c);
        Fill(new Rectangle(r.X, r.Y, 1, r.Height), c);
        Fill(new Rectangle(r.Right - 1, r.Y, 1, r.Height), c);
    }

    private static void FitText(Vector2 at, string text, float scale, float width, Color color)
    {
        scale = Math.Min(scale, width / Math.Max(1, FontAssets.MouseText.Value.MeasureString(text).X));
        scale = Math.Max(.08f, scale);
        if (color == White || color == Dim || color == RhodesUI.Cyan)
            Utils.DrawBorderString(Main.spriteBatch, text, at, color, scale);
        else
            Main.spriteBatch.DrawString(FontAssets.MouseText.Value, text, at, color, 0, Vector2.Zero, scale, SpriteEffects.None, 0);
    }

    private static void Center(Rectangle r, string text, float scale, Color color)
    {
        float width = FontAssets.MouseText.Value.MeasureString(text).X;
        scale = Math.Min(scale, (r.Width - 8f) / Math.Max(1, width));
        var at = new Vector2(MathF.Round(r.Center.X - width * scale / 2), MathF.Round(r.Center.Y - 10 * scale));
        FitText(at, text, scale, r.Width - 8f, color);
    }

    private static void WrapText(Vector2 at, string text, float scale, float width, Color color, int maxLines)
    {
        if (string.IsNullOrWhiteSpace(text)) return;
        var font = FontAssets.MouseText.Value;
        var lines = new List<string>();
        foreach (var paragraph in text.Replace("\r", "").Split('\n'))
        {
            string left = paragraph;
            while (left.Length > 0)
            {
                int n = 1;
                while (n < left.Length && font.MeasureString(left[..(n + 1)]).X * scale <= width) n++;
                if (n < left.Length && left[n] != ' ')
                {
                    int word = left.LastIndexOf(' ', n - 1);
                    if (word >= n / 2) n = word;
                }
                lines.Add(left[..n].TrimEnd());
                left = left[n..].TrimStart();
            }
        }
        for (int i = 0; i < lines.Count && i < maxLines; i++)
        {
            string line = lines[i];
            if (i + 1 == maxLines && lines.Count > maxLines) line += "…";
            FitText(at + new Vector2(0, i * font.LineSpacing * scale), line, scale, width, color);
        }
    }
}





