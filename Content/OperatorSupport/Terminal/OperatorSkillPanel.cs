using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.GameInput;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace ArknightsMod.Content.OperatorSupport;

/// <summary>One preference editor shared by the active squad rail and the physical terminal.</summary>
public sealed class OperatorSkillPanel : ModSystem
{
    private static int selected;
    private static bool fromTerminal, hudInventory;
    private static long rejectedAmmoUntil;
    private static OperatorPanelInputGate inputGate;
    private static ulong lastSquadTick = ulong.MaxValue;
    private static readonly int[] cachedSquad = new int[OperatorDispatcher.SlotCount];
    private static int cachedCount;
    private static readonly Color White = new(247, 246, 242);
    private static readonly Color LightBlue = new(163, 220, 255);

    internal static string Text(string key, params object[] args) =>
        Language.GetTextValue("Mods.ArknightsMod.OperatorSkillPanel." + key, args);

    public override void Unload() => Close();

    public override void OnWorldUnload() { lastSquadTick = ulong.MaxValue; Close(); }

    internal static bool Open(int operatorId, bool viaTerminal)
    {
        if (!CanShow() || !CanConfigure(operatorId)) return false;
        selected = operatorId;
        fromTerminal = viaTerminal;
        hudInventory = !viaTerminal && OperatorAmmoLoadout.CanConfigure(operatorId);
        rejectedAmmoUntil = 0;
        // The battle portrait uses the same cursor inventory as the terminal. Open the
        // backpack to make a real stack available; this neither equips nor consumes anything.
        if (hudInventory) Main.playerInventory = true;
        inputGate.Open(Main.mouseLeft, Main.mouseRight);
        Main.mouseLeftRelease = false;
        SoundEngine.PlaySound(SoundID.MenuOpen);
        return true;
    }

    private static void Close()
    {
        selected = 0;
        fromTerminal = hudInventory = false;
        rejectedAmmoUntil = 0;
    }

    internal static void CloseTerminalPanel()
    {
        if (fromTerminal) Close();
    }

    private static int TacticCount(int id)
    {
        if (EditingSentry && id == AdvancedOperatorDispatcher.Bagpipe) return 0;
        if (OperatorTactics.IsDefender(id)) return 0; // Attack/Defense replaces the normal orders row.
        int count = OperatorTactics.Options(id).Count;
        return count == 0 && OperatorTactics.Preference(null, id) != OperatorTactic.Default ? 1 : count;
    }

    internal static bool CanConfigure(int id) => OperatorCatalog.TryGet(id, out _);

    private static bool CanShow() => !Main.dedServ && !Main.gameMenu && !Main.mapFullscreen &&
        !Main.LocalPlayer.dead;

    private static int GetActive(Span<int> squad)
    {
        if (lastSquadTick != Main.GameUpdateCount)
        {
            lastSquadTick = Main.GameUpdateCount;
            Array.Clear(cachedSquad);
            cachedCount = 0;
            foreach (Projectile actor in Main.ActiveProjectiles)
            {
                if (actor.owner != Main.myPlayer || actor.ModProjectile is not FieldOperator { Terminal: null }) continue;
                int slot = (int)actor.ai[1], id = (int)actor.ai[0];
                if ((uint)slot >= cachedSquad.Length || cachedSquad[slot] != 0 || !OperatorCatalog.TryGet(id, out _)) continue;
                cachedSquad[slot] = id;
                cachedCount++;
            }
        }
        cachedSquad.AsSpan().CopyTo(squad);
        return cachedCount;
    }

    private static int PortraitTop(int width, int count) => (width - 54 * count) / 2 < 540 ? 76 : 12;

    private static Rectangle PortraitBox(int rank, int count)
    {
        int width = (int)(Main.screenWidth / Main.UIScale);
        const int cell = 54;
        return new Rectangle((width - cell * count) / 2 + rank * cell + 3, PortraitTop(width, count), 48, 53);
    }

    private readonly record struct ConfigLayout(Rectangle Bounds, float Scale, int Skills, int TacticCount, bool Ammo, bool Input, bool Medic, bool CanCast)
    {
        internal const int Width = 378;
        internal int FireOrderTop => 59;
        internal int SkillsTop => Medic ? 187 + (PhantomLink.Enabled ? 32 : 0) : 118;
        internal int AfterSkills => SkillsTop + (Skills == 0 ? 0 : Skills > 4 ? 152 : 77);
        internal int TacticsTop => AfterSkills + (CanCast ? 38 : 0);
        internal int TacticRows => (TacticCount + 2) / 3;
        internal int AfterTactics => TacticsTop + (TacticCount == 0 ? 0 : 28 + TacticRows * 32);
        internal int InputTop => AfterTactics;
        internal int AmmoTop => InputTop + (Input ? 59 : 0);
        internal int Footer => AmmoTop + (Ammo ? 82 : 0) + 8;
        internal int Height => Footer + 35;

        internal Rectangle Box(int x, int y, int width, int height)
        {
            int left = Bounds.X + (int)MathF.Round(x * Scale);
            int top = Bounds.Y + (int)MathF.Round(y * Scale);
            return new Rectangle(left, top,
                Math.Max(1, Bounds.X + (int)MathF.Round((x + width) * Scale) - left),
                Math.Max(1, Bounds.Y + (int)MathF.Round((y + height) * Scale) - top));
        }

        internal Rectangle Choice(int i)
        {
            int columns = Skills > 4 ? 3 : Skills;
            int step = (Width - 26) / Math.Max(1, columns);
            return Box(13 + i % columns * step, SkillsTop + i / columns * 75, step - 5, 70);
        }

        internal Rectangle Tactic(int i)
        {
            int columns = Math.Min(3, Math.Max(1, TacticCount));
            int step = (Width - 26) / columns;
            return Box(13 + i % columns * step, TacticsTop + 22 + i / columns * 32, step - 5, 28);
        }

        internal Rectangle FireOrderChoice(int i) => Box(13 + i * ((Width - 26) / 2), FireOrderTop + 22, (Width - 26) / 2 - 5, 28);
        internal Rectangle AttackInputChoice(int i) => Box(13 + i * ((Width - 26) / 2), InputTop + 22, (Width - 26) / 2 - 5, 28);
        internal Rectangle AmmoSlot => Box(13, AmmoTop + 22, 46, 46);
        internal Rectangle Close => Box(Width - 34, 7, 26, 28);
    }

    private static ConfigLayout GetLayout(int activeCount, int id)
    {
        int sw = (int)(Main.screenWidth / Main.UIScale);
        int sh = (int)(Main.screenHeight / Main.UIScale);
        var dimensions = new ConfigLayout(default, 1f, OptionCount(id),
            TacticCount(id), OperatorAmmoLoadout.CanConfigure(id), OperatorSkillSettings.HasAttackInput(id), OperatorMedicalSupport.Supports(id),
            !EditingSentry && OperatorSkillSettings.CanCommand(id));
        int height = dimensions.Height;
        float scale = Math.Min(1f, Math.Min(Math.Max(1, sw - 24) / (float)ConfigLayout.Width,
            Math.Max(1, sh - 24) / (float)height));
        int dockFrom = dimensions.Ammo && Main.playerInventory ? 258 : 0;
        int preferredY = dockFrom != 0 ? dockFrom : fromTerminal ? 76 : PortraitTop(sw, activeCount) + 61;
        if (dockFrom != 0)
        {
            // Keeping the player's five bag rows clear lets a real ammo stack be picked up
            // without closing the panel, including at the game's highest UI scaling.
            float dockScale = (sh - preferredY - 12) / (float)height;
            scale = Math.Min(scale, Math.Max(.35f, dockScale));
        }
        int width = Math.Max(1, (int)MathF.Round(ConfigLayout.Width * scale));
        int scaledHeight = Math.Max(1, (int)MathF.Round(height * scale));
        int y = Math.Max(8, Math.Min(sh - scaledHeight - 8, preferredY));
        return dimensions with { Bounds = new Rectangle((sw - width) / 2, y, width, scaledHeight), Scale = scale };
    }

    private static int OptionCount(int id)
    {
        int mask = OperatorSkillSettings.AvailableMask(id);
        if (mask == 0) return 0;
        int count = !EditingSentry && OperatorSkillSettings.CanCommand(id) ? 0 : 1;
        for (int skill = 1; skill <= OperatorSkillSettings.MaxSkillOptions; skill++)
            if ((mask & (1 << (skill - 1))) != 0) count++;
        return count;
    }

    private static bool ValidSelection(Span<int> squad)
    {
        if (selected == 0) return false;
        if (fromTerminal) return OperatorTerminalPanel.ContainsOperatorForSkills(selected);
        foreach (int id in squad) if (id == selected) return Main.playerInventory == hudInventory;
        return false;
    }

    // This covers the inventory's separate earlier input layer too. Only occupied portrait boxes and this popup own the cursor.
    internal static bool OwnsPointer()
    {
        if (!CanShow()) return false;
        Point mouse = Main.MouseScreen.ToPoint();
        Span<int> squad = stackalloc int[OperatorDispatcher.SlotCount];
        int count = GetActive(squad);
        if (ValidSelection(squad) && GetLayout(count, selected).Bounds.Contains(mouse)) return true;
        if (Main.playerInventory) return false;
        for (int i = 0; i < count; i++)
            if (PortraitBox(i, count).Contains(mouse)) return true;
        return false;
    }

    public override void UpdateUI(GameTime gameTime)
    {
        if (OwnsPointer()) Capture();
    }

    private static void Capture()
    {
        Main.LocalPlayer.mouseInterface = true;
        PlayerInput.LockVanillaMouseScroll("ArknightsMod/OperatorSkillPanel");
    }

    internal static bool Draw()
    {
        if (!CanShow())
        {
            Close();
            return true;
        }

        Span<int> squad = stackalloc int[OperatorDispatcher.SlotCount];
        int count = GetActive(squad);
        if (selected != 0 && (!ValidSelection(squad) ||
            Main.keyState.IsKeyDown(Keys.Escape) && Main.oldKeyState.IsKeyUp(Keys.Escape)))
            Close();

        Point mouse = Main.MouseScreen.ToPoint();
        int rank = 0;
        foreach (int id in squad)
        {
            if (Main.playerInventory) break;
            if (id == 0 || !OperatorCatalog.TryGet(id, out OperatorProfile profile)) continue;
            Rectangle box = PortraitBox(rank++, count);
            bool hover = box.Contains(mouse);
            RhodesUI.Slot(box, true, hover || selected == id);
            Rectangle icon = new(box.X + 4, box.Y + 2, box.Width - 8, 37);
            OperatorCatalog.DrawPortrait(Main.spriteBatch, id, icon, Color.White);
            Player owner = Main.LocalPlayer;
            bool canCast = OperatorSkillSettings.CanCommand(id);
            var runtime = canCast ? OperatorWeaponRuntime.Deployed(owner, id) : null;
            var state = runtime?.Status() ?? default;
            string mode = ModeLabel(owner, id);
            Fill(new Rectangle(box.X + 1, box.Bottom - 14, box.Width - 2, 13), new Color(27, 34, 42, 220));
            Label(mode, new Rectangle(box.X + 2, box.Bottom - 15, box.Width - 4, 13), .60f, LightBlue);
            if (state.Skill > 0)
            {
                Color bar = state.Active ? Color.Orange : state.Pending ? Color.Gold : state.Ready ? Color.SpringGreen : LightBlue;
                Fill(new Rectangle(box.X + 2, box.Bottom - 3, box.Width - 4, 2), Color.Black);
                int width = (int)((box.Width - 4) * state.Progress);
                if (width > 0) Fill(new Rectangle(box.X + 2, box.Bottom - 3, width, 2), bar);
            }
            if (!hover) continue;
            Capture();
            string name = Language.GetTextValue(profile.NameKey);
            string tip = Text(OperatorSkillSettings.AvailableMask(id) == 0 ? "SettingsHover" : "PortraitHover", name, mode);
            if (canCast)
            {
                bool manual = OperatorSkillSettings.IsManual(owner, id);
                int skill = OperatorSkillSettings.Selected(owner, id);
                tip += "\n" + OperatorSkillSettings.SkillName(id, skill) + " · " + CastState(state, skill, false);
                if (manual) tip += "\n" + Text("CastHint");
                if (manual && Main.mouseRight && Main.mouseRightRelease)
                {
                    Main.mouseRightRelease = false;
                    if (runtime?.Command(owner) == true) SoundEngine.PlaySound(SoundID.MenuTick);
                }
            }
            Main.instance.MouseText(tip);
            if (Main.mouseLeft && Main.mouseLeftRelease) Open(id, false);
        }

        if (selected != 0 && OperatorCatalog.TryGet(selected, out OperatorProfile current))
            DrawPopup(current, mouse, count);
        return true;
    }

    private static void DrawPopup(OperatorProfile profile, Point mouse, int activeCount)
    {
        Player player = Main.LocalPlayer;
        var layout = GetLayout(activeCount, profile.Id);
        var box = layout.Bounds;
        bool hoverPane = box.Contains(mouse);
        if (hoverPane) Capture();
        inputGate.Observe(Main.mouseLeft, Main.mouseRight);
        bool left = hoverPane && Main.mouseLeft && Main.mouseLeftRelease && inputGate.LeftReady;
        bool hoverClose = layout.Close.Contains(mouse);
        if (hoverClose && left)
        {
            Main.mouseLeftRelease = false;
            Close();
            SoundEngine.PlaySound(SoundID.MenuClose);
            return;
        }

        RhodesUI.Frame(box, layout.Close, hoverClose);
        Label(Text(layout.Skills == 0 ? "SettingsTitle" : "Title", Language.GetTextValue(profile.NameKey)),
            layout.Box(15, 11, ConfigLayout.Width - 63, 22), layout.Scale, White, false);
        Label(Text(layout.Skills == 0 ? "SettingsSubtitle" : layout.CanCast ? "CastSubtitle" : "Subtitle"), layout.Box(15, 36, ConfigLayout.Width - 30, 18),
            .69f * layout.Scale, White, false);

        if (layout.Medic) DrawMedicPolicy(layout, player, profile, mouse, left);
        else DrawFireOrder(layout, player, profile, mouse, left);
        if (layout.Skills != 0) DrawSkills(layout, player, profile, mouse, left);
        if (layout.CanCast) DrawCastBar(layout, player, profile.Id, mouse, left);
        if (layout.TacticCount != 0) DrawTactics(layout, player, profile, mouse, left);
        if (layout.Input) DrawAttackInput(layout, player, profile, mouse, left);
        if (layout.Ammo) DrawAmmo(layout, player, profile, mouse, left);

        Label(Text("OnlyPreference"), layout.Box(15, layout.Footer, ConfigLayout.Width - 30, 20),
            .66f * layout.Scale, White, false);
    }

    private static void DrawMedicPolicy(ConfigLayout layout, Player player, OperatorProfile profile, Point mouse, bool left)
    {
        var policy = OperatorMedicSettings.Get(player, profile.Id);
        Label(Text("MedicPriority"), layout.Box(15, layout.FireOrderTop, ConfigLayout.Width - 30, 17),
            .76f * layout.Scale, White, false);
        int choices = PhantomLink.Enabled ? 5 : 4;
        for (int i = 0; i < choices; i++)
        {
            bool isToggle = i >= 2;
            var (key, selected) = i switch
            {
                0 => ("MedicLowest", policy.LowestLife),
                1 => ("MedicSelf", !policy.LowestLife),
                2 => ("MedicTown", policy.HealTown),
                3 => ("MedicEnemy", policy.HealEnemies),
                _ => ("MedicCompanions", policy.HealCompanions)
            };
            Rectangle button = isToggle ? layout.Box(13, 114 + (i - 2) * 32, ConfigLayout.Width - 30, 28)
                : layout.FireOrderChoice(i);
            bool hovered = button.Contains(mouse);
            DrawButton(button, selected, hovered);
            if (isToggle)
            {
                Label(Text(key),
                    layout.Box(23, 120 + (i - 2) * 32, ConfigLayout.Width - 115, 17), .72f * layout.Scale, White, false);
                Label(Text(selected ? "MedicEnabled" : "MedicDisabled"),
                    layout.Box(ConfigLayout.Width - 80, 120 + (i - 2) * 32, 53, 17), .72f * layout.Scale, selected ? LightBlue : White);
            }
            else Label(Text(key), Padding(button, 4, 5, 19, layout.Scale),
                .72f * layout.Scale, selected ? LightBlue : White);
            if (!hovered) continue;
            Main.instance.MouseText(Text(key + "Hover"));
            if (!left || !isToggle && selected) continue;
            Main.mouseLeftRelease = false;
            var next = i switch
            {
                2 => policy with { HealTown = !selected },
                3 => policy with { HealEnemies = !selected },
                4 => policy with { HealCompanions = !selected },
                _ => policy with { LowestLife = i == 0 }
            };
            OperatorMedicSettings.Set(player, profile.Id, next);
            SoundEngine.PlaySound(SoundID.MenuTick);
        }
    }

    private static bool EditingSentry => fromTerminal && OperatorTerminalPanel.EditingAdvanced;

    private static void DrawFireOrder(ConfigLayout layout, Player player, OperatorProfile profile, Point mouse, bool left)
    {
        var squadOrder = player.GetModPlayer<OperatorAttackOrderPlayer>();
        bool guard = profile.Defender && !EditingSentry;
        Label(Text(guard ? "DefenderOrderTitle" : "FireOrderTitle"), layout.Box(15, layout.FireOrderTop, ConfigLayout.Width - 30, 17),
            .76f * layout.Scale, White, false);
        for (int i = 0; i < 2; i++)
        {
            bool direct = i == 1;
            var stance = direct ? OperatorTactic.DefenderAttack : OperatorTactic.Defensive;
            bool selected = guard ? OperatorTactics.Preference(player, profile.Id) == stance
                : squadOrder.DirectAttackFor(profile.Id) == direct;
            var button = layout.FireOrderChoice(i);
            bool hovered = button.Contains(mouse);
            DrawButton(button, selected, hovered);
            string caption = guard ? Text(direct ? "DefenderAttack" : "DefenderDefense")
                : OperatorTerminalPanel.Text(direct ? "DirectAttack" : "CommandAttack");
            Label(caption,
                Padding(button, 4, 5, 19, layout.Scale), .72f * layout.Scale, selected ? LightBlue : White);
            if (!hovered) continue;
            Main.instance.MouseText(guard ? Text(direct ? "DefenderAttackHover" : "DefenderDefenseHover")
                : EditingSentry ? OperatorTerminalPanel.Text(direct ? "SentryDirect" : "SentryCommand")
                : OperatorTerminalPanel.Text(direct ? "DirectAttackHover" : "CommandAttackHover"));
            if (!left) continue;
            Main.mouseLeftRelease = false;
            if (selected) continue;
            if (guard) OperatorTactics.SetPreference(player, profile.Id, stance);
            else squadOrder.SetDirectAttack(profile.Id, direct);
            SoundEngine.PlaySound(SoundID.MenuTick);
        }
    }

    internal static string ModeLabel(Player owner, int id)
    {
        if (OperatorSkillSettings.CanCommand(id))
            return Text(OperatorSkillSettings.IsManual(owner, id) ? "ManualShort" : "CastShort",
                OperatorSkillSettings.Selected(owner, id));
        if (OperatorSkillSettings.AvailableMask(id) == 0) return Text("SettingsShort");
        int choice = OperatorSkillSettings.Preference(owner, id);
        return choice == 0 ? Text("AutoShort") : Text("FixedShort", choice);
    }

    private static string CastState(SquadSkillStatus state, int slot, bool command)
    {
        if (state.Skill == 0) return Text("NotOnField");
        if (state.Skill != slot) return Text("Switching");
        if (state.Active) return Text("Casting");
        if (state.Pending) return Text("Pending");
        if (state.Ready) return Text(command ? "CastNow" : "Ready");
        return Text("Charging", (int)(100 * state.Progress));
    }

    private static void DrawCastBar(ConfigLayout layout, Player player, int id, Point mouse, bool left)
    {
        var runtime = OperatorWeaponRuntime.Deployed(player, id);
        var state = runtime?.Status() ?? default;
        int slot = OperatorSkillSettings.Selected(player, id);
        bool manual = OperatorSkillSettings.IsManual(player, id);
        for (int i = 0; i < 3; i++)
        {
            var box = layout.Box(13 + i * 117, layout.AfterSkills + 2, 112, 29);
            bool hovered = box.Contains(mouse);
            bool chosen = i == (manual ? 1 : 0);
            bool enabled = i != 2 || manual && state.Ready && !state.Pending && state.Skill == slot;
            string label = i == 2 ? CastState(state, slot, manual) : Text(i == 0 ? "AutoCast" : "ManualCast");
            DrawButton(box, chosen, hovered && enabled);
            Label(label, Padding(box, 4, 5, 19, layout.Scale), .72f * layout.Scale,
                chosen ? LightBlue : i == 2 && enabled ? Color.SpringGreen : White);
            if (!hovered) continue;
            Main.instance.MouseText(Text(i == 0 || i == 2 && !manual ? "AutoCastHint" : "CastHint"));
            if (!left || chosen || !enabled) continue;
            Main.mouseLeftRelease = false;
            if (i == 2)
            {
                if (runtime?.Command(player) != true) continue;
            }
            else
            {
                if (!OperatorSkillSettings.SetManual(player, id, i == 1)) continue;
                runtime?.CancelCommand();
            }
            SoundEngine.PlaySound(SoundID.MenuTick);
        }
    }

    private static void DrawSkills(ConfigLayout layout, Player player, OperatorProfile profile, Point mouse, bool left)
    {
        Span<int> options = stackalloc int[OperatorSkillSettings.MaxSkillOptions + 1];
        int count = layout.CanCast ? 0 : 1, mask = OperatorSkillSettings.AvailableMask(profile.Id);
        options[0] = 0;
        for (int id = 1; id <= OperatorSkillSettings.MaxSkillOptions; id++)
            if ((mask & (1 << (id - 1))) != 0) options[count++] = id;
        int recommended = layout.CanCast ? OperatorSkillSettings.DefaultSkill(profile.Id) : 0;
        int pref = layout.CanCast ? OperatorSkillSettings.Selected(player, profile.Id) :
            OperatorSkillSettings.Preference(player, profile.Id);
        for (int i = 0; i < count; i++)
        {
            int option = options[i];
            var choice = layout.Choice(i);
            bool hover = choice.Contains(mouse);
            bool chosen = pref == option;
            DrawButton(choice, chosen, hover);
            string name = option == 0 ? Text("Automatic") : OperatorSkillSettings.SkillName(profile.Id, option);
            Label(option == 0 ? Text("AutoShort") : Text(option == recommended ? "DefaultSkill" : "FixedShort", option),
                Padding(choice, 3, 5, 14, layout.Scale), .68f * layout.Scale, chosen ? LightBlue : White);
            Texture2D icon = option == 0 ? null : OperatorSkillSettings.NativeSkill(profile.Id, option)?.Icon?.Value;
            var art = SquadArts.Find(profile.Id, option);
            if (icon != null || art != null)
            {
                int w = Math.Max(1, (int)(28 * layout.Scale)), h = Math.Max(1, (int)(26 * layout.Scale));
                Rectangle iconBox = new(choice.Center.X - w / 2, choice.Y + (int)(20 * layout.Scale), w, h);
                if (icon != null) Main.spriteBatch.Draw(icon, OperatorCatalog.FitPortrait(icon.Width, icon.Height, iconBox), Color.White);
                else OperatorCatalog.DrawPortrait(Main.spriteBatch, profile.Id, iconBox, Color.White);
            }
            Label(name, Padding(choice, 3, icon != null || art != null ? 47 : 34, 17, layout.Scale), .68f * layout.Scale, White);
            if (!hover) continue;
            Main.instance.MouseText(art != null ? name + "\n" + Text(art.Key + "Desc", art.Duration / 60, art.Recovery / 60)
                : option == 0 ? Text("AutoHover") : Text("FixedHover", name));
            if (!left || chosen) continue;
            Main.mouseLeftRelease = false;
            if (OperatorSkillSettings.SetPreference(player, profile.Id, option))
            {
                if (layout.CanCast) OperatorWeaponRuntime.Deployed(player, profile.Id)?.CancelCommand();
                SoundEngine.PlaySound(SoundID.MenuTick);
            }
        }
    }

    private static void DrawTactics(ConfigLayout layout, Player player, OperatorProfile profile, Point mouse, bool left)
    {
        var options = OperatorTactics.Options(profile.Id);
        var selectedTactic = OperatorTactics.Preference(player, profile.Id);
        bool fixedTactic = options.Count <= 1;
        Label(Text("TacticsTitle"), layout.Box(15, layout.TacticsTop, ConfigLayout.Width - 30, 17), .76f * layout.Scale, White, false);
        for (int i = 0; i < layout.TacticCount; i++)
        {
            var tactic = options.Count == 0 ? selectedTactic : options[i];
            var target = layout.Tactic(i);
            bool hover = target.Contains(mouse);
            string caption = OperatorTactics.Label(tactic);
            if (fixedTactic) caption = Text("FixedTactic", caption);
            DrawButton(target, fixedTactic || tactic == selectedTactic, hover && !fixedTactic);
            Label(caption, Padding(target, 5, 5, 19, layout.Scale), .72f * layout.Scale, White);
            if (!hover) continue;
            Main.instance.MouseText(Text(fixedTactic ? "FixedTacticHover" : "TacticHover", OperatorTactics.Label(tactic)));
            if (!left || fixedTactic) continue;
            Main.mouseLeftRelease = false;
            if (OperatorTactics.SetPreference(player, profile.Id, tactic))
                SoundEngine.PlaySound(SoundID.MenuTick);
        }
    }

    private static void DrawAttackInput(ConfigLayout layout, Player player, OperatorProfile profile, Point mouse, bool left)
    {
        int id = profile.Id, gated = OperatorSkillSettings.AlternateSkill(id);
        var saved = OperatorSkillSettings.AttackInput(player, id);
        Label(Text("AttackInputTitle"), layout.Box(15, layout.InputTop, ConfigLayout.Width - 30, 17), .76f * layout.Scale, White, false);
        for (int i = 0; i < 2; i++)
        {
            var option = (OperatorAttackInput)i;
            var box = layout.AttackInputChoice(i);
            bool hover = box.Contains(mouse);
            string title = i == 0 ? Text("AttackLeft") : gated == 0
                ? Text("AttackRight") : Text("AttackRightGated", gated);
            DrawButton(box, option == saved, hover);
            Label(title, Padding(box, 4, 5, 19, layout.Scale), .72f * layout.Scale, White);
            if (!hover) continue;
            Main.instance.MouseText(i == 0 ? Text("AttackLeftHover") : gated == 0 ? Text("AttackRightHover")
                : Text("AttackRightGateHover", OperatorSkillSettings.SkillName(id, gated)));
            if (!left) continue;
            Main.mouseLeftRelease = false;
            if (OperatorSkillSettings.SetAttackInput(player, id, option)) SoundEngine.PlaySound(SoundID.MenuTick);
        }
    }

    private static void DrawAmmo(ConfigLayout layout, Player player, OperatorProfile profile, Point mouse, bool left)
    {
        int top = layout.AmmoTop, id = profile.Id;
        var slot = layout.AmmoSlot;
        bool hover = slot.Contains(mouse);
        if (hover && left)
        {
            Main.mouseLeftRelease = false;
            Item cursor = Main.mouseItem ?? new Item();
            if (OperatorAmmoLoadout.TryExchange(player, id, ref cursor))
            {
                Main.mouseItem = cursor ?? new Item();
                player.inventory[58] = Main.mouseItem;
                rejectedAmmoUntil = 0;
                SoundEngine.PlaySound(SoundID.Grab);
            }
            else if (!cursor.IsAir)
            {
                rejectedAmmoUntil = OperatorPanelClock.Now + OperatorPanelClock.NoticeDuration;
                SoundEngine.PlaySound(SoundID.MenuTick);
            }
        }

        float scale = layout.Scale;
        Label(Text("AmmoTitle"), layout.Box(15, top, ConfigLayout.Width - 30, 17), .76f * scale, White, false);
        Item stored = OperatorAmmoLoadout.Stored(player, id);
        bool loaded = stored is { IsAir: false };
        RhodesUI.Slot(slot, true, hover);
        if (loaded)
        {
            Main.instance.LoadItem(stored.type);
            Texture2D art = TextureAssets.Item[stored.type].Value;
            var animation = Main.itemAnimations[stored.type];
            Rectangle frame = animation != null ? animation.GetFrame(art) : art.Frame();
            Main.spriteBatch.Draw(art,
                OperatorCatalog.FitPortrait(frame.Width, frame.Height, layout.Box(17, top + 24, 38, 35)), frame, Color.White);
            Label(stored.stack.ToString(), layout.Box(15, top + 51, 42, 14), .68f * scale, White);
        }
        else
        {
            Label("+", layout.Box(14, top + 30, 44, 28), 1f * scale, White);
        }
        Label(loaded ? Text("LoadedAmmo", stored.Name, stored.stack) : Text("EmptyAmmo"),
            layout.Box(69, top + 23, ConfigLayout.Width - 83, 20), .71f * scale, loaded ? LightBlue : White, false);
        bool rejected = OperatorPanelClock.Now < rejectedAmmoUntil;
        Label(Text(rejected ? "AmmoRejected" : "AmmoAction"), layout.Box(69, top + 45, ConfigLayout.Width - 83, 30),
            .67f * scale, rejected ? new Color(255, 217, 146) : White, false);
        if (hover) Main.instance.MouseText(Text(loaded ? "AmmoLoadedHover" : "AmmoEmptyHover", loaded ? stored.Name : string.Empty));
    }

    private static void DrawButton(Rectangle bounds, bool selected, bool hover)
    {
        RhodesUI.Button(bounds, hover, selected);
    }

    private static Rectangle Padding(Rectangle choice, int pad, int y, int height, float scale)
    {
        int px = (int)(pad * scale);
        return new Rectangle(choice.X + px, choice.Y + (int)(y * scale), Math.Max(1, choice.Width - px * 2), Math.Max(1, (int)(height * scale)));
    }

    private static void Fill(Rectangle box, Color color) =>
        Main.spriteBatch.Draw(TextureAssets.MagicPixel.Value, box, new Rectangle(0, 0, 1, 1), color);

    private static void Label(string text, Rectangle box, float scale, Color color, bool center = true)
    {
        float width = FontAssets.MouseText.Value.MeasureString(text).X;
        if (width > 0) scale = Math.Min(scale, box.Width / width);
        float x = center ? box.X + (box.Width - width * scale) / 2f : box.X;
        Utils.DrawBorderString(Main.spriteBatch, text, new Vector2(x, box.Y), color, scale);
    }
}
