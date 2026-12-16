using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;

namespace ArknightsMod.Content.Astrology;

internal sealed partial class AstesiaChart
{
    private static string NodeLabel(int n) => "Nodes." + (StarPath)(n / StarProgress.PathSize) + (n % StarProgress.PathSize);
    private static string Caption(int n) => Text(NodeLabel(n) + ".Name");

    private static void DrawInfo(SpriteBatch b, Rectangle panel, StarProgress p, int hover)
    {
        Vector2 origin = new(panel.X + 678, panel.Y + 56);
        void Line(string text, float y, Color color, float scale = .78f)
        {
            float width = FontAssets.MouseText.Value.MeasureString(text).X;
            Utils.DrawBorderString(b, text, origin + new Vector2(0, y), color * opacity, Math.Min(scale, 376 / Math.Max(width, 1)));
        }
        void Paragraph(string text, int y, int lines)
        {
            const float scale = .76f;
            for (int i = 0; text.Length > 0 && i < lines; i++)
            {
                int take = text.Length;
                if (i < lines - 1 && FontAssets.MouseText.Value.MeasureString(text).X * scale > 366)
                {
                    int lo = 1, hi = text.Length;
                    while (hi - lo > 1)
                    {
                        int mid = (lo + hi) / 2;
                        if (FontAssets.MouseText.Value.MeasureString(text[..mid]).X * scale > 366) hi = mid;
                        else lo = mid;
                    }
                    int space = text.LastIndexOf(' ', lo);
                    take = text[0] < 128 && space > lo / 2 ? space : lo;
                    if (take < text.Length && "，。！？、".Contains(text[take])) take++;
                }
                Line(text[..take].TrimEnd(), y + i * 27, Pale, scale);
                text = text[take..].TrimStart();
            }
        }

        Line(Text("Title"), 0, Lit, 1.12f);
        Line(Text("Status", p.Points, p.Spent, p.Budget, StarProgress.MaxBudget), 45, Color.White, .83f);
        if (hover < 0)
        {
            Line(Text("Hub"), 118, Lit, .96f);
            Paragraph(Text("Hint"), 167, 4);
            Paragraph(Text("Budget"), 300, 5);
        }
        else
        {
            int path = hover / StarProgress.PathSize, slot = hover % StarProgress.PathSize;
            string kind = slot == StarProgress.Capstone ? "Crown" : StarProgress.Tip(slot) ? "Tip" : slot <= 2 ? "Spine" : "Base";
            Line(Text("Path." + (StarPath)path) + "   /   " + Text(kind), 111, Hues[path]);
            Line(Caption(hover), 154, Color.White, 1.04f);
            Paragraph(Text(NodeLabel(hover) + ".Description"), 207, 5);

            int parent = StarProgress.Parent(hover);
            if (p.Has(hover))
            {
                Line(Text("Unlocked"), 366, Lit);
                Line(Text(p.CanRefund(hover) ? "Refund" : "Dependent"), 405, Pale);
            }
            else
            {
                Line(Text(p.Points == 0 ? "Insufficient" : "Cost"), 366, p.CanBuy(hover) ? Lit : Pale);
                if (parent >= 0 && !p.Has(parent)) Line(Text("Needs", Caption(parent)), 405, Pale);
                if (slot == StarProgress.Capstone && p.Tips(path) < 2)
                    Line(Text("NeedsTips", p.Tips(path)), 438, Pale);
            }
        }
        Line(Text("Controls"), 506, Color.White, .73f);
    }
}
