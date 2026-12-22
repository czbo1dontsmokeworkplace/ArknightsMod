using System;
using System.Collections.Generic;
using ArknightsMod.Content.Items.Placeable.Infrastructure;
using ArknightsMod.Content.Players;
using ArknightsMod.Content.Tiles.Infrastructure;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.UI;

namespace ArknightsMod.Content.Systems;

// 隐形光源方块的全部绘制：手持时的像素描边 + 亮度数字，以及右键打开的详细面板。
public sealed class PixelLightSystem : ModSystem
{
    private const int ArtPixel = 2;          // 泰拉的一个美术像素 = 2×2 屏幕像素
    private const int Thickness = 4;         // 描边厚度（屏幕像素）
    private const int PanelWidth = 280, PanelHeight = 264;
    private const int TrackX = 56, TrackWidth = 170;
    private const int MaxConnected = 1000;

    private static readonly Color Outline = new(225, 40, 45);
    private static readonly Color[] Presets =
        [Color.White, new(255, 214, 156), new(156, 206, 255), new(255, 74, 74), new(107, 255, 123), new(82, 132, 255)];

    // 3×5 像素数字，每行 3 位，从上到下。
    private static readonly int[][] Digits = [
        [7, 5, 5, 5, 7], [2, 6, 2, 2, 7], [7, 1, 7, 4, 7], [7, 1, 7, 1, 7], [5, 5, 7, 1, 1],
        [7, 4, 7, 1, 7], [7, 4, 7, 5, 7], [7, 1, 1, 1, 1], [7, 5, 7, 5, 7], [7, 5, 7, 1, 7]
    ];

    private static Point16? editing;
    private static int dragging = -1;   // 0 = 亮度，1~3 = R/G/B
    private static Rectangle panelArea;

    // 鼠标是否在面板上、停在哪条滑条上（滚轮用），每帧由面板绘制更新。
    public static bool MouseOverPanel { get; private set; }
    public static int HoveredSlider { get; private set; } = -1;

    // 上次调好的亮度和颜色，新放下的方块沿用。
    public static int LastLevel { get; private set; } = PixelLightTile.DefaultLevel;
    public static short LastColor { get; private set; } = PixelLightTile.White;

    // 右键：打开这个方块的面板；再次右键同一个方块则关闭。
    public static void TogglePanel(int x, int y)
    {
        if (editing is { } p && p.X == x && p.Y == y) {
            ClosePanel();
            SoundEngine.PlaySound(SoundID.MenuClose);
            return;
        }
        editing = new Point16(x, y);
        dragging = -1;
        SoundEngine.PlaySound(SoundID.MenuOpen);
    }

    public static void ClosePanel()
    {
        editing = null;
        dragging = -1;
        MouseOverPanel = false;
        HoveredSlider = -1;
    }

    public override void OnWorldUnload()
    {
        ClosePanel();
        LastLevel = PixelLightTile.DefaultLevel;
        LastColor = PixelLightTile.White;
    }

    public static void Apply(int x, int y, int level, short color)
    {
        level = Math.Clamp(level, 0, PixelLightTile.MaxLevel);
        LastLevel = level;
        LastColor = color;
        if (level != PixelLightTile.GetLevel(x, y) || color != Main.tile[x, y].TileFrameY)
            PixelLightTile.SetData(x, y, level, color);
    }

    // 滚轮：notches 为正表示调大。channel 0 = 亮度，1~3 = R/G/B。
    public static void Nudge(int x, int y, int channel, int notches)
    {
        int level = PixelLightTile.GetLevel(x, y);
        short packed = Main.tile[x, y].TileFrameY;
        short color = packed;
        int next = level;
        if (channel == 0)
            next = level + notches;
        else {
            int shift = (3 - channel) * 5;
            int value = Math.Clamp((packed >> shift & 31) + notches, 0, 31);
            color = (short)(packed & ~(31 << shift) | value << shift);
        }
        if (Math.Clamp(next, 0, PixelLightTile.MaxLevel) == level && color == packed)
            return;
        Apply(x, y, next, color);
        SoundEngine.PlaySound(SoundID.MenuTick);
    }

    // 滚轮和按键作用的面板目标。
    public static bool TryGetEditing(out Point16 point)
    {
        point = editing ?? default;
        return editing != null;
    }

    // 把当前亮度和颜色刷到整片相连的光源方块上。
    private static void ApplyConnected(Point16 origin, int level, short color)
    {
        var visited = new HashSet<Point16> { origin };
        var queue = new Queue<Point16>();
        queue.Enqueue(origin);
        while (queue.Count > 0) {
            Point16 p = queue.Dequeue();
            Apply(p.X, p.Y, level, color);
            foreach (Point16 next in new[] { new Point16(p.X + 1, p.Y), new Point16(p.X - 1, p.Y),
                         new Point16(p.X, p.Y + 1), new Point16(p.X, p.Y - 1) })
                if (visited.Count < MaxConnected && PixelLightTile.IsAt(next.X, next.Y) && visited.Add(next))
                    queue.Enqueue(next);
        }
    }

    private static void Fill(SpriteBatch batch, int x, int y, int width, int height, Color color)
        => batch.Draw(TextureAssets.MagicPixel.Value, new Rectangle(x, y, width, height), new Rectangle(0, 0, 1, 1), color);

    // 物品图标用：一个四边都描边的方块。
    public static void DrawFrame(SpriteBatch batch, Vector2 position, int size, Color tint)
    {
        int x = (int)position.X, y = (int)position.Y;
        int t = Math.Max(2, size / 6);
        Color color = Outline.MultiplyRGBA(tint);
        Fill(batch, x, y, size, t, color);
        Fill(batch, x, y + size - t, size, t, color);
        Fill(batch, x, y + t, t, size - t * 2, color);
        Fill(batch, x + size - t, y + t, t, size - t * 2, color);
    }

    public override void PostDrawTiles()
    {
        if (Main.gameMenu || Main.LocalPlayer.HeldItem.type != ModContent.ItemType<PixelLightBlock>())
            return;

        var batch = Main.spriteBatch;
        batch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp,
            DepthStencilState.None, Main.Rasterizer, null, Main.GameViewMatrix.TransformationMatrix);

        Vector2 screen = new((int)Main.screenPosition.X, (int)Main.screenPosition.Y);
        int left = (int)(screen.X / 16f) - 1, top = (int)(screen.Y / 16f) - 1;
        int right = left + Main.screenWidth / 16 + 3, bottom = top + Main.screenHeight / 16 + 3;
        Point16 mouse = Main.MouseWorld.ToTileCoordinates16();
        for (int i = left; i <= right; i++)
        for (int j = top; j <= bottom; j++) {
            if (!PixelLightTile.IsAt(i, j))
                continue;
            int x = i * 16 - (int)screen.X, y = j * 16 - (int)screen.Y;
            if (i == mouse.X && j == mouse.Y)
                Fill(batch, x, y, 16, 16, Outline * 0.3f);
            DrawConnectedOutline(batch, i, j, x, y);
            if (editing is { } e && e.X == i && e.Y == j)
                DrawBorder(batch, new Rectangle(x - 2, y - 2, 20, 20), 2, Color.White);
            DrawNumber(batch, PixelLightTile.GetLevel(i, j), x + 8, y + 3);
        }
        batch.End();
    }

    // 只在没有相邻光源方块的那一侧描边；两侧相连但斜角缺口时补上内拐角，连成一整个轮廓。
    private static void DrawConnectedOutline(SpriteBatch batch, int i, int j, int x, int y)
    {
        bool up = PixelLightTile.IsAt(i, j - 1), down = PixelLightTile.IsAt(i, j + 1);
        bool left = PixelLightTile.IsAt(i - 1, j), right = PixelLightTile.IsAt(i + 1, j);
        const int t = Thickness, far = 16 - Thickness;
        if (!up) Fill(batch, x, y, 16, t, Outline);
        if (!down) Fill(batch, x, y + far, 16, t, Outline);
        if (!left) Fill(batch, x, y, t, 16, Outline);
        if (!right) Fill(batch, x + far, y, t, 16, Outline);
        if (up && left && !PixelLightTile.IsAt(i - 1, j - 1)) Fill(batch, x, y, t, t, Outline);
        if (up && right && !PixelLightTile.IsAt(i + 1, j - 1)) Fill(batch, x + far, y, t, t, Outline);
        if (down && left && !PixelLightTile.IsAt(i - 1, j + 1)) Fill(batch, x, y + far, t, t, Outline);
        if (down && right && !PixelLightTile.IsAt(i + 1, j + 1)) Fill(batch, x + far, y + far, t, t, Outline);
    }

    // 以 centerX 居中画像素数字，带一层深色投影保证压在描边上也能看清。
    private static void DrawNumber(SpriteBatch batch, int value, int centerX, int y)
    {
        string text = value.ToString();
        int width = text.Length * 3 * ArtPixel + (text.Length - 1) * ArtPixel;
        for (int pass = 0; pass < 2; pass++) {
            int x = centerX - width / 2 + (pass == 0 ? 1 : 0);
            int offsetY = y + (pass == 0 ? 1 : 0);
            Color color = pass == 0 ? Color.Black * 0.85f : Color.White;
            foreach (char c in text) {
                int[] rows = Digits[c - '0'];
                for (int row = 0; row < 5; row++)
                for (int column = 0; column < 3; column++)
                    if ((rows[row] & (4 >> column)) != 0)
                        Fill(batch, x + column * ArtPixel, offsetY + row * ArtPixel, ArtPixel, ArtPixel, color);
                x += 4 * ArtPixel;
            }
        }
    }

    public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers)
    {
        int index = layers.FindIndex(layer => layer.Name == "Vanilla: Mouse Text");
        if (index < 0)
            return;
        layers.Insert(index, new LegacyGameInterfaceLayer("ArknightsMod: Pixel Light Panel", () => {
            DrawPanel(Main.spriteBatch);
            return true;
        }, InterfaceScaleType.UI));
    }

    private static void DrawBorder(SpriteBatch batch, Rectangle area, int thickness, Color color)
    {
        Fill(batch, area.X, area.Y, area.Width, thickness, color);
        Fill(batch, area.X, area.Bottom - thickness, area.Width, thickness, color);
        Fill(batch, area.X, area.Y + thickness, thickness, area.Height - thickness * 2, color);
        Fill(batch, area.Right - thickness, area.Y + thickness, thickness, area.Height - thickness * 2, color);
    }

    // 面板贴在方块右侧，放不下就换到左侧，并限制在屏幕内。
    private static Rectangle PlacePanel(Point16 p)
    {
        Vector2 world = new(p.X * 16 + 8, p.Y * 16 + 8);
        Vector2 screen = Vector2.Transform(world - Main.screenPosition, Main.GameViewMatrix.ZoomMatrix) / Main.UIScale;
        int gap = (int)(24 * Main.GameViewMatrix.Zoom.X / Main.UIScale);
        int x = (int)screen.X + gap;
        if (x + PanelWidth > Main.screenWidth - 8)
            x = (int)screen.X - gap - PanelWidth;
        int y = (int)screen.Y - PanelHeight / 2;
        return new Rectangle(Math.Clamp(x, 8, Math.Max(8, Main.screenWidth - PanelWidth - 8)),
            Math.Clamp(y, 8, Math.Max(8, Main.screenHeight - PanelHeight - 8)), PanelWidth, PanelHeight);
    }

    // 指着方块但没开面板时，在鼠标旁提示可用操作。
    private static void DrawHint(SpriteBatch batch)
    {
        Player player = Main.LocalPlayer;
        if (player.dead || player.mouseInterface || Main.playerInventory
            || player.HeldItem.type != ModContent.ItemType<PixelLightBlock>())
            return;
        Vector2 world = Vector2.Transform(new Vector2(Main.mouseX, Main.mouseY) * Main.UIScale,
            Matrix.Invert(Main.GameViewMatrix.ZoomMatrix)) + Main.screenPosition;
        Point16 p = world.ToTileCoordinates16();
        if (PixelLightTile.IsAt(p.X, p.Y) && PixelLightPlayer.InReach(player, p.X, p.Y))
            Utils.DrawBorderString(batch, PixelLightBlock.Text("Hint").Value,
                new Vector2(Main.mouseX + 18, Main.mouseY + 22), Color.White, 0.75f);
    }

    private static void DrawPanel(SpriteBatch batch)
    {
        MouseOverPanel = false;
        HoveredSlider = -1;
        if (editing is not { } p) {
            DrawHint(batch);
            return;
        }
        Player player = Main.LocalPlayer;
        // Esc 会打开背包：这里当作"关闭面板"，不让背包弹出来。
        if (Main.playerInventory) {
            Main.playerInventory = false;
            ClosePanel();
            return;
        }
        // 方块没了、换了手上物品或走远了，面板自动关闭。
        if (!PixelLightTile.IsAt(p.X, p.Y) || player.dead
            || player.HeldItem.type != ModContent.ItemType<PixelLightBlock>()
            || Vector2.Distance(player.Center, new Vector2(p.X * 16 + 8, p.Y * 16 + 8)) > 480f) {
            ClosePanel();
            return;
        }

        // 拖动滑条时面板不跟着镜头挪，避免滑条从鼠标下跑掉。
        if (dragging < 0)
            panelArea = PlacePanel(p);
        Rectangle panel = panelArea;
        Point cursor = new(Main.mouseX, Main.mouseY);
        bool click = Main.mouseLeft && Main.mouseLeftRelease;
        if (!Main.mouseLeft)
            dragging = -1;
        MouseOverPanel = panel.Contains(cursor) || dragging >= 0;
        if (MouseOverPanel)
            player.mouseInterface = true;

        Fill(batch, panel.X, panel.Y, panel.Width, panel.Height, Outline);
        Fill(batch, panel.X + 4, panel.Y + 4, panel.Width - 8, panel.Height - 8, new Color(24, 20, 30) * 0.96f);

        int level = PixelLightTile.GetLevel(p.X, p.Y);
        short packed = Main.tile[p.X, p.Y].TileFrameY;
        int[] rgb = [packed >> 10 & 31, packed >> 5 & 31, packed & 31];
        int newLevel = level;

        Label(batch, PixelLightBlock.Text("PanelTitle").Value, panel.X + 14, panel.Y + 12);
        bool close = Button(batch, new Rectangle(panel.Right - 34, panel.Y + 10, 22, 22), "X", cursor, click);

        // 当前颜色预览和亮度读数。
        var preview = new Rectangle(panel.X + 14, panel.Y + 40, 44, 44);
        Fill(batch, preview.X, preview.Y, preview.Width, preview.Height,
            Color.Lerp(Color.Black, PixelLightTile.GetColor(p.X, p.Y), Math.Min(1f, level / 10f)));
        DrawBorder(batch, preview, 2, Outline);
        Utils.DrawBorderString(batch, $"{PixelLightBlock.Text("Brightness").Value} {level}",
            new Vector2(panel.X + 70, panel.Y + 42), Color.White, 1.1f);
        Label(batch, $"{level * 10}%", panel.X + 70, panel.Y + 66);

        if (Button(batch, new Rectangle(panel.X + 14, panel.Y + 94, 28, 22), "-", cursor, click))
            newLevel--;
        if (Button(batch, new Rectangle(panel.Right - 42, panel.Y + 94, 28, 22), "+", cursor, click))
            newLevel++;
        newLevel = Slider(batch, 0, panel.X + TrackX, panel.Y + 99, newLevel, PixelLightTile.MaxLevel, Color.Gold, cursor, click);
        Fill(batch, panel.X + TrackX + TrackWidth / 2 - 1, panel.Y + 113, 2, 5, Color.Gold);   // 10 级刻度

        for (int i = 0; i < Presets.Length; i++) {
            var swatch = new Rectangle(panel.X + 14 + i * 43, panel.Y + 124, 37, 22);
            int[] preset = [Presets[i].R * 31 / 255, Presets[i].G * 31 / 255, Presets[i].B * 31 / 255];
            bool selected = preset[0] == rgb[0] && preset[1] == rgb[1] && preset[2] == rgb[2];
            Fill(batch, swatch.X, swatch.Y, swatch.Width, swatch.Height, Presets[i]);
            DrawBorder(batch, swatch, 2, selected ? Color.White : swatch.Contains(cursor) ? Outline : Color.Black);
            if (click && swatch.Contains(cursor)) {
                rgb = preset;
                SoundEngine.PlaySound(SoundID.MenuTick);
            }
        }

        Color[] channelColors = [new(230, 70, 70), new(70, 210, 90), new(80, 130, 240)];
        for (int c = 0; c < 3; c++) {
            int y = panel.Y + 158 + c * 22;
            Label(batch, "RGB"[c] + " " + rgb[c], panel.X + 14, y - 3);
            rgb[c] = Slider(batch, c + 1, panel.X + TrackX, y, rgb[c], 31, channelColors[c], cursor, click);
        }

        bool applyAll = Button(batch, new Rectangle(panel.X + 14, panel.Y + 228, PanelWidth - 28, 24),
            PixelLightBlock.Text("ApplyConnected").Value, cursor, click);

        short newColor = PixelLightTile.Pack(rgb[0], rgb[1], rgb[2]);
        newLevel = Math.Clamp(newLevel, 0, PixelLightTile.MaxLevel);
        if (applyAll)
            ApplyConnected(p, newLevel, newColor);
        else if (newLevel != level || newColor != packed)
            Apply(p.X, p.Y, newLevel, newColor);
        if (close) {
            ClosePanel();
            SoundEngine.PlaySound(SoundID.MenuClose);
        }
        if (click && panel.Contains(cursor))
            Main.mouseLeftRelease = false;
    }

    private static void Label(SpriteBatch batch, string text, int x, int y)
        => Utils.DrawBorderString(batch, text, new Vector2(x, y), Color.White, 0.85f);

    private static bool Button(SpriteBatch batch, Rectangle area, string text, Point cursor, bool click)
    {
        bool hover = area.Contains(cursor);
        Fill(batch, area.X, area.Y, area.Width, area.Height, hover ? Outline : new Color(75, 60, 80));
        Utils.DrawBorderString(batch, text, new Vector2(area.Center.X, area.Y + 3), Color.White, 0.85f, 0.5f);
        if (!hover || !click)
            return false;
        SoundEngine.PlaySound(SoundID.MenuTick);
        return true;
    }

    private static int Slider(SpriteBatch batch, int id, int x, int y, int value, int max, Color color, Point cursor, bool click)
    {
        var hit = new Rectangle(x - 6, y - 4, TrackWidth + 12, 20);
        if (hit.Contains(cursor))
            HoveredSlider = id;
        if (click && hit.Contains(cursor))
            dragging = id;
        if (dragging == id)
            value = (int)MathF.Round(Math.Clamp((cursor.X - x) / (float)TrackWidth, 0f, 1f) * max);
        int filled = TrackWidth * Math.Clamp(value, 0, max) / max;
        Fill(batch, x, y + 3, TrackWidth, 6, new Color(60, 56, 70));
        Fill(batch, x, y + 3, filled, 6, color);
        Fill(batch, x + filled - 3, y - 1, 6, 14, hit.Contains(cursor) || dragging == id ? Color.Yellow : Color.White);
        return value;
    }
}
