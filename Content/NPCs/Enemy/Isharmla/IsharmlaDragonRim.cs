using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;

namespace ArknightsMod.Content.NPCs.Enemy.Isharmla;

// World-space outline of the original alpha silhouette. All parts are outlined
// underneath the complete worm so overlaps don't become bright seams.
internal static class IsharmlaDragonRim
{
    internal const int Pad = 3;
    private static readonly Color IceBlue = new(130, 226, 253);
    private static readonly Dictionary<Texture2D, Texture2D> Masks = new();

    internal static Color Tint(IsharmlaDragon head, int order, float opacity)
    {
        float visibility = opacity * IsharmlaRules.Smooth((opacity - .20f) / .55f);
        if (visibility <= .001f) return Color.Transparent;
        float energy = 0;
        int t = head.LocalTimer;
        if (head.Dying == 0 && head.Boss is { Transition: 0 })
        {
            energy = .82f * Math.Clamp(head.Charge, 0f, 1f);
            if (head.PassPattern)
                energy = Math.Max(energy, IsharmlaRules.Envelope(head.PassBeat,
                    IsharmlaDragon.PassLock - 4, IsharmlaDragon.PassRelease + 9, 16));
            if (head.FinalBreathControlsFacing && t >= IsharmlaDragon.FinalBreathStart)
                energy = Math.Max(energy, .90f * IsharmlaRules.Envelope(t,
                    IsharmlaDragon.FinalBreathStart - 10, IsharmlaDragon.FinalBreathEnd, 15));
            if (head.FanBurstFacing)
                energy = Math.Max(energy, IsharmlaRules.Envelope(t,
                    IsharmlaDragon.FanBurstLock - 5, IsharmlaDragon.FanBurstRecovery, 22));
            if (order >= 0) energy = Math.Max(energy, head.SegmentCharge(order) * .87f);
        }
        // A shallow head-to-tail wave controls opacity only; the contour never grows or changes hue.
        float wave = .67f + .33f * MathF.Cos(t * .14f - (order + 1) * .39f);
        return IceBlue * (visibility * (.35f + energy * (.26f + wave * .38f)));
    }

    internal static Texture2D Mask(Texture2D source)
    {
        if (Masks.TryGetValue(source, out Texture2D cached)) return cached;
        int sw = source.Width, sh = source.Height;
        int w = sw + Pad * 2, h = sh + Pad * 2;
        Color[] data = new Color[sw * sh];
        source.GetData(data);
        var alpha = new byte[w * h];
        for (int y = 0; y < sh; y++)
            for (int x = 0; x < sw; x++) alpha[(y + Pad) * w + x + Pad] = data[y * sw + x].A;

        // Flood-fill from the outside, excluding closed eye/scales/texture holes.
        var outside = new bool[w * h];
        var ticket = new int[w * h];
        int read = 0, write = 0;
        void Visit(int p)
        {
            if (outside[p] || alpha[p] >= 118) return;
            outside[p] = true;
            ticket[write++] = p;
        }
        Visit(0);
        while (read < write)
        {
            int p = ticket[read++], x = p % w;
            if (x > 0) Visit(p - 1);
            if (x < w - 1) Visit(p + 1);
            if (p >= w) Visit(p - w);
            if (p < (h - 1) * w) Visit(p + w);
        }

        var pixels = new Color[w * h];
        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
        {
            int p = y * w + x;
            if (!outside[p]) continue;
            int dilation = 0;
            for (int dy = -2; dy <= 2; dy++)
            for (int dx = -2; dx <= 2; dx++)
            {
                int r = dx * dx + dy * dy;
                if (r > 5 || (uint)(x + dx) >= w || (uint)(y + dy) >= h) continue;
                int sample = alpha[(y + dy) * w + x + dx];
                if (r >= 4) sample = sample * 77 / 100;
                if (sample > dilation) dilation = sample;
            }
            byte edge = (byte)Math.Max(0, dilation - alpha[p]);
            pixels[p] = new Color(edge, edge, edge, edge); // premultiplied white mask, tinted by the caller
        }
        var mask = new Texture2D(source.GraphicsDevice, w, h);
        mask.SetData(pixels);
        Masks.Add(source, mask);
        return mask;
    }

    internal static void Unload()
    {
        foreach (var mask in Masks.Values) mask.Dispose();
        Masks.Clear();
    }
}
