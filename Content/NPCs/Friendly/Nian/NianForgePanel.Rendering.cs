using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ModLoader;

namespace ArknightsMod.Content.NPCs.Friendly;

internal sealed partial class NianForgePanel
{
    private readonly struct View
    {
        private const string Art = "ArknightsMod/Common/UI/BattleRecord/Images/";
        private readonly float scale;
        private readonly Vector2 origin;
        private static Texture2D Pixel => TextureAssets.MagicPixel.Value;
        private static SpriteBatch Batch => Main.spriteBatch;

        internal View(int w, int h)
        {
            scale = Math.Min(1f, Math.Min((w - 20f) / 660, (h - 20f) / 446));
            origin = new Vector2((int)((w - 660 * scale) / 2), (int)((h - 446 * scale) / 2));
        }

        private Vector2 At(float x, float y) => origin + new Vector2(x, y) * scale;
        internal Rectangle Box(int x, int y, int w, int h) => new((int)(origin.X + x * scale), (int)(origin.Y + y * scale),
            Math.Max(1, (int)(w * scale)), Math.Max(1, (int)(h * scale)));
        private void Fill(int x, int y, int w, int h, Color tint) => Batch.Draw(Pixel, Box(x, y, w, h), tint);
        private void ArtBox(string name, int x, int y, int w, int h, Color tint) =>
            Batch.Draw(ModContent.Request<Texture2D>(Art + name).Value, Box(x, y, w, h), tint);

        // SpriteBatch multiplies the source size by the scale. Measure each stroke in UI
        // pixels, independent of the dimensions of Terraria's MagicPixel texture.
        private void Line(Vector2 a, Vector2 b, Color tint, float weight = 1f) =>
            Batch.Draw(Pixel, a, new Rectangle(0, 0, 1, 1), tint, (b - a).ToRotation(), new Vector2(0, .5f),
                new Vector2(Vector2.Distance(a, b), Math.Max(1f, weight * scale)), SpriteEffects.None, 0f);

        internal void Frame()
        {
            Fill(-4, -4, 668, 454, new Color(9, 4, 11, 204));
            Fill(0, 0, 660, 446, new Color(149, 44, 53));
            Fill(2, 2, 656, 442, new Color(22, 10, 17));
            ArtBox("Panel", 3, 3, 654, 440, new Color(60, 30, 42));
            ArtBox("Panel", 4, 4, 652, 57, new Color(171, 26, 33));
            Fill(4, 60, 652, 2, Flame);
            Fill(4, 60, 175, 2, Gold);
            Fill(20, 15, 4, 34, Gold);
            Label(NianForge.Say("Terminal"), 34, 17, 265, 1.1f, Ivory);
            Label("RHODES ISLAND   /   FORGE  09", 320, 22, 233, .73f, Gold);
            for (int i = 0; i < 4; i++) Line(At(557 + i * 8, 43), At(567 + i * 8, 19), Flame * (.4f + i * .18f), 3);
            ArtBox("WeaponSlot", 21, 78, 200, 192, new Color(65, 22, 34));
            Fill(21, 279, 617, 92, new Color(24, 11, 19));
            Fill(21, 279, 3, 92, Flame);
            Fill(20, 436, 620, 1, new Color(130, 48, 49));
            for (int i = 0; i < 4; i++)
            {
                int x = i % 2 == 0 ? 0 : 659, y = i < 2 ? 0 : 445;
                Line(At(x, y), At(x + (x == 0 ? 24 : -24), y), Gold, 2);
                Line(At(x, y), At(x, y + (y == 0 ? 15 : -15)), Gold, 2);
            }
        }

        internal void Weapon(Item item, ForgeKind kind)
        {
            Vector2 center = At(121, 146);
            float t = Main.GlobalTimeWrappedHourly;
            NianKiln.Fire(center, new Vector2(160, 139) * scale, ForgeKind.RedFurnace,
                .54f, true, t * .12f).Draw(Batch);
            if (item.IsAir) return;
            Main.instance.LoadItem(item.type);
            var texture = TextureAssets.Item[item.type].Value;
            Rectangle src = Main.itemAnimations[item.type]?.GetFrame(texture) ?? texture.Bounds;
            float fit = 68f * scale / Math.Max(1, Math.Max(src.Width, src.Height));
            Batch.Draw(texture, center, src, Color.White, 0, src.Size() / 2, fit, SpriteEffects.None, 0);
            float age = (t - struckAt) * 2f;
            if (struck == kind && struck != ForgeKind.None && age >= 0 && age < 1)
                NianKiln.Fire(center, new Vector2((30 + 120 * age) * scale), kind, 1f - age, true).Draw(Batch);
        }

        internal bool Tile(int x, int y, ForgeKind kind, bool installed, bool selected, bool available, Point mouse, bool click)
        {
            bool hover = Box(x, y, 130, 60).Contains(mouse);
            Color accent = installed ? Gold : selected || hover ? Flame : available ? new Color(157, 53, 54) : new Color(83, 49, 57);
            Fill(x, y, 130, 60, accent);
            ArtBox("WeaponSlot", x + 1, y + 1, 128, 58, selected ? new Color(202, 36, 42)
                : hover ? new Color(126, 42, 53) : available ? new Color(89, 34, 46) : new Color(49, 34, 44));
            if (selected || installed) Fill(x, y, 4, 60, accent);
            Color ink = installed || selected ? Gold : available ? Ivory : new Color(153, 121, 129);
            NianKiln.Seal(At(x + 24, y + 31), kind, Math.Max(1, (int)MathF.Round(3 * scale)), ink);
            Label("0" + (int)kind, x + 45, y + 6, 70, .62f, installed ? Gold : Muted);
            Label(NianForge.Say(kind + "Name"), x + 44, y + 25, 81, .9f, ink);
            if (installed) Fill(x + 111, y + 10, 10, 4, Gold);
            return hover && click && available && !installed;
        }

        internal bool Button(int x, int y, int w, int h, string text, bool enabled, Point mouse, bool click, bool primary = false)
        {
            bool hover = enabled && Box(x, y, w, h).Contains(mouse);
            Fill(x, y, w, h, hover ? Gold : enabled ? Flame : new Color(83, 53, 60));
            Fill(x + 1, y + 1, w - 2, h - 2, hover ? new Color(198, 48, 37) :
                enabled && primary ? new Color(163, 22, 32) : new Color(46, 23, 33));
            Label(text, x + 5, y + (h - 21) / 2, w - 10, .9f, enabled ? Ivory : Muted, true);
            return hover && click;
        }

        internal void Label(string text, int x, int y, int width, float size, Color color, bool center = false)
        {
            size = Math.Min(size, width / Math.Max(1f, FontAssets.MouseText.Value.MeasureString(text).X));
            Utils.DrawBorderString(Batch, text, At(x + (center ? width * .5f : 0), y), color, size * scale, center ? .5f : 0);
        }

        internal void Wrap(string text, int x, int y, int width, Color color)
        {
            const float size = .81f;
            int split = text.Length;
            if (FontAssets.MouseText.Value.MeasureString(text).X * size > width)
            {
                split = text.Length / 2;
                int space = text.LastIndexOf(' ', split);
                if (space > split * .7f) split = space;
            }
            Label(text[..split], x, y, width, size, color);
            if (split < text.Length) Label(text[split..].TrimStart(), x, y + 22, width, size, color);
        }
    }
}
