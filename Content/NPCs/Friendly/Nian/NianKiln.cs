using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ModLoader;

namespace ArknightsMod.Content.NPCs.Friendly;

// Render only the requested seals into a shared atlas before the frame. All later callers
// can keep their own SpriteBatch, including inventory slots and the player draw cache.
internal sealed class NianKiln : ModSystem
{
    private const int Count = (int)ForgeKind.SmallWonders;
    private const int Tile = 96;
    private static readonly Color[] Colors =
    {
        new(241, 120, 55), new(255, 55, 10), new(79, 196, 255), new(145, 238, 86),
        new(205, 95, 255), new(255, 173, 25), new(255, 92, 24), new(96, 249, 222),
        new(255, 94, 165), new(183, 174, 255)
    };
    internal static Color Tint(ForgeKind kind) => Colors[(int)kind];

    // Seven rows per stamp. Distinct silhouettes remain legible without the palette.
    private static readonly byte[][] Stamps =
    {
        Array.Empty<byte>(),
        new byte[] { 8, 12, 46, 107, 73, 93, 62 },  // furnace
        new byte[] { 127, 69, 77, 91, 18, 36, 8 },  // split shield
        new byte[] { 65, 34, 20, 8, 28, 42, 8 },    // falling ember
        new byte[] { 8, 20, 34, 73, 73, 34, 28 },   // pact
        new byte[] { 7, 5, 15, 20, 40, 80, 96 },    // arrow
        new byte[] { 8, 42, 28, 119, 28, 42, 8 },   // ignition
        new byte[] { 4, 14, 31, 14, 36, 64, 96 },   // comet
        new byte[] { 8, 28, 8, 0, 34, 119, 34 },    // trinity
        new byte[] { 99, 85, 8, 28, 8, 85, 99 }     // contraction
    };

    internal static void Seal(Vector2 center, ForgeKind kind, int scale, Color color)
    {
        byte[] rows = Stamps[(int)kind];
        Point corner = (center - new Vector2(scale * 3.5f)).ToPoint();
        for (int y = 0; y < rows.Length; y++)
        for (int x = 0; x < 7; x++)
        {
            if ((rows[y] & (64 >> x)) == 0) continue;
            Main.spriteBatch.Draw(TextureAssets.MagicPixel.Value,
                new Rectangle(corner.X + x * scale, corner.Y + y * scale, scale, scale), color);
        }
    }

    private readonly VertexPositionColorTexture[] vertices = new VertexPositionColorTexture[6 * Count];
    private Effect material;
    private static RenderTarget2D atlas;
    private static int requested, ready;
    private static int trails;
    internal static bool ReserveTrail() => trails++ < 36;
    private bool failed;

    public override void Load()
    {
        if (!Main.dedServ) Main.OnPreDraw += Prepare;
    }

    public override void Unload()
    {
        if (Main.dedServ) return;
        Main.OnPreDraw -= Prepare;
        var oldAtlas = atlas;
        var oldMaterial = material;
        atlas = null;
        material = null;
        requested = ready = 0;
        Main.QueueMainThreadAction(() =>
        {
            oldAtlas?.Dispose();
            oldMaterial?.Dispose();
        });
    }

    private void Prepare(GameTime time)
    {
        trails = 0;
        int mask = requested;
        requested = ready = 0;
        if (mask == 0 || Main.gameMenu || failed) return;
        GraphicsDevice g = Main.instance.GraphicsDevice;
        try
        {
            material ??= new Effect(g, Mod.GetFileBytes("Assets/Effects/NianKiln.fxc"));
            if (atlas == null || atlas.IsDisposed)
                atlas = new RenderTarget2D(g, Count * Tile, 2 * Tile, false, SurfaceFormat.Color, DepthFormat.None);

            int n = 0;
            for (int i = 0; i < Count; i++)
            {
                if ((mask & (1 << i)) == 0) continue;
                Color color = Colors[i + 1];
                float l = 2f * i / Count - 1f, r = 2f * (i + 1) / Count - 1f;
                vertices[n] = new(new Vector3(l, 1, 0), color, new Vector2(i, 0));
                vertices[n + 1] = new(new Vector3(r, 1, 0), color, new Vector2(i + 1, 0));
                vertices[n + 2] = new(new Vector3(l, -1, 0), color, new Vector2(i, 2));
                vertices[n + 3] = vertices[n + 2];
                vertices[n + 4] = vertices[n + 1];
                vertices[n + 5] = new(new Vector3(r, -1, 0), color, new Vector2(i + 1, 2));
                n += 6;
            }

            var targets = g.GetRenderTargets();
            var view = g.Viewport;
            var scissor = g.ScissorRectangle;
            var blend = g.BlendState;
            var depth = g.DepthStencilState;
            var raster = g.RasterizerState;
            var buffers = g.GetVertexBuffers();
            var indices = g.Indices;
            var texture = g.Textures[0];
            var sampler = g.SamplerStates[0];
            try
            {
                g.Textures[0] = null;
                g.SetRenderTarget(atlas);
                g.Clear(Color.Transparent);
                g.BlendState = BlendState.Opaque;
                g.DepthStencilState = DepthStencilState.None;
                g.RasterizerState = RasterizerState.CullNone;
                material.Parameters["uTime"].SetValue(Main.GlobalTimeWrappedHourly);
                material.CurrentTechnique.Passes[0].Apply();
                g.DrawUserPrimitives(PrimitiveType.TriangleList, vertices, 0, n / 3);
                ready = mask;
            }
            finally
            {
                if (targets.Length == 0) g.SetRenderTarget(null);
                else g.SetRenderTargets(targets);
                g.Viewport = view;
                g.ScissorRectangle = scissor;
                g.BlendState = blend;
                g.DepthStencilState = depth;
                g.RasterizerState = raster;
                g.SetVertexBuffers(buffers);
                g.Indices = indices;
                g.Textures[0] = texture;
                g.SamplerStates[0] = sampler;
            }
        }
        catch (Exception error)
        {
            failed = true;
            ready = 0;
            Mod.Logger.Warn("Nian kiln material unavailable. Using ember lighting.", error);
        }
    }

    internal static DrawData Fire(Vector2 center, Vector2 size, ForgeKind kind, float power, bool ring = false, float angle = 0)
    {
        int i = Math.Max(0, (int)kind - 1);
        int bit = 1 << i;
        requested |= bit;
        if ((ready & bit) != 0 && atlas != null && !atlas.IsDisposed)
            return new DrawData(atlas, center, new Rectangle(i * Tile, ring ? Tile : 0, Tile, Tile),
                Color.White * power, angle, new Vector2(Tile * .5f), size / Tile, SpriteEffects.None, 0);

        string path = ring ? "ArknightsMod/Assets/GrayScaleTexture/WhiteRing" : "ArknightsMod/Content/Textures/PassengerImpactFlash";
        var fallback = ModContent.Request<Texture2D>(path).Value;
        Color color = Tint(kind);
        color.A = 0;
        return new DrawData(fallback, center, null, color * (.58f * power), angle,
            fallback.Size() * .5f, size / fallback.Size(), SpriteEffects.None, 0);
    }

    internal static void Hearth(SpriteBatch batch, Vector2 center, ForgeKind kind, float width, float power, float seed)
    {
        float time = Main.GlobalTimeWrappedHourly;
        Fire(center - new Vector2(0, width * .12f), new Vector2(width, width * 1.12f), kind, power).Draw(batch);
        Fire(center + new Vector2(0, width * .22f), new Vector2(width, width * .35f), kind, power * .83f, true, 0).Draw(batch);
        Color warm = Tint(kind);
        warm.A = 0;
        for (int k = 0; k < 7; k++)
        {
            float phase = (time * (.66f + k * .035f) + k * .38197f + seed) % 1f;
            float drift = MathF.Cos(time * 3f + k * 13f) * .064f;
            Vector2 pos = center + new Vector2(MathF.Sin(k * 2.4f) * .35f + drift, .31f - .9f * phase) * width;
            float strength = MathF.Sin(phase * MathHelper.Pi) * Math.Min(1f, power * 1.8f);
            Color spark = Color.Lerp(new Color(255, 246, 178, 0), warm, phase);
            batch.Draw(TextureAssets.MagicPixel.Value, pos, new Rectangle(0, 0, 1, 1), spark * strength,
                .35f + drift, new Vector2(.5f), new Vector2(1.4f, k % 3 == 0 ? 3.4f : 1.8f), SpriteEffects.None, 0);
        }
    }

    internal static void Outline(SpriteBatch batch, Texture2D texture, Rectangle frame, Vector2 pos, Vector2 origin,
        float scale, ForgeKind kind, float power)
    {
        Color rim = Tint(kind);
        rim.A = 0;
        for (int i = 0; i < 4; i++)
        {
            Vector2 offset = (MathHelper.PiOver2 * i).ToRotationVector2() * 1.3f;
            batch.Draw(texture, pos + offset, frame, rim * power, 0, origin, scale, SpriteEffects.None, 0);
        }
    }
}
