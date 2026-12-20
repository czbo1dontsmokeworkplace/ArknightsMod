using System;
using ArknightsMod.Content.Items.Weapons.BlastCasters;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;

namespace ArknightsMod.Content.Projectiles.BlastCasters;

// One shared flipbook. Advect a turbulent temperature field through an expanding
// plume, then map its heat to each weapon's palette. No batch state changes.
internal static class JetFire
{
    private const int Cell = 80, Frames = 20, Columns = 5, Rows = Frames / Columns;
    private static Texture2D atlas;

    private static float Hash(int x, int y)
    {
        uint n = unchecked((uint)x * 0x9e3779b9u + (uint)y * 0x85ebca6bu);
        n = unchecked((n ^ (n >> 16)) * 0x7feb352du);
        return (n ^ (n >> 15)) / (float)uint.MaxValue;
    }

    private static float Smooth(float v)
    {
        v = Math.Clamp(v, 0f, 1f);
        return v * v * (3 - 2 * v);
    }

    private static float Noise(float x, float y)
    {
        int i = (int)MathF.Floor(x), j = (int)MathF.Floor(y);
        float a = Smooth(x - i), b = Smooth(y - j);
        return MathHelper.Lerp(MathHelper.Lerp(Hash(i, j), Hash(i + 1, j), a),
            MathHelper.Lerp(Hash(i, j + 1), Hash(i + 1, j + 1), a), b) - .5f;
    }

    private static float Heat(float x, float y, float t)
    {
        float drift = x - 2.5f * t;
        float curl = Noise(2.8f * drift, 3.1f * y + t);
        float u = drift + .24f * Noise(4 * y, drift * 3), v = y + curl * .38f;
        float turbulence = .55f * Noise(u * 4, v * 6) + .32f * Noise(u * 8, v * 13)
            + .17f * Noise(u * 15, v * 24) + .09f * Noise(u * 29, v * 41);
        float radial = MathF.Abs(v) * (1.32f + .38f * x);
        float heat = 1f - radial - .82f * x * x + turbulence - .24f * t;
        float edge = Smooth((1 - MathF.Abs(x)) * 5) * Smooth((1 - MathF.Abs(y)) * 5);
        return Smooth(heat * 1.12f) * edge;
    }

    internal static void Build()
    {
        if (atlas != null || Main.dedServ) return;
        const int width = Columns * Cell, height = Rows * Cell;
        var pixels = new Color[width * height * 3];
        Color[] rim = [new(48, 138, 5), new(205, 34, 3), new(0, 83, 168)];
        Color[] body = [new(171, 246, 27), new(255, 139, 12), new(16, 242, 214)];
        Color[] hot = [new(255, 255, 173), new(255, 248, 157), new(201, 255, 252)];
        for (int frame = 0; frame < Frames; frame++)
        for (int y = 0; y < Cell; y++)
        for (int x = 0; x < Cell; x++)
        {
            float h = Heat(2f * x / (Cell - 1) - 1f, 2f * y / (Cell - 1) - 1f, frame / (Frames - 1f));
            if (h <= 0) continue;
            int at = (frame / Columns * Cell + y) * width + frame % Columns * Cell + x;
            for (int k = 0; k < 3; k++)
            {
                Color flame = Color.Lerp(Color.Lerp(rim[k], body[k], Smooth((h - .18f) * 2f)),
                    hot[k], Smooth((h - .67f) * 3.2f));
                // Keep some coverage against a bright sky and add light over dark backgrounds.
                flame.A = 124;
                pixels[at + k * width * height] = flame * (h * .78f);
            }
        }
        atlas = new Texture2D(Main.instance.GraphicsDevice, width, height * 3);
        atlas.SetData(pixels);
    }

    internal static void Unload()
    {
        var old = atlas;
        atlas = null;
        if (old != null) Main.QueueMainThreadAction(old.Dispose);
    }

    internal static void Draw(BlastCasterKind kind, Vector2 at, float angle, float life, float width, float energy, int seed)
    {
        if (atlas == null || energy <= 0) return;
        int frame = Math.Min(Frames - 1, (int)(life * (Frames - 4)) + (seed & 3));
        Rectangle src = new(frame % Columns * Cell, (frame / Columns + Rows * (int)kind) * Cell, Cell, Cell);
        float billow = MathF.Sin(seed * 2.37f + life * 5);
        float length = width * (1.82f - .75f * life);
        Vector2 scale = new Vector2(length, width * (1 + .09f * billow)) / Cell;
        Color ignition = Color.Lerp(new Color(96, 160, 255), Color.White, Smooth(life * 4));
        Main.spriteBatch.Draw(atlas, at - Main.screenPosition, src, ignition * energy,
            angle + .14f * billow * life, new Vector2(Cell * .5f), scale,
            (seed & 4) == 0 ? SpriteEffects.None : SpriteEffects.FlipVertically, 0);
    }
}
