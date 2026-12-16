using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ModLoader;

namespace ArknightsMod.Common.VisualEffects;

[Autoload(Side = ModSide.Client)]
internal sealed class EffectAlphaMasks : ModSystem
{
    private static readonly Dictionary<Texture2D, Texture2D> Masks = new();

    // The RawImg loader preserves straight-alpha RGB. Convert imported masks only
    // where the caller uses AlphaBlend, including its zero-alpha glow convention.
    internal static Texture2D ForAlphaBlend(Texture2D source)
    {
        if (Masks.TryGetValue(source, out Texture2D mask)) return mask;

        Color[] pixels = new Color[source.Width * source.Height];
        source.GetData(pixels);
        if (!Array.Exists(pixels, p => p.R > p.A || p.G > p.A || p.B > p.A))
            return Masks[source] = source;

        for (int i = 0; i < pixels.Length; i++)
        {
            Color p = pixels[i];
            pixels[i] = Color.FromNonPremultiplied(p.R, p.G, p.B, p.A);
        }
        mask = new Texture2D(source.GraphicsDevice, source.Width, source.Height);
        mask.SetData(pixels);
        return Masks[source] = mask;
    }

    public override void Unload()
    {
        var owned = new List<Texture2D>();
        foreach (var (source, mask) in Masks)
            if (mask != source) owned.Add(mask);
        Masks.Clear();
        Main.QueueMainThreadAction(() => { foreach (Texture2D mask in owned) mask.Dispose(); });
    }
}
