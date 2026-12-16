using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.GameInput;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.UI;

namespace ArknightsMod.Content.Items.Developer.BossProgress;

internal sealed class BossPanel : ModSystem
{
    private static readonly Color[] Colors =
        [new(104, 196, 132), new(104, 178, 238), new(224, 140, 238), new(255, 183, 96)];
    private static readonly Dictionary<string, Asset<Texture2D>> Icons = new();
    private static readonly List<int> Pages = new();
    private static bool open, summon, armed;
    private static Rectangle bounds;
    private static int columns, step, hover, flash, timer, page;
    private static float scale;
    private static List<BossEntry> List => summon ? BossRegistry.Summons : BossRegistry.Entries;
    private static Point Pointer => new(PlayerInput.MouseX, PlayerInput.MouseY);
    internal static bool Hovering => open && bounds.Contains(Pointer);
    internal static string Text(string key) => Language.GetTextValue("Mods.ArknightsMod.BossProgress." + key);
    private static int Px(int size) => (int)MathF.Round(size * scale);

    public override void OnWorldUnload() => open = false;
    public override void Unload()
    {
        open = false;
        Icons.Clear();
    }

    internal static void Toggle(bool summoning)
    {
        if (open && summon == summoning)
        {
            Close();
            return;
        }
        open = true;
        summon = summoning;
        armed = false;
        hover = flash = -1;
        timer = page = 0;
        Layout(Pointer);
        SoundEngine.PlaySound(SoundID.MenuOpen with { Volume = .68f });
    }

    private static void Close()
    {
        open = false;
        SoundEngine.PlaySound(SoundID.MenuClose with { Volume = .58f });
    }

    // Keep complete rows and repeat the group title on a continuation page.
    private static void Layout(Point center)
    {
        scale = Math.Clamp(Main.UIScale * Math.Max(1f, Main.screenHeight / 1440f), .85f, 2.5f);
        scale = Math.Min(scale, Math.Min((Main.screenWidth - 24) / 526f, (Main.screenHeight - 24) / 355f));
        scale = Math.Max(.25f, scale);
        step = Px(80);
        columns = Math.Clamp((Main.screenWidth - Px(36) - 16) / step, 1, 8);
        int width = columns * step + Px(30);
        int limit = Math.Min(Main.screenHeight - 20, Math.Max(Px(600), (int)(Main.screenHeight * .83f))) - Px(68);
        int used = 0, height = 0, lastGroup = -1;
        Pages.Clear();
        Pages.Add(0);
        for (int i = 0; i < List.Count;)
        {
            int group = List[i].Group;
            int row = step + (lastGroup != group ? Px(36) : 0);
            if (used > 0 && used + row > limit)
            {
                Pages.Add(i);
                used = 0;
                row = step + Px(36);
            }
            used += row;
            height = Math.Max(height, used);
            lastGroup = group;
            i = RowEnd(i);
        }
        page = Math.Clamp(page, 0, Pages.Count - 1);
        height += Px(68);
        bounds = new Rectangle(Math.Clamp(center.X - width / 2, 8, Math.Max(8, Main.screenWidth - width - 8)),
            Math.Clamp(center.Y - height / 2, 8, Math.Max(8, Main.screenHeight - height - 8)), width, height);
    }

    private static int RowEnd(int first)
    {
        int end = first + 1;
        while (end < List.Count && end - first < columns && List[end].Group == List[first].Group) end++;
        return end;
    }

    public override void UpdateUI(GameTime gameTime)
    {
        if (!open) return;
        var player = Main.LocalPlayer;
        if (!BossSummonRequestSystem.CanRequest(player) || Main.playerInventory ||
            Main.mapFullscreen || player.talkNPC != -1)
        {
            open = false;
            return;
        }
        if (!Hovering) return;
        player.mouseInterface = true;
        PlayerInput.LockVanillaMouseScroll("ArknightsMod/BossProgress");
        if (Pages.Count > 1 && PlayerInput.ScrollWheelDelta != 0 && !PlayerInput.IgnoreMouseInterface)
            page = Math.Clamp(page - Math.Sign(PlayerInput.ScrollWheelDelta), 0, Pages.Count - 1);
    }

    public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers)
    {
        if (!open) return;
        int layer = layers.FindIndex(l => l.Name == "Vanilla: Mouse Text");
        if (layer >= 0) layers.Insert(layer, new LegacyGameInterfaceLayer(
            "Arknights: Boss progress", Draw, InterfaceScaleType.None));
    }

    private static bool Draw()
    {
        if (!open) return true;
        Layout(bounds.Center);
        Point mouse = Pointer;
        bool inside = bounds.Contains(mouse) && !PlayerInput.IgnoreMouseInterface;
        if (inside) Main.LocalPlayer.mouseInterface = true;
        // The opening click must be released before any tile can be activated.
        if (!Main.mouseLeft && !Main.mouseRight) armed = true;
        bool left = inside && armed && Main.mouseLeft && Main.mouseLeftRelease;
        bool right = inside && armed && Main.mouseRight && Main.mouseRightRelease;
        if (left || right)
        {
            armed = false;
            if (left) Main.mouseLeftRelease = false;
            if (right) Main.mouseRightRelease = false;
        }

        int x = bounds.X + Px(18), y = bounds.Y + Px(12), end = bounds.Right - Px(18);
        Fill(bounds, new Color(12, 14, 20, 244));
        Border(bounds, new Color(94, 110, 132), 2);
        Label(Text(summon ? "Summon" : "Progress"), x, y + Px(2), Color.White, 1.08f);
        if (Button(new(end - Px(32), y, Px(32), Px(30)), "×", Color.Salmon, left))
        {
            Close();
            return true;
        }
        if (!summon)
        {
            string all = Text(BossProgressLockSystem.Complete(Bulk.All) ? "ClearAll" : "All");
            if (Button(new(end - Px(196), y, Px(74), Px(30)), all, Color.Gold, left))
                BulkClick(Bulk.All);
            if (Button(new(end - Px(114), y, Px(74), Px(30)), Text("Invert"), Color.Orange, left))
                BulkClick(Bulk.Invert);
        }
        if (Pages.Count > 1)
        {
            int mid = x + (end - x - (summon ? Px(32) : Px(196)) + Px(122)) / 2;
            if (Button(new(mid - Px(68), y, Px(30), Px(30)), "<", Color.LightGray, left))
                page = (page + Pages.Count - 1) % Pages.Count;
            if (Button(new(mid + Px(38), y, Px(30), Px(30)), ">", Color.LightGray, left))
                page = (page + 1) % Pages.Count;
            Utils.DrawBorderString(Main.spriteBatch, $"{page + 1}/{Pages.Count}",
                new Vector2(mid, y + Px(15)), Color.White, scale * .85f, .5f, .5f);
        }
        y += Px(40);
        string tooltip = null;
        int hovered = -1, lastGroup = -1;
        int stop = page + 1 < Pages.Count ? Pages[page + 1] : List.Count;
        if (timer > 0) timer--;
        for (int first = Pages[page]; first < stop; first = RowEnd(first))
        {
            var head = List[first];
            int group = head.Group;
            Color color = head.Source?.Name == "CalamityMod" ? Colors[2] :
                head.Source?.Name == "Redemption" ? Color.Turquoise : Colors[(int)head.Phase];
            if (lastGroup != group)
            {
                lastGroup = group;
                string title = head.GroupName;
                bool edit = !summon && BossRegistry.Progress.Exists(e => e.Group == group);
                float fit = (end - x - (edit ? Px(148) : 0)) / Math.Max(1f, FontAssets.MouseText.Value.MeasureString(title).X);
                Label(title, x, y + Px(3), color, Math.Min(.95f, fit / scale));
                if (edit)
                {
                    string label = Text(BossProgressLockSystem.Complete(group) ? "Clear" : "Mark");
                    if (Button(new(end - Px(136), y, Px(136), Px(26)), label, color, left)) BulkClick(group);
                }
                y += Px(36);
            }
            int rowEnd = RowEnd(first);
            for (int index = first; index < rowEnd; index++)
            {
                var entry = List[index];
                Rectangle slot = new(x + (index - first) * step, y, step - Px(6), step - Px(6));
                bool over = inside && slot.Contains(mouse);
                bool locked = !summon && BossProgressLockSystem.IsLocked(entry);
                if (over)
                {
                    hovered = index;
                    if (summon ? left : entry.Editable && ((left && !locked) || right))
                    {
                        BossProgressLockSystem.Request(summon ? BossAction.Summon : right ? BossAction.Lock : BossAction.Toggle, index);
                        flash = index;
                        timer = 8;
                        SoundEngine.PlaySound(SoundID.MenuTick);
                    }
                    string info = summon ? Text("SpawnHint") : !entry.Editable ? Text("ReadOnly")
                        : Text(locked ? "Locked" : entry.Read() ? "Defeated" : "Undefeated") + "\n" + Text(locked ? "UnlockHint" : "EditHint");
                    if (!summon && entry.Key == "downedBoss2") info += "\n" + Text("Shared");
                    if (!summon && entry.Key == "hardMode") info += "\n" + Text("Wall");
                    tooltip = entry.Name + "\n" + info;
                }
                DrawSlot(entry, slot, color, over, locked, flash == index && timer > 0);
            }
            y += step;
        }
        if (hovered >= 0 && hovered != hover) SoundEngine.PlaySound(SoundID.MenuTick with { Volume = .45f });
        hover = hovered;
        if (tooltip != null) Main.instance.MouseText(tooltip);
        return true;
    }

    private static void BulkClick(int group)
    {
        BossProgressLockSystem.Request(BossAction.Bulk, (int)group);
        SoundEngine.PlaySound(SoundID.MenuTick);
    }

    private static void DrawSlot(BossEntry entry, Rectangle slot, Color color, bool over, bool locked, bool clicked)
    {
        bool lit = summon || !entry.Editable || entry.Read();
        Color back = lit ? Color.Lerp(new Color(30, 38, 42), color, .28f) : new Color(46, 48, 56);
        Color edge = locked ? new Color(255, 204, 92) : lit ? color : new Color(124, 128, 142);
        Fill(slot, over ? Color.Lerp(back, Color.White, .16f) : back);
        Border(slot, clicked ? Color.White : edge, 2);
        Texture2D texture;
        int frames = 1;
        if (entry.Icon != null)
        {
            if (!Icons.TryGetValue(entry.Icon, out var asset))
                Icons[entry.Icon] = asset = ModContent.Request<Texture2D>(entry.Icon, AssetRequestMode.ImmediateLoad);
            texture = asset.Value;
        }
        else
        {
            int head = NPCID.Sets.BossHeadTextures[entry.PortraitType];
            if ((uint)head < TextureAssets.NpcHeadBoss.Length && TextureAssets.NpcHeadBoss[head]?.Value is { } portrait)
                texture = portrait;
            else
            {
                Main.instance.LoadNPC(entry.PortraitType);
                texture = TextureAssets.Npc[entry.PortraitType].Value;
                frames = Math.Max(1, Main.npcFrameCount[entry.PortraitType]);
            }
        }
        Rectangle frame = texture.Frame(1, frames);
        float size = (slot.Width - Px(14)) / (float)Math.Max(frame.Width, frame.Height);
        Main.spriteBatch.Draw(texture, slot.Center.ToVector2(), frame, lit || over ? Color.White : new Color(146, 150, 160),
            0, frame.Size() / 2f, size * (over ? 1.08f : 1f), SpriteEffects.None, 0f);
        if (!summon && entry.Editable)
            Fill(new(slot.X + 5, slot.Bottom - 7, slot.Width - 10, 3), lit ? color : Color.IndianRed);
        if (!locked) return;
        int x = slot.Right - 17, y = slot.Y + 6;
        Border(new(x + 2, y, 8, 9), edge, 2);
        Fill(new(x, y + 6, 12, 9), edge);
        Fill(new(x + 5, y + 9, 2, 4), back);
    }

    private static bool Button(Rectangle area, string text, Color color, bool clicked)
    {
        bool over = area.Contains(Pointer);
        Fill(area, color * (over ? .38f : .15f));
        Border(area, color * (over ? 1f : .55f), 1);
        Utils.DrawBorderString(Main.spriteBatch, text, area.Center.ToVector2(), color, scale * .88f, .5f, .5f);
        return over && clicked;
    }

    private static void Label(string text, int x, int y, Color color, float scale) =>
        Utils.DrawBorderString(Main.spriteBatch, text, new Vector2(x, y), color, BossPanel.scale * scale);
    private static void Fill(Rectangle area, Color color) => Main.spriteBatch.Draw(TextureAssets.MagicPixel.Value, area, color);
    private static void Border(Rectangle r, Color c, int t)
    {
        Fill(new(r.X, r.Y, r.Width, t), c);
        Fill(new(r.X, r.Bottom - t, r.Width, t), c);
        Fill(new(r.X, r.Y, t, r.Height), c);
        Fill(new(r.Right - t, r.Y, t, r.Height), c);
    }
}
