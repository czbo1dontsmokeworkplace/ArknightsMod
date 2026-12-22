using System;
using ArknightsMod.Content.Contracts;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.GameInput;
using ReLogic.Content;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.UI;

namespace ArknightsMod.Content.OperatorSupport;

/// <summary>Pack editor. Only the real item instance may edit its own sockets.</summary>
public sealed partial class OperatorTerminalPanel : ModSystem
{
    private static OperatorDispatcher editing;
    internal static bool EditingAdvanced => editing is AdvancedOperatorDispatcher;
    private static bool returnToDeployment;
    private static OperatorPanelInputGate inputGate;
    private static string notice;
    private static long noticeExpires;
    private static bool dragging, handledDrag;
    private static Point dragOffset;
    private const string UpgradeArt = "ArknightsMod/Common/UI/BattleRecord/Images/";
    private static Asset<Texture2D> panelArt, slotArt, closeArt, actionArt;
    private static readonly Color Ink = new(249, 248, 245);
    private static readonly Color Dim = new(221, 222, 220);
    private static readonly Color Amber = new(255, 219, 155);

    private readonly record struct Layout(Rectangle Bounds, float Scale, int Columns, int Width, int Height)
    {
        public Rectangle Box(int x, int y, int w, int h)
        {
            int left = Bounds.X + (int)MathF.Round(x * Scale);
            int top = Bounds.Y + (int)MathF.Round(y * Scale);
            return new Rectangle(left, top, Math.Max(1, Bounds.X + (int)MathF.Round((x + w) * Scale) - left),
                Math.Max(1, Bounds.Y + (int)MathF.Round((y + h) * Scale) - top));
        }

        public Rectangle Slot(int i) => Box(20 + i % Columns * 92, 109 + i / Columns * 122, 82, 94);
        public Rectangle SkillButton(int i) => Box(20 + i % Columns * 92, 204 + i / Columns * 122, 82, 20);
        public Rectangle TitleBar => Box(11, 5, Width - 53, page == TerminalPage.Contract ? 38 : 60);
        public Rectangle AttackModeButton(bool direct) => Box(Width - (direct ? 110 : 200), 42, 88, 22);
        public Rectangle PhantomRosterButton => Box(Width - 158, 12, 112, 25);
        public Rectangle CloseButton => Box(Width - 38, 10, 30, 30);
        public Rectangle EjectButton => Box(Width - 127, Height - 45, 108, 32);
    }

    private static (double Width, double Height) LogicalViewport()
    {
        // Vanilla temporarily scales Main.screenWidth/Height during interface layers.
        // The backbuffer stays in pixels, so both UpdateUI and Draw get the same geometry.
        var buffer = Main.instance?.GraphicsDevice?.PresentationParameters;
        double scale = Math.Max(.01d, Main.UIScale);
        return ((buffer?.BackBufferWidth ?? Main.screenWidth) / scale,
            (buffer?.BackBufferHeight ?? Main.screenHeight) / scale);
    }

    private static Point Pointer()
    {
        // PlayerInput preserves physical mouse coordinates when vanilla swaps its zoom context.
        double scale = Math.Max(.01d, Main.UIScale);
        return new Point((int)Math.Floor(PlayerInput.MouseX / scale), (int)Math.Floor(PlayerInput.MouseY / scale));
    }

    private static Layout GetLayout()
    {
        var view = LogicalViewport();
        Layout layout = DefaultLayout(view.Width, view.Height);
        if (editing != null && Main.LocalPlayer.GetModPlayer<OperatorTerminalPlacement>().Position is Point position)
            layout = At(layout, position);
        return layout;
    }

    private static Layout At(Layout layout, Point pos) =>
        layout with { Bounds = new Rectangle(pos.X, pos.Y, layout.Bounds.Width, layout.Bounds.Height) };

    private static bool MostlyOffscreen(Rectangle panel, double visibleWidth, double visibleHeight)
    {
        if (panel.Width <= 0 || panel.Height <= 0) return true;
        double w = Math.Max(0d, Math.Min(panel.Right, visibleWidth) - Math.Max(panel.Left, 0));
        double h = Math.Max(0d, Math.Min(panel.Bottom, visibleHeight) - Math.Max(panel.Top, 0));
        // >=80% clipped is exactly <=20% visible. Keep fractional logical pixels at non-integral scales.
        return w * h * 5d <= (double)panel.Width * panel.Height;
    }

    private static void RestorePosition(Player player)
    {
        var placement = player.GetModPlayer<OperatorTerminalPlacement>();
        if (placement.Position is not Point position) return;
        var view = LogicalViewport();
        Layout layout = At(DefaultLayout(view.Width, view.Height), position);
        if (MostlyOffscreen(layout.Bounds, view.Width, view.Height)) placement.ResetPosition();
    }

    private static Layout DefaultLayout(double viewportWidth, double viewportHeight)
    {
        float sw = (float)viewportWidth, sh = (float)viewportHeight;
        // At compact scales use a 4 + 3 grid. Both the weapons and their
        // configuration buttons must remain above the footer in either layout.
        bool advanced = page == TerminalPage.Squad && editing is AdvancedOperatorDispatcher;
        int columns = !advanced && sw < 1010f ? 4 : OperatorDispatcher.SlotCount;
        int width = page == TerminalPage.Contract ? 790 : columns * 92 + 30;
        int rows = advanced ? 3 : (OperatorDispatcher.SlotCount + columns - 1) / columns;
        int height = page == TerminalPage.Contract ? 574 : Math.Max(page == TerminalPage.Ship ? 350 : 315, 160 + rows * 122);
        float scale = Math.Min(1f, Math.Min(Math.Max(1f, sw - 28f) / width, Math.Max(1f, sh - 28f) / height));
        // Fit under the five normal inventory rows at reduced UI viewports, where
        // docking at full size would otherwise cover their bottom row.
        const int inventoryBottom = 258, bottomMargin = 18;
        float dockScale = (sh - inventoryBottom - bottomMargin) / height;
        if (dockScale >= (advanced ? .76f : .52f)) scale = Math.Min(scale, dockScale);
        Point size = new((int)MathF.Round(width * scale), (int)MathF.Round(height * scale));
        int x = Math.Max(0, (int)((sw - size.X) / 2));
        int roomBelowInventory = (int)sh - size.Y - bottomMargin;
        int y = Math.Max(0, Math.Min(roomBelowInventory, Math.Max(inventoryBottom, (int)(sh * .53f) - size.Y / 2)));
        return new Layout(new Rectangle(x, y, size.X, size.Y), scale, columns, width, height);
    }

    internal static string Text(string key, params object[] args)
        => Language.GetTextValue("Mods.ArknightsMod.OperatorTerminal." + key, args);

    internal static void Open(OperatorDispatcher dispatcher)
    {
        if (editing != null && !Main.playerInventory) Close();
        if (dispatcher != null && ReferenceEquals(editing, dispatcher))
        {
            Close();
            return;
        }
        OpenSquad(dispatcher);
    }

    /// <summary>Open the actual held or equipped terminal; re-opening is idempotent.</summary>
    internal static void CloseForShipLog() { if (editing != null || guestContract) Close(); }

    internal static void OpenForDeployment(AdvancedOperatorDispatcher terminal)
    {
        if (OpenSquad(terminal)) returnToDeployment = true;
    }

    internal static bool OpenSquad(OperatorDispatcher dispatcher)
    {
        if (dispatcher == null || Main.dedServ || Main.gameMenu || Main.LocalPlayer.dead ||
            Find(Main.LocalPlayer, dispatcher) < 0) return false;
        RhodesHomePanel.Dismiss();
        if (editing != null && !Main.playerInventory) Close();
        if (!ReferenceEquals(editing, dispatcher))
        {
            guestContract = false;
            returnToDeployment = false;
            searchFocus = false;
            OperatorSkillPanel.CloseTerminalPanel();
            page = dispatcher.DedicatedPage ?? (dispatcher is AdvancedOperatorDispatcher ? TerminalPage.Squad
                : Main.LocalPlayer.GetModPlayer<OperatorTerminalPlacement>().LastPage);
            if (page == TerminalPage.Contract) ContractPanel.ResetDraft(Main.LocalPlayer);
            editing = dispatcher;
            RestorePosition(Main.LocalPlayer);
            inputGate.Open(Main.mouseLeft, Main.mouseRight);
            notice = null;
            SoundEngine.PlaySound(SoundID.MenuOpen);
        }
        Main.playerInventory = true;
        return true;
    }

    private static int Find(Player player, OperatorDispatcher dispatcher)
    {
        for (int i = 0; i < 50; i++)
            if (ReferenceEquals(player.inventory[i].ModItem, dispatcher)) return PlayerItemSlotID.Inventory0 + i;
        for (int i = 3; i < 10 && i < player.armor.Length; i++)
            if (player.IsItemSlotUnlockedAndUsable(i) && ReferenceEquals(player.armor[i].ModItem, dispatcher))
                return PlayerItemSlotID.Armor0 + i;
        return -1;
    }

    private static void Close()
    {
        if (returnToDeployment && !Main.gameMenu && Main.mouseItem.IsAir)
            Main.playerInventory = false;
        returnToDeployment = false;
        editing = null;
        guestContract = false;
        searchFocus = false;
        notice = null;
        inputGate = default;
        dragging = handledDrag = false;
        dragOffset = default;
        OperatorSkillPanel.CloseTerminalPanel();
    }

    public override void Load()
    {
        if (Main.dedServ) return;
        On_ItemSlot.MouseHover_ItemArray_int_int += HoverRealSlot;
        On_ItemSlot.LeftClick_ItemArray_int_int += ProtectLeftClick;
        On_ItemSlot.RightClick_ItemArray_int_int += ProtectRightClick;
        OpenKey = KeybindLoader.RegisterKeybind(Mod, "Open Rhodes Island Terminal", "O");
        panelArt = ModContent.Request<Texture2D>(UpgradeArt + "Panel");
        slotArt = ModContent.Request<Texture2D>(UpgradeArt + "WeaponSlot");
        closeArt = ModContent.Request<Texture2D>(UpgradeArt + "CloseButton");
        actionArt = ModContent.Request<Texture2D>(UpgradeArt + "UpgradeButton");
    }

    // The ship log shares the terminal's Battle Record artwork and asset lifetime.
    internal static void DrawFrame(Rectangle bounds, Rectangle cross, bool closeHover)
    {
        Main.spriteBatch.Draw(panelArt.Value, bounds, Color.White);
        Main.spriteBatch.Draw(closeArt.Value, cross, closeHover ? Color.White : new Color(225, 225, 223));
    }

    internal static void DrawSlot(Rectangle box, Color tint) =>
        Main.spriteBatch.Draw(slotArt.Value, box, tint);

    internal static void DrawAction(Rectangle box, Color tint)
    {
        var art = actionArt.Value;
        // Omit the baked weapon-upgrade chevrons.
        Main.spriteBatch.Draw(art, box, new Rectangle(30, 0, art.Width - 30, art.Height), tint);
    }

    public override void OnWorldUnload() => Close();

    public override void Unload()
    {
        if (!Main.dedServ)
        {
            On_ItemSlot.MouseHover_ItemArray_int_int -= HoverRealSlot;
            On_ItemSlot.LeftClick_ItemArray_int_int -= ProtectLeftClick;
            On_ItemSlot.RightClick_ItemArray_int_int -= ProtectRightClick;
        }
        OpenKey = null;
        panelArt = slotArt = closeArt = actionArt = null;
        Close();
    }

    internal static bool ContainsOperatorForSkills(int id)
    {
        if (editing == null || !Main.playerInventory || Find(Main.LocalPlayer, editing) < 0) return false;
        if (editing is AdvancedOperatorDispatcher) return AdvancedOperatorDispatcher.ArtName(id) != null;
        for (int i = 0; i < OperatorDispatcher.SlotCount; i++)
            if (OperatorDispatcher.TryProfile(editing.Stored(i), out OperatorProfile profile) && profile.Id == id)
                return true;
        return false;
    }

    private static bool OwnsPointer() => (editing != null || guestContract) && !Main.gameMenu && Main.playerInventory &&
        !Main.LocalPlayer.dead && (guestContract || Find(Main.LocalPlayer, editing) >= 0)
        && (dragging || handledDrag || GetLayout().Bounds.Contains(Pointer()));

    // On exceptionally short UI viewports an inventory slot might still be behind
    // the overlay. Prevent vanilla from taking that click before the dispatcher draws.
    private static void ProtectLeftClick(On_ItemSlot.orig_LeftClick_ItemArray_int_int orig, Item[] inventory, int context, int slot)
    {
        if (OwnsPointer() || OperatorSkillPanel.OwnsPointer()) return;
        if (Main.mouseLeft && Main.mouseLeftRelease && ItemSlot.ShiftInUse && TryQuickStore(inventory, context, slot))
        {
            Main.mouseLeftRelease = false;
            return;
        }
        orig(inventory, context, slot);
    }

    private static void ProtectRightClick(On_ItemSlot.orig_RightClick_ItemArray_int_int orig, Item[] inventory, int context, int slot)
    {
        if (OwnsPointer() || OperatorSkillPanel.OwnsPointer()) return;
        if (Main.mouseRight && Main.mouseRightRelease && TryQuickStore(inventory, context, slot))
        {
            Main.mouseRightRelease = false;
            return;
        }
        orig(inventory, context, slot);
    }


    private static bool CanQuickStoreFrom(Item[] inventory, int context, int slot) =>
        editing != null && editing is not AdvancedOperatorDispatcher && page == TerminalPage.Squad && Main.playerInventory && !Main.gameMenu && !Main.LocalPlayer.dead &&
        Main.mouseItem.IsAir && context == ItemSlot.Context.InventoryItem && (uint)slot < 50 &&
        ReferenceEquals(inventory, Main.LocalPlayer.inventory) &&
        Find(Main.LocalPlayer, editing) >= 0 && Main.cursorOverride is not (2 or 3) &&
        inventory[slot] is { favorited: false } item && OperatorDispatcher.TryProfile(item, out _);

    // Shared by both click gestures. Rejections leave the exact item in its slot.
    internal static string QuickStore(Item[] inventory, int slot, OperatorDispatcher dispatcher)
    {
        if ((uint)slot >= 50 || dispatcher?.Supports(TerminalPage.Squad) != true ||
            dispatcher is AdvancedOperatorDispatcher) return "OnlyOperatorWeapons";
        Item weapon = inventory[slot];
        if (weapon is not { favorited: false } || !OperatorDispatcher.TryProfile(weapon, out var profile))
            return "OnlyOperatorWeapons";
        if (!OperatorCatalog.IsStageUnlocked(profile)) return "OperatorLocked";
        if (dispatcher.Duplicates(weapon, -1)) return "Duplicate";
        for (int i = 0; i < OperatorDispatcher.Capacity; i++)
        {
            if (dispatcher.Stored(i) != null) continue;
            dispatcher.Put(i, weapon);
            inventory[slot] = new Item();
            return null;
        }
        return "TerminalFull";
    }

    private static bool TryQuickStore(Item[] inventory, int context, int slot)
    {
        if (!CanQuickStoreFrom(inventory, context, slot)) return false;
        Player player = Main.LocalPlayer;
        int parent = Find(player, editing);
        string failure = QuickStore(inventory, slot, editing);
        if (failure != null) Warn(failure);
        else
        {
            Sync(player, PlayerItemSlotID.Inventory0 + slot);
            Sync(player, parent);
            Recipe.FindRecipes();
            SoundEngine.PlaySound(SoundID.Grab);
        }
        return true;
    }

    private static void HoverRealSlot(On_ItemSlot.orig_MouseHover_ItemArray_int_int orig, Item[] inventory, int context, int slot)
    {
        if (OwnsPointer() || OperatorSkillPanel.OwnsPointer()) return;
        orig(inventory, context, slot);
        if (ItemSlot.ShiftInUse && CanQuickStoreFrom(inventory, context, slot))
            Main.cursorOverride = 9; // Vanilla inventory-to-chest cursor.
        if (!Main.playerInventory || !Main.mouseMiddle || !Main.mouseMiddleRelease ||
            context is not (ItemSlot.Context.InventoryItem or ItemSlot.Context.EquipAccessory) ||
            inventory[slot].ModItem is not OperatorDispatcher dispatcher) return;

        // Main.HoverItem is a tooltip clone. Resolve from the actual inventory/armor array, never that clone.
        var player = Main.LocalPlayer;
        bool localSlot = ReferenceEquals(inventory, player.inventory) || ReferenceEquals(inventory, player.armor);
        if (!localSlot || Find(player, dispatcher) < 0) return;
        Main.mouseMiddleRelease = false;
        Open(dispatcher);
    }

    public override void ModifyInterfaceLayers(System.Collections.Generic.List<GameInterfaceLayer> layers)
    {
        int at = layers.FindIndex(l => l.Name == "Vanilla: Mouse Text");
        if (at < 0) return;
        layers.Insert(at++, new LegacyGameInterfaceLayer("ArknightsMod: Operator deployment", AdvancedDeployment.Draw, InterfaceScaleType.UI));
        layers.Insert(at, new LegacyGameInterfaceLayer("ArknightsMod: Operator dispatcher", Draw, InterfaceScaleType.UI));
        // Drawing order is explicit: the shared popup must sit above the physical terminal.
        layers.Insert(at + 1, new LegacyGameInterfaceLayer("ArknightsMod: Operator skills", OperatorSkillPanel.Draw, InterfaceScaleType.UI));
    }

    private static bool StillOpen()
    {
        if (editing == null && !guestContract) return false;
        if (!Main.gameMenu && Main.playerInventory && !Main.LocalPlayer.dead &&
            (guestContract || Find(Main.LocalPlayer, editing) >= 0) &&
            !(Main.keyState.IsKeyDown(Keys.Escape) && Main.oldKeyState.IsKeyUp(Keys.Escape))) return true;
        Close();
        return false;
    }

    public override void UpdateUI(GameTime gameTime)
    {
        if (Main.dedServ || !StillOpen()) return;
        var player = Main.LocalPlayer;
        var layout = GetLayout();
        var pointer = Pointer();
        handledDrag = UpdateDrag(player.GetModPlayer<OperatorTerminalPlacement>(), layout, pointer,
            Main.mouseLeft, Main.mouseLeftRelease && inputGate.LeftReady && !OperatorSkillPanel.OwnsPointer());
        if (handledDrag && Main.mouseLeft) Main.mouseLeftRelease = false;
        if (!OwnsPointer()) return;
        player.mouseInterface = true;
        PlayerInput.LockVanillaMouseScroll("ArknightsMod/OperatorDispatcher");
    }

    private static bool UpdateDrag(OperatorTerminalPlacement placement, Layout layout,
        Point pointer, bool down, bool pressed)
    {
        if (dragging)
        {
            if (!down) dragging = false;
            else
            {
                Point moved = pointer - dragOffset;
                if (moved != layout.Bounds.Location) placement.Set(moved);
            }
            return true; // The press/drag/release belongs to the title, not an item underneath.
        }
        if (!down || !pressed || !layout.TitleBar.Contains(pointer) || layout.CloseButton.Contains(pointer)
            || PhantomLink.Enabled && page == TerminalPage.Squad && !EditingAdvanced && layout.PhantomRosterButton.Contains(pointer)
            || layout.AttackModeButton(false).Contains(pointer) || layout.AttackModeButton(true).Contains(pointer))
            return false;
        dragging = true;
        dragOffset = pointer - layout.Bounds.Location;
        return true;
    }

    private static bool Draw()
    {
        if (Main.dedServ) return true;
        if (!StillOpen()) return true;
        var dispatcher = editing;
        Player player = Main.LocalPlayer;
        int inventorySlot = Find(player, dispatcher);
        var layout = GetLayout();
        Point hover = Pointer();
        bool pointer = layout.Bounds.Contains(hover);
        inputGate.Observe(Main.mouseLeft, Main.mouseRight);
        bool left = !dragging && !handledDrag && pointer && inputGate.LeftReady && Main.mouseLeft && Main.mouseLeftRelease;
        bool right = !dragging && !handledDrag && pointer && inputGate.RightReady && Main.mouseRight && Main.mouseRightRelease;
        bool shift = Main.keyState.IsKeyDown(Keys.LeftShift) || Main.keyState.IsKeyDown(Keys.RightShift);
        if (pointer)
        {
            player.mouseInterface = true;
            PlayerInput.LockVanillaMouseScroll("ArknightsMod/OperatorDispatcher");
        }

        if (HandleTabs(layout, hover, left)) return true;
        if (page != TerminalPage.Squad) return DrawAuxiliary(layout, player, hover, left, right);

        if (dispatcher is AdvancedOperatorDispatcher advanced)
            return DrawAdvanced(advanced, inventorySlot, player, layout, hover, left, right);

        int hoveredSlot = -1, skillHover = -1;
        for (int i = 0; i < OperatorDispatcher.SlotCount; i++)
        {
            if (layout.Slot(i).Contains(hover)) hoveredSlot = i;
            if (layout.SkillButton(i).Contains(hover)) skillHover = i;
        }
        // This panel draws first; let the shared skill popup consume clicks if it overlaps.
        if (OperatorSkillPanel.OwnsPointer()) left = right = false;

        bool closeHover = layout.CloseButton.Contains(hover);
        bool ejectHover = layout.EjectButton.Contains(hover);
        bool canHoverMode = !dragging && !handledDrag && !OperatorSkillPanel.OwnsPointer();
        bool commandHover = canHoverMode && layout.AttackModeButton(false).Contains(hover);
        bool directHover = canHoverMode && layout.AttackModeButton(true).Contains(hover);
        bool rosterHover = PhantomLink.Enabled && canHoverMode && layout.PhantomRosterButton.Contains(hover);
        if (rosterHover && left)
        {
            Consume();
            if (Main.mouseItem.IsAir && PhantomLink.OpenRoster(player))
            {
                Close();
                return true;
            }
        }
        var squadOrder = player.GetModPlayer<OperatorAttackOrderPlayer>();
        if (closeHover && left)
        {
            Consume();
            Close();
            SoundEngine.PlaySound(SoundID.MenuClose);
            return true;
        }
        if (left && (commandHover || directHover))
        {
            Consume();
            if (squadOrder.DirectAttack != directHover || squadOrder.HasOverrides)
            {
                squadOrder.SetDirectAttack(directHover);
                SoundEngine.PlaySound(SoundID.MenuTick);
            }
        }
        else if ((ejectHover && left && dispatcher.HasStored) || (shift && right && hoveredSlot >= 0))
        {
            Consume();
            EjectAll(player, dispatcher, inventorySlot);
        }
        else if (skillHover >= 0 && left)
        {
            Consume();
            if (OperatorDispatcher.TryProfile(dispatcher.Stored(skillHover), out OperatorProfile skillOperator))
                OperatorSkillPanel.Open(skillOperator.Id, true);
        }
        else if (hoveredSlot >= 0 && (left || right))
        {
            Consume();
            if (left) Exchange(player, dispatcher, inventorySlot, hoveredSlot);
            else EjectOne(player, dispatcher, inventorySlot, hoveredSlot);
        }

        // Share actual Battle Record weapon-upgrade artwork and its silver/graphite/blue hierarchy.
        DrawFrame(layout.Bounds, layout.Box(layout.Width - 30, 17, 16, 18), closeHover);
        Label(layout, TerminalTitle, 22, 14, 1.04f, Ink, layout.Width - (PhantomLink.Enabled ? 190 : 74));
        if (PhantomLink.Enabled)
        {
            DrawAction(layout.PhantomRosterButton, rosterHover ? Color.White : new Color(211, 221, 232));
            Label(layout, Text("PhantomRoster"), layout.Width - 154, 16, .74f, Ink, 104, center: true);
            if (rosterHover) Main.instance.MouseText(Text(Main.mouseItem.IsAir ? "PhantomRosterHint" : "PhantomCursor"));
        }
        Fill(layout.Box(20, 66, layout.Width - 40, 1), new Color(37, 37, 37, 152));

        int capacity = OperatorDispatcher.Capacity;
        int occupied = 0, ready = 0;
        for (int i = 0; i < OperatorDispatcher.SlotCount; i++)
        {
            Item stored = dispatcher.Stored(i);
            if (stored != null) occupied++;
            if (i < capacity && OperatorDispatcher.TryProfile(stored, out var profile) && OperatorCatalog.IsStageUnlocked(profile)) ready++;
        }
        Label(layout, Text("DeckCount", ready, capacity, occupied), 22, 42, .76f, Dim, layout.Width - 230);
        DrawAttackMode(layout, false, !squadOrder.HasOverrides && !squadOrder.DirectAttack, commandHover);
        DrawAttackMode(layout, true, !squadOrder.HasOverrides && squadOrder.DirectAttack, directHover);

        for (int i = 0; i < OperatorDispatcher.SlotCount; i++)
        {
            int sx = 20 + i % layout.Columns * 92, sy = 109 + i / layout.Columns * 122;
            bool locked = i >= capacity;
            Item stored = dispatcher.Stored(i);
            bool staged = OperatorDispatcher.TryProfile(stored, out var profile);
            bool readySlot = staged && !locked && OperatorCatalog.IsStageUnlocked(profile);
            Color frameTint = locked ? new Color(149, 149, 151) : hoveredSlot == i ? Color.White : new Color(222, 222, 224);
            var slot = layout.Box(sx, sy, 82, 73);
            DrawSlot(slot, frameTint);
            if (hoveredSlot == i)
                Border(slot, locked ? new Color(255, 216, 151) : new Color(246, 246, 244));
            SmallNumber(layout, i, sx, sy);

            if (stored != null)
            {
                Color tint = readySlot ? Color.White : new Color(174, 174, 174);
                if (!staged || !DrawHead(profile, layout.Box(sx + 17, sy + 8, 48, 54), tint))
                    DrawItem(stored, layout.Box(sx + 20, sy + 14, 42, 44), tint);
            }
            else if (locked)
                DrawLock(layout, sx + 35, sy + 34);
            else
                DrawPlus(layout, sx + 41, sy + 36);

            string tag = staged ? Language.GetTextValue(profile.NameKey) :
                locked ? Text("LockedShort") : stored != null ? Text("Unmatched") : Text("Empty");
            Label(layout, tag, sx, sy + 76, .75f, readySlot || hoveredSlot == i ? Ink : Dim, 82, center: true);
            if (staged)
            {
                bool hasSkill = OperatorSkillSettings.AvailableMask(profile.Id) != 0;
                int choice = OperatorSkillSettings.Preference(player, profile.Id);
                var skill = layout.SkillButton(i);
                DrawAction(skill, skillHover == i ? Color.White : new Color(206, 213, 223));
                string shortMode = choice == 0 ? OperatorSkillPanel.Text("AutoShort") :
                    OperatorSkillPanel.Text("FixedShort", choice);
                string caption = hasSkill ? OperatorSkillPanel.Text("SkillButton", shortMode) :
                    OperatorSkillPanel.Text("SettingsShort");
                Label(layout, caption, sx + 3, sy + 96, .63f, Ink, 76, center: true);
                if (skillHover == i && !OperatorSkillPanel.OwnsPointer())
                {
                    string name = Language.GetTextValue(profile.NameKey);
                    Main.instance.MouseText(OperatorSkillPanel.Text(hasSkill ? "PortraitHover" : "SettingsHover", name, shortMode));
                }
            }
        }

        bool canEject = occupied > 0;
        DrawAction(layout.EjectButton, canEject ? ejectHover ? Color.White : new Color(223, 223, 223) : new Color(125, 125, 125));
        Label(layout, Text("Eject"), layout.Width - 123, layout.Height - 39, .76f, canEject ? Ink : Dim, 100, center: true);

        bool hasNotice = notice != null && OperatorPanelClock.Now < noticeExpires;
        bool hoveredLocked = hoveredSlot >= capacity;
        string status = hasNotice ? notice : hoveredLocked ? Text("SlotLocked", Text("Lock" + hoveredSlot)) : Text("Controls");
        if (layout.Columns < OperatorDispatcher.SlotCount)
        {
            Label(layout, status, 20, layout.Height - 52, .68f, hasNotice || hoveredLocked ? Amber : Dim, layout.Width - 149);
            if (!hasNotice && !hoveredLocked)
                Label(layout, Text("ControlsMore"), 20, layout.Height - 32, .63f, Dim, layout.Width - 149);
        }
        else
            Label(layout, !hasNotice && !hoveredLocked ? Text("Controls") + "  /  " + Text("ControlsMore") : status,
                20, layout.Height - 35, .7f, hasNotice || hoveredLocked ? Amber : Dim, layout.Width - 157);

        if (commandHover || directHover)
            Main.instance.MouseText(Text(directHover ? "DirectAttackHover" : "CommandAttackHover") + " " + Text("AttackModeApplyAll"));

        DrawTabs(layout, hover);
        if (ejectHover && canEject)
            Main.instance.MouseText(Text("EjectHover"));
        return true;
    }

    private static void DrawAttackMode(Layout layout, bool direct, bool selected, bool hovered)
    {
        var button = layout.AttackModeButton(direct);
        DrawAction(button, selected ? new Color(214, 235, 255) : hovered ? new Color(203, 210, 221) : new Color(136, 146, 159));
        if (selected) Border(button, Amber);
        Label(layout, Text(direct ? "DirectAttack" : "CommandAttack"), layout.Width - (direct ? 106 : 196),
            43, .73f, selected ? Ink : Dim, 80, center: true);
    }

    private static void SmallNumber(Layout layout, int i, int sx, int sy)
    {
        var number = layout.Box(sx + 4, sy + 4, 25, 16);
        Fill(number, new Color(46, 46, 46, 220));
        Label(layout, (i + 1).ToString("00"), sx + 4, sy + 1, .63f, Ink, 25, center: true);
    }

    private static bool DrawHead(OperatorProfile profile, Rectangle slot, Color color)
    {
        // Same complete original head asset used by the tooltip, without its dark badge backing.
        if (!OperatorCatalog.TryLoadPortrait(profile, out var art))
            return false;
        Main.spriteBatch.Draw(art, OperatorCatalog.FitPortrait(art.Width, art.Height, slot), null, color);
        return true;
    }

    private static void Exchange(Player player, OperatorDispatcher dispatcher, int parent, int slot)
    {
        Item held = Main.mouseItem;
        Item stored = dispatcher.Stored(slot);
        if (held.IsAir)
        {
            if (stored == null) return;
            Main.mouseItem = stored;
            dispatcher.Put(slot, null);
        }
        else
        {
            if (!OperatorDispatcher.TryProfile(held, out var profile) || held.stack != 1)
            { Warn("OnlyOperatorWeapons"); return; }
            if (slot >= OperatorDispatcher.Capacity)
            { Warn("SocketLocked"); return; }
            if (!OperatorCatalog.IsStageUnlocked(profile))
            { Warn("OperatorLocked"); return; }
            if (dispatcher.Duplicates(held, slot))
            { Warn("Duplicate"); return; }
            Main.mouseItem = stored ?? new Item();
            dispatcher.Put(slot, held);
        }
        // Mirror vanilla cursor inventory bookkeeping so equipment sync cannot resurrect the moved stack.
        player.inventory[58] = Main.mouseItem;
        Sync(player, parent);
        Sync(player, PlayerItemSlotID.InventoryMouseItem);
        SoundEngine.PlaySound(SoundID.Grab);
    }

    private static int Free(Player player)
    {
        for (int j = 10; j < 50; j++) if (player.inventory[j].IsAir) return j;
        for (int j = 0; j < 10; j++) if (player.inventory[j].IsAir) return j;
        return -1;
    }
    private static void EjectOne(Player player, OperatorDispatcher dispatcher, int parent, int slot)
    {
        Item stored = dispatcher.Stored(slot);
        if (stored == null) return;
        int free = Free(player);
        if (free < 0) { Warn("PackFull"); return; }
        player.inventory[free] = stored;
        dispatcher.Put(slot, null);
        Sync(player, PlayerItemSlotID.Inventory0 + free);
        Sync(player, parent);
        SoundEngine.PlaySound(SoundID.Grab);
    }

    private static void EjectAll(Player player, OperatorDispatcher dispatcher, int parent)
    {
        int count = 0;
        for (int i = 0; i < OperatorDispatcher.SlotCount; i++)
        {
            Item stored = dispatcher.Stored(i);
            if (stored == null) continue;
            int free = Free(player);
            if (free < 0) { Warn("PackFull"); break; }
            player.inventory[free] = stored;
            dispatcher.Put(i, null);
            Sync(player, PlayerItemSlotID.Inventory0 + free);
            count++;
        }
        if (count > 0)
        {
            Sync(player, parent);
            SoundEngine.PlaySound(SoundID.Grab);
        }
    }

    private static void Sync(Player player, int slot)
    {
        if (Main.netMode == NetmodeID.MultiplayerClient)
            NetMessage.SendData(MessageID.SyncEquipment, number: player.whoAmI, number2: slot);
    }

    private static void Consume()
    {
        Main.mouseLeftRelease = Main.mouseRightRelease = false;
    }

    private static void Warn(string key)
    {
        notice = Text(key);
        noticeExpires = OperatorPanelClock.Now + OperatorPanelClock.NoticeDuration;
        SoundEngine.PlaySound(SoundID.MenuTick);
    }

    private static void DrawItem(Item item, Rectangle box, Color color)
    {
        Main.instance.LoadItem(item.type);
        Texture2D art = TextureAssets.Item[item.type].Value;
        var animation = Main.itemAnimations[item.type];
        Rectangle frame = animation != null ? animation.GetFrame(art) : art.Frame();
        Main.spriteBatch.Draw(art, OperatorCatalog.FitPortrait(frame.Width, frame.Height, box), frame, color);
    }

    private static void DrawPlus(Layout layout, int x, int y)
    {
        var graphite = new Color(77, 77, 77);
        Fill(layout.Box(x - 5, y - 1, 11, 2), graphite);
        Fill(layout.Box(x - 1, y - 5, 2, 11), graphite);
    }

    private static void DrawLock(Layout layout, int x, int y)
    {
        var graphite = new Color(49, 49, 49);
        Border(layout.Box(x + 3, y - 5, 8, 8), graphite);
        Fill(layout.Box(x, y, 14, 10), graphite);
        Fill(layout.Box(x + 6, y + 3, 2, 4), new Color(175, 176, 177));
    }

    private static void Fill(Rectangle box, Color color) =>
        Main.spriteBatch.Draw(TextureAssets.MagicPixel.Value, box, new Rectangle(0, 0, 1, 1), color);

    private static void Border(Rectangle r, Color color)
    {
        Fill(new Rectangle(r.X, r.Y, r.Width, 1), color);
        Fill(new Rectangle(r.X, r.Bottom - 1, r.Width, 1), color);
        Fill(new Rectangle(r.X, r.Y, 1, r.Height), color);
        Fill(new Rectangle(r.Right - 1, r.Y, 1, r.Height), color);
    }

    private static void Label(Layout layout, string text, int x, int y, float scale, Color color, int maxWidth, bool center = false)
    {
        var box = layout.Box(x, y, maxWidth, 1);
        float width = FontAssets.MouseText.Value.MeasureString(text).X;
        float realScale = scale * layout.Scale;
        if (width * realScale > box.Width && width > 0f) realScale = box.Width / width;
        float left = center ? box.X + (box.Width - width * realScale) / 2f : box.X;
        Utils.DrawBorderString(Main.spriteBatch, text, new Vector2(left, box.Y), color, realScale);
    }
}
