using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.ModLoader;

namespace ArknightsMod.Content.OperatorSupport;

public interface IOperatorActor
{
    void PrepareActor(int cell);
}

public sealed partial class AdvancedRig
{
    // Resolve four samples per output pixel BEFORE the world batch's point sampler.
    // Each operator owns one cell. Fit extreme sword/weapon poses without clipping.
    private const int Tile = 320;
    private static RenderTarget2D samples, resolved;
    private Rectangle region;
    private Rectangle source;
    private Vector2 pivot;
    private float density;

    internal static void PrepareAll(GameTime time)
    {
        if (Main.gameMenu) return;
        int actors = 0;
        foreach (NPC npc in Main.ActiveNPCs)
            if (npc.ModNPC is IOperatorActor) actors++;
        if (actors == 0)
        {
            if (rigs.Count == 0) return;
            bool any = false;
            foreach (Projectile p in Main.ActiveProjectiles)
                if (p.ModProjectile is FieldOperator { Presentation: not null }) { any = true; break; }
            if (!any) return;
        }
        const int summonSlots = AdvancedOperatorDispatcher.MaxActive;
        int cells = summonSlots + actors;
        var g = Main.instance.GraphicsDevice;
        if (samples == null || samples.IsDisposed || resolved == null || resolved.IsDisposed || resolved.Width < cells*Tile)
        {
            samples?.Dispose();
            resolved?.Dispose();
            samples = new RenderTarget2D(g, 2*cells*Tile, 2*Tile);
            resolved = new RenderTarget2D(g, cells*Tile, Tile);
        }
        var targets = g.GetRenderTargets();
        var viewport = g.Viewport;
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
            g.SetRenderTarget(samples);
            g.Clear(Color.Transparent);
            g.BlendState = BlendState.AlphaBlend;
            g.DepthStencilState = DepthStencilState.None;
            g.RasterizerState = RasterizerState.CullNone;
            g.SamplerStates[0] = SamplerState.LinearClamp;
            shader ??= new BasicEffect(g) { TextureEnabled = true, VertexColorEnabled = true };
            shader.Projection = Matrix.CreateOrthographicOffCenter(0, samples.Width, samples.Height, 0, -1, 1);
            int cell = 0;
            foreach (Projectile p in Main.ActiveProjectiles)
                if (cell < summonSlots && p.ModProjectile is FieldOperator { Presentation: { } show })
                    show.Prepare(cell++);
            if (actors > 0)
            {
                cell = summonSlots;
                foreach (NPC npc in Main.ActiveNPCs)
                    if (cell < cells && npc.ModNPC is IOperatorActor actor)
                        actor.PrepareActor(cell++);
            }
            g.SetRenderTarget(resolved);
            g.Clear(Color.Transparent);
            Main.spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.Opaque, SamplerState.LinearClamp,
                DepthStencilState.None, RasterizerState.CullNone);
            Main.spriteBatch.Draw(samples, resolved.Bounds, Color.White);
            Main.spriteBatch.End();
        }
        finally
        {
            if (targets.Length == 0) g.SetRenderTarget(null);
            else g.SetRenderTargets(targets);
            g.Viewport = viewport;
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

    public void Prepare(int cell, string animation, float frame, Vector2 scale, float tilt) =>
        Prepare(cell, Find(animation), frame, scale, tilt);

    internal void Prepare(int cell, Clip clip, float frame, Vector2 scale, float tilt,
        ReadOnlySpan<Vector2> offsets = default)
    {
        region = new Rectangle(cell * Tile, 0, Tile, Tile);
        int index = (int)frame % clip.Frames.Length;
        Frame a = clip.Frames[index], b = clip.Frames[Math.Min(index + 1, clip.Frames.Length - 1)];
        float t = ReferenceEquals(a.Shape, b.Shape) ? frame % 1f : 0f;
        if (t == 0f) b = a;
        Vector2 min = new(float.MaxValue), max = new(float.MinValue);
        float cos = MathF.Cos(tilt), sin = MathF.Sin(tilt);
        for (int j = 0; j < a.Shape.UV.Length; j++)
        {
            int u = a.Offset + j * 5, v = b.Offset + j * 5;
            Vector2 p = Vector2.Lerp(Point(u), Point(v), t) * scale * .25f;
            if (j < offsets.Length) p += offsets[j];
            Vector2 screen = new Vector2(cos * p.X - sin * p.Y, sin * p.X + cos * p.Y);
            min = Vector2.Min(min, screen);
            max = Vector2.Max(max, screen);
            float alpha = MathHelper.Lerp(data[u+4], data[v+4], t) / 255f;
            buffer[j] = new(new Vector3(screen, 0f), Color.White * alpha, a.Shape.UV[j]);
        }

        Vector2 extent = max - min;
        density = Math.Min(Main.GameViewMatrix.Zoom.X, (Tile-6f) / Math.Max(1, Math.Max(extent.X, extent.Y)));
        // Integer pixel placement keeps the filtering phase stable while the animation breathes.
        pivot = new Vector2(2 - MathF.Floor(min.X*density), 2 - MathF.Floor(min.Y*density));
        source = new Rectangle(region.X, region.Y, (int)MathF.Ceiling(extent.X*density)+5, (int)MathF.Ceiling(extent.Y*density)+5);
        var origin = new Vector3(region.TopLeft() + pivot, 0);
        for (int j = 0; j < a.Shape.UV.Length; j++)
            buffer[j].Position = (buffer[j].Position * density + origin) * 2;
        shader.Texture = atlas;
        shader.CurrentTechnique.Passes[0].Apply();
        Main.instance.GraphicsDevice.DrawUserIndexedPrimitives(PrimitiveType.TriangleList, buffer, 0,
            a.Shape.UV.Length, a.Shape.Indices, 0, a.Shape.Indices.Length / 3);
    }

    public void Draw(Vector2 anchor, Color tint)
    {
        if (resolved == null || density <= 0) return;
        Main.spriteBatch.Draw(resolved, anchor, source, tint, 0, pivot, 1f/density, SpriteEffects.None, 0);
    }
}
