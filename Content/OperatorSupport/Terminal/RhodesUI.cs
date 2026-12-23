using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.GameContent;

namespace ArknightsMod.Content.OperatorSupport;

// All measurements are in logical UI pixels, after each window's fit-to-screen transform.
internal static class RhodesUI
{
    internal static readonly Color Back = new(16, 24, 27, 250);
    internal static readonly Color Well = new(9, 15, 18);
    internal static readonly Color Face = new(31, 47, 53);
    internal static readonly Color Line = new(64, 102, 110);
    internal static readonly Color Hover = new(45, 80, 91);
    internal static readonly Color Active = new(38, 82, 94);
    internal static readonly Color Cyan = new(107, 235, 245);
    internal static readonly Color Soft = new(167, 193, 199);
    internal static readonly Color Indigo = new(47, 53, 116);
    internal static readonly Color Red = new(124, 50, 55);

    private static void Rect(Rectangle r, Color color)
    {
        if (r.Width > 0 && r.Height > 0) Main.spriteBatch.Draw(TextureAssets.MagicPixel.Value, r, color);
    }

    private static void Cut(Rectangle r, int step, Color color)
    {
        if (step < 1 || Math.Min(r.Width, r.Height) <= step * 4) { Rect(r, color); return; }
        Rect(new(r.X, r.Y + 2 * step, r.Width, r.Height - 4 * step), color);
        for (int i = 0; i < 2; i++)
        {
            int pad = (2 - i) * step;
            Rect(new(r.X + pad, r.Top + i * step, r.Width - pad * 2, step), color);
            Rect(new(r.X + pad, r.Bottom - (i + 1) * step, r.Width - pad * 2, step), color);
        }
    }

    internal static void Surface(Rectangle r, Color fill, Color outline)
    {
        int step = Math.Clamp(r.Height / 13, 1, 3);
        Cut(r, step, outline);
        r.Inflate(-1, -1);
        Cut(r, step, fill);
    }

    internal static void Frame(Rectangle bounds, Rectangle close, bool hover)
    {
        int u = Math.Max(1, (int)Math.Round(close.Width / 16f));
        Surface(bounds, Back, Line);
        for (int corner = 0; corner < 4; corner++)
        {
            bool left = (corner & 1) == 0, top = (corner & 2) == 0;
            int h = Math.Min(close.Height / 2, 12);
            int w = close.Width * 2 / 3;
            Rect(new(left ? bounds.Left + 5 : bounds.Right - 5 - w,
                top ? bounds.Top + 5 : bounds.Bottom - 5 - u, w, u), Cyan);
            Rect(new(left ? bounds.Left + 5 : bounds.Right - 5 - u,
                top ? bounds.Top + 5 : bounds.Bottom - 5 - h, u, h), Cyan);
        }
        int margin = Math.Max(4, close.Width / 3);
        Surface(new(bounds.X + margin, close.Y - 2, close.Right - bounds.Left - margin + 2, close.Height + 4), Face, Line);
        Surface(close, hover ? new Color(183, 65, 69) : Red, new Color(210, 108, 111));
        int radius = Math.Max(2, close.Width / 6);
        for (int i = -radius; i <= radius; i++)
        {
            Rect(new(close.Center.X + i - u / 2, close.Center.Y + i - u / 2, u + 1, u + 1), Color.White);
            Rect(new(close.Center.X + i - u / 2, close.Center.Y - i - u / 2, u + 1, u + 1), Color.White);
        }
    }

    internal static void Button(Rectangle r, bool over, bool current = false, bool enabled = true)
    {
        Surface(r, !enabled ? Well : over ? Hover : current ? Active : Face,
            enabled && (current || over) ? Cyan : Line);
        if (current) Rect(new(r.X + 5, r.Bottom - 3, r.Width - 10, 2), Cyan);
    }

    internal static void Slot(Rectangle r, bool bright, bool hover)
    {
        Color fill = bright ? Indigo : new Color(29, 38, 54);
        if (hover) Surface(r, bright ? new Color(62, 76, 146) : Hover, Cyan);
        else Cut(r, Math.Clamp(r.Height / 18, 1, 3), fill);
    }
}
