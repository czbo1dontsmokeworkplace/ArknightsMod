using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;

namespace ArknightsMod.Content.NPCs.Enemy.Isharmla;

// Two copies of each strip allow scrolling with the clamped projectile sampler.
internal static class IsharmlaTidalBeam
{
    // The first strip carries a fine filament and its broad blue falloff.
    // A second transparent strip slides over it at a different speed.
    private const int Period = 512, Height = 128;
    private const float Spread = 5f;
    private static Texture2D current;

    private static Texture2D Create(GraphicsDevice device)
    {
        const int stride = Period * 2;
        Color[] pixels = new Color[stride * Height * 2];
        for (int x = 0; x < Period; x++)
        {
            float a = x * MathHelper.TwoPi / Period;
            float bend = .035f * MathF.Sin(11 * a) + .018f * MathF.Sin(31 * a);
            float wave = MathF.Sin(7 * a + .59f * MathF.Sin(16 * a));
            float surge = .55f + .45f * MathF.Cos(19 * a + .65f * MathF.Cos(29 * a));
            float swell = .64f * wave + .27f * MathF.Sin(18 * a);
            float foam = .38f * MathF.Cos(13 * a + wave) - .56f * MathF.Sin(6 * a);
            float spark = Peak(8 * MathF.Sin(12 * a + .9f * wave));
            float flicker = .5f + .5f * MathF.Cos(26 * a + .4f * MathF.Cos(41 * a));
            for (int y = 0; y < Height; y++)
            {
                // v is signed distance from the beam in half-widths.
                float v = ((y + .5f) * 2 / Height - 1) * Spread;
                float d = v - bend;
                float fog = Peak(d * .66f) * (1 - MathHelper.SmoothStep(0, 1, MathF.Abs(v) / Spread));
                float blue = Peak(d * (1.55f + .3f * wave));
                float core = Peak(d * (10f + 3f * surge));
                float glint = core * core * (.66f + .34f * surge);
                Vector3 light = new Vector3(.002f, .037f, .31f) * fog
                    + new Vector3(.008f, .112f, .50f) * blue
                    + new Vector3(.15f, .36f, .56f) * core
                    + new Vector3(.57f, .47f, .31f) * glint;
                // Low alpha in the premultiplied batch lets overlapping beams add light.
                int index = y * stride + x;
                pixels[index + Period] = pixels[index] = new Color(new Vector4(light, .26f * blue));

                float curl = Peak((v - swell) * 12f) * (.22f + .78f * surge)
                    + Peak((v - foam) * 19f) * (.12f + .67f * flicker);
                float froth = Peak((v - 1.56f * swell) * 18f) * spark;
                float mist = Peak((v - swell) * 1.6f) * (.32f + .68f * surge);
                Vector3 spray = new Vector3(.075f, .31f, .63f) * curl
                    + new Vector3(.55f, .79f, 1f) * froth
                    + new Vector3(0, .033f, .15f) * mist;
                index += Height * stride;
                pixels[index + Period] = pixels[index] = new Color(new Vector4(spray, 0f));
            }
        }
        var texture = new Texture2D(device, stride, Height * 2);
        texture.SetData(pixels);
        return texture;
    }

    private static float Peak(float x) => 1 / (1 + x * x);

    internal static void Draw(SpriteBatch batch, Vector2 start, Vector2 axis, float length,
        float width, float light, int age)
    {
        current ??= Create(batch.GraphicsDevice);
        int phase = (int)(axis.X * 195 + axis.Y * 380);
        Vector2 origin = new(0, Height * .5f);
        Vector2 scale = new(length / Period, width * Spread / Height);
        float rotation = axis.ToRotation();
        Rectangle core = new((phase - age * 2) & (Period - 1), 0, Period, Height);
        Rectangle spray = new((phase * 3 - age * 5) & (Period - 1), Height, Period, Height);
        batch.Draw(current, start, core, Color.White * light, rotation, origin, scale, SpriteEffects.None, 0);
        batch.Draw(current, start, spray, Color.White * light, rotation, origin, scale, SpriteEffects.None, 0);
    }

    internal static void Release()
    {
        var old = current;
        current = null;
        if (old != null) Main.QueueMainThreadAction(old.Dispose);
    }
}
