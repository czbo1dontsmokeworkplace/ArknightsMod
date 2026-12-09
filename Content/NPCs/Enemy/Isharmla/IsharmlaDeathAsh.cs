using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ModLoader;

namespace ArknightsMod.Content.NPCs.Enemy.Isharmla;

// Visual reference: SupremeCataclysm / SupremeCatastrophe -> DeathAshParticle.
// Sample opaque pixels in the current pose, not particles seeded in the NPC hitbox.
// This doesn't need a screen-sized render target, GPU readback each frame, or Calamity.
internal sealed class IsharmlaDeathAsh : ModSystem
{
    private const int Limit = 32000; // Worst-case overlapping texture samples stay below this.
    private static readonly List<Fleck> Flecks = new(Limit);
    private static readonly Dictionary<Texture2D, Color[]> Pixels = new();
    private static readonly Random AshRandom = new();
    private struct Fleck
    {
        public Vector2 Position, Velocity;
        public Color Color;
        public float Scale, Size, Seed;
        public int Age, Life;
    }

    internal static void Emit(Texture2D texture, Rectangle source, float scale,
        Vector2 velocity, Func<Vector2, Vector2> worldPosition)
    {
        if (Main.dedServ || Flecks.Count >= Limit) return;
        if (!Pixels.TryGetValue(texture, out Color[] pixels))
        {
            pixels = new Color[texture.Width * texture.Height];
            texture.GetData(pixels);
            Pixels.Add(texture, pixels);
        }
        int stride = Math.Max(2, (int)MathF.Round(2.8f / scale));
        for (int y = 0; y < source.Height; y += stride)
        for (int x = 0; x < source.Width; x += stride)
        {
            Color sample = pixels[(source.Y + y) * texture.Width + source.X + x];
            float brightness = (sample.R + sample.G + sample.B) / 765f;
            if (sample.A < 96 || brightness <= .05f) continue;
            if (Flecks.Count == Limit) return;
            byte grey = (byte)(brightness * .67f * 255);
            Flecks.Add(new Fleck
            {
                Position = worldPosition(new Vector2(x + .5f, y + .5f)),
                Velocity = velocity * .7f,
                Color = new Color(grey, grey, grey, sample.A),
                Scale = .7f + AshRandom.NextSingle() * .6f,
                Size = 2.8f + AshRandom.NextSingle() * 1.8f,
                Seed = AshRandom.NextSingle() * MathHelper.TwoPi,
                Life = AshRandom.Next(105, 145)
            });
        }
    }

    public override void PostUpdateEverything()
    {
        if (Main.dedServ) return;
        for (int i = Flecks.Count - 1; i >= 0; i--)
        {
            Fleck p = Flecks[i];
            ++p.Age;
            p.Scale -= p.Color.R < 26 ? .08f : .008f;
            if (p.Age >= p.Life || p.Scale <= 0)
            {
                Flecks[i] = Flecks[^1];
                Flecks.RemoveAt(Flecks.Count - 1);
                continue;
            }

            float speedBlend = Utils.GetLerpValue(6f, 16f, p.Velocity.Length(), true);
            float blend = Utils.GetLerpValue(25f - speedBlend * 10f, 80f - speedBlend * 45f, p.Age, true);
            Vector2 wind = new(
                Main.windSpeedCurrent * (1f + MathF.Sin(p.Position.Y / 50f + p.Seed) * .2f) * 20f,
                MathF.Sin(Main.GameUpdateCount * .05f + p.Seed) * 3f - 1f);
            p.Velocity = Vector2.Lerp(p.Velocity, wind, blend * .16f);
            p.Position += p.Velocity;
            Flecks[i] = p;
        }
    }

    public override void PostDrawTiles()
    {
        if (Main.dedServ || Flecks.Count == 0) return;
        SpriteBatch batch = Main.spriteBatch;
        batch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp,
            DepthStencilState.None, RasterizerState.CullNone, null, Main.GameViewMatrix.TransformationMatrix);
        foreach (Fleck ash in Flecks)
        {
            Vector2 at = ash.Position - Main.screenPosition;
            if (at.X < -80 || at.X > Main.screenWidth + 80 || at.Y < -80 || at.Y > Main.screenHeight + 80)
                continue;
            float extent = ash.Size * ash.Scale;
            batch.Draw(TextureAssets.MagicPixel.Value, at - new Vector2(extent * .5f), new Rectangle(0, 0, 1, 1),
                ash.Color * Math.Min(1f, ash.Scale * 1.7f), 0f, Vector2.Zero, extent, SpriteEffects.None, 0);
        }
        batch.End();
    }

    public override void OnWorldUnload() => Flecks.Clear();

    public override void Unload()
    {
        Flecks.Clear();
        Pixels.Clear();
    }
}
