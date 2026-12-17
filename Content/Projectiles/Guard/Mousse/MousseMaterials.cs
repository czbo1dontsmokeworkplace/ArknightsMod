using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using ArknightsMod.Common.Particle.T;
using ArknightsMod.Content.Projectiles.Guard.Astesia;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.Guard.Mousse;

// The painted masks are kept neutral at draw time, then tinted by the weapon.
internal sealed class MousseMaterials : ModSystem
{
    internal const string Root = "ArknightsMod/Content/Projectiles/Guard/Mousse/Assets/";
    private static readonly Dictionary<string, Texture2D> Masks = new();
    private static readonly Dictionary<string, Texture2D> StraightMasks = new();
    private const int OrbSize = 64;
    internal static readonly Rectangle GlowRect = new(1, 1, OrbSize, OrbSize);
    internal static readonly Rectangle CoreRect = new(OrbSize + 3, 1, OrbSize, OrbSize);
    internal static Texture2D DustAtlas => Get("GlowOrb");
    internal static Rectangle ColumnBounds { get; private set; }

    // The premultiplied pixels are still on the CPU after SetData. Build the second
    // blend format and trim rectangle here, without reading the texture back on first use.
    private static void CacheStraight(string name, Color[] pixels, int width, int height)
    {
        bool column = name == "MousseEnergyColumn";
        int left = width, top = height, right = -1, bottom = -1;
        for (int y = 0, i = 0; y < height; y++)
        for (int x = 0; x < width; x++, i++)
        {
            Color c = pixels[i];
            if (column && c.R > 4)
            {
                left = Math.Min(left, x);
                right = Math.Max(right, x);
                top = Math.Min(top, y);
                bottom = y;
            }
            byte gray = c.A == 0 ? (byte)0 : (byte)Math.Min(255, c.R * 255 / c.A);
            pixels[i] = new Color(gray, gray, gray, c.A);
        }
        if (column)
            ColumnBounds = right < left ? new Rectangle(0, 0, width, height)
                : new Rectangle(left, top, right - left + 1, bottom - top + 1);
        Texture2D result = new(Main.instance.GraphicsDevice, width, height);
        result.SetData(pixels);
        StraightMasks.Add(name, result);
    }

    internal static Texture2D GetStraight(string name)
    {
        if (StraightMasks.TryGetValue(name, out Texture2D cached)) return cached;
        Get(name);
        return StraightMasks[name];
    }

    public override void PostSetupContent()
    {
        if (Main.dedServ) return;
        // Compile the client-only first-swing paths during loading, before the first multi-target strike.
        const BindingFlags flags = BindingFlags.DeclaredOnly | BindingFlags.Public | BindingFlags.NonPublic |
            BindingFlags.Instance | BindingFlags.Static;
        foreach (var type in new[] { typeof(MousseVisuals), typeof(AstraImpactSparkles), typeof(T_Squash_Particle) })
            foreach (var method in type.GetMethods(flags))
                if (!method.IsGenericMethod && !method.IsAbstract)
                    RuntimeHelpers.PrepareMethod(method.MethodHandle);

        Main.QueueMainThreadAction(() => {
            foreach (string name in new[] { "MousseEnergyColumn", "MousseCrescent", "MousseLightSplinter", "GlowOrb" })
                Get(name);
        });
    }

    internal static Texture2D Get(string name)
    {
        if (Masks.TryGetValue(name, out Texture2D cached)) return cached;
        if (name == "GlowOrb")
        {
            // Each particle draws glow, glow, core. One atlas preserves draw order and avoids
            // two texture switches per particle. Replicate the border for linear filtering.
            const int stride = OrbSize + 2, width = stride * 2;
            Color[] data = new Color[OrbSize * OrbSize];
            Color[] atlas = new Color[width * stride];
            for (int y = 0; y < stride; y++)
            for (int x = 0; x < stride; x++)
            {
                int sx = Math.Clamp(x - 1, 0, OrbSize - 1), sy = Math.Clamp(y - 1, 0, OrbSize - 1);
                Vector2 uv = (new Vector2(sx, sy) + new Vector2(.5f - OrbSize * .5f)) / (OrbSize * .5f);
                float radius = uv.Length();
                float glow = MathF.Pow(Math.Max(0f, 1f - radius * radius), 3f);
                float core = MathHelper.Clamp((1f - radius) * 12f, 0, 1);
                data[sy * OrbSize + sx] = atlas[y * width + x] = Color.White * glow;
                atlas[y * width + x + stride] = Color.White * core;
            }
            Texture2D orbs = new(Main.instance.GraphicsDevice, width, stride);
            orbs.SetData(atlas);
            CacheStraight(name, data, OrbSize, OrbSize);
            Masks.Add(name, orbs);
            return orbs;
        }
        Texture2D original = ModContent.Request<Texture2D>(Root + name).Value;
        Color[] pixels = new Color[original.Width * original.Height];
        original.GetData(pixels);
        // Verified against this installation: ImageIO.ToRaw/RawImgReader preserve straight RGB;
        // ReLogic PngReader premultiplies. Normalize BOTH paths before AlphaBlend dust draws.
        bool straight = ModLoader.GetMod("ArknightsMod").FileExists(
            "Content/Projectiles/Guard/Mousse/Assets/" + name + ".rawimg");
        for (int i = 0; i < pixels.Length; i++)
        {
            Color c = pixels[i];
            byte luminance = (byte)((c.R * 54 + c.G * 183 + c.B * 19) / 256);
            if (straight) luminance = (byte)(luminance * c.A / 255);
            pixels[i] = new Color(luminance, luminance, luminance, c.A);
        }
        Texture2D neutral = new(Main.instance.GraphicsDevice, original.Width, original.Height);
        neutral.SetData(pixels);
        if (name is "MousseEnergyColumn" or "MousseCrescent")
            CacheStraight(name, pixels, original.Width, original.Height);
        Masks.Add(name, neutral);
        return neutral;
    }

    public override void Unload()
    {
        Texture2D[] old = new Texture2D[Masks.Count];
        Masks.Values.CopyTo(old, 0);
        Masks.Clear();
        Texture2D[] oldStraight = new Texture2D[StraightMasks.Count];
        StraightMasks.Values.CopyTo(oldStraight, 0);
        StraightMasks.Clear();
        ColumnBounds = default;
        if (!Main.dedServ)
            Main.QueueMainThreadAction(() =>
            {
                foreach (Texture2D texture in old) texture.Dispose();
                foreach (Texture2D texture in oldStraight) texture.Dispose();
            });
    }
}
