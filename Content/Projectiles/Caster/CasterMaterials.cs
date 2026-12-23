using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.Caster;

internal sealed class CasterMaterials : ModSystem
{
    private static readonly Dictionary<string,Texture2D> Art = new();
    internal static Texture2D Get(string path)
    {
        if (Art.TryGetValue(path, out Texture2D result)) return result;
        var source = ModContent.Request<Texture2D>(path, AssetRequestMode.ImmediateLoad).Value;
        // Unity packs the falloff in alpha. XNA AlphaBlend expects premultiplied RGB,
        // especially for an additive tint (A=0). Never rewrite a shared source texture.
        var pixels = new Color[source.Width * source.Height];
        source.GetData(pixels);
        bool straight = Array.Exists(pixels, c => c.A > 0 && Math.Max(c.R, Math.Max(c.G,c.B)) > c.A + 3);
        if (!straight) return Art[path] = source;
        for (int i = 0; i < pixels.Length; i++)
        {
            Color c = pixels[i];
            pixels[i] = Color.FromNonPremultiplied(c.R,c.G,c.B,c.A);
        }
        result = new Texture2D(source.GraphicsDevice, source.Width, source.Height);
        result.SetData(pixels);
        Converted.Add(result);
        return Art[path] = result;
    }

    private static readonly List<Texture2D> Converted = new();
    public override void Unload()
    {
        var owned = Converted.ToArray();
        Art.Clear();
        Converted.Clear();
        Main.QueueMainThreadAction(() => { foreach (var texture in owned) texture.Dispose(); });
    }
}
