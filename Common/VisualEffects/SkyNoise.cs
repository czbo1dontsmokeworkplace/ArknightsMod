using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ArknightsMod.Common.VisualEffects;

public static class SkyNoise
{
    // Periodic, independent octaves in RGBA. Linear wrapping makes the wind continuous.
    public static Texture2D Create(GraphicsDevice device)
    {
        const int size = 256;
        var pixels = new Color[size * size];
        var random = new Random(7951);
        float[] field = new float[pixels.Length];
        for (int i = 0; i < field.Length; i++) field[i] = (float)random.NextDouble();
        float Sample(int x, int y, int cells)
        {
            float u = x * cells / (float)size, v = y * cells / (float)size;
            int a = (int)u, b = (int)v;
            int c = (a + 1) % cells, d = (b + 1) % cells;
            float h = MathHelper.SmoothStep(0, 1, u - a);
            float top = MathHelper.Lerp(field[b * size + a], field[b * size + c], h);
            float bottom = MathHelper.Lerp(field[d * size + a], field[d * size + c], h);
            return MathHelper.SmoothStep(top, bottom, v - b);
        }
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                pixels[y * size + x] = new Color(Sample(x,y,8), Sample(x,y,23), Sample(x,y,61), field[y * size + x]);
        var texture = new Texture2D(device, size, size);
        texture.SetData(pixels);
        return texture;
    }
}
