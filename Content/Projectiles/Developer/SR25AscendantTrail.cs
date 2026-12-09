using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.Developer;

// The reference shader consumes float3 UV (U, width-scaled V, width correction).
// It is Calamity's original FadedUVMapStreak / TrailStreak, not a sprite approximation.
[Autoload(Side = ModSide.Client)]
public sealed class SR25AscendantTrail : ModSystem
{
    private const float Epsilon = 1e-6f;
    private const string ShaderPath = "ArknightsMod/Assets/Effects/SR25AscendantTrail";
    private const int Maximum = 32;
    private static readonly short[] Indices = MakeStripIndices();
    private readonly Vector2[] source = new Vector2[15];
    private readonly Vector2[] points = new Vector2[Maximum];
    private readonly Vector2[] normals = new Vector2[Maximum];
    private readonly float[] completions = new float[Maximum];
    private readonly TrailVertex[] vertices = new TrailVertex[Maximum * 2];
    private RenderTarget2D target;
    private bool ready;

    public override void Load()
    {
        On_Main.CheckMonoliths += Prepare;
        On_Main.DrawProjectiles += DrawBeforeProjectiles;
    }

    public override void Unload()
    {
        On_Main.CheckMonoliths -= Prepare;
        On_Main.DrawProjectiles -= DrawBeforeProjectiles;
        RenderTarget2D old = target;
        target = null;
        if (old != null) Main.QueueMainThreadAction(old.Dispose);
    }

    private void Prepare(On_Main.orig_CheckMonoliths orig)
    {
        orig();
        ready = false;
        if (Main.gameMenu) return;
        bool any = false;
        foreach (Projectile p in Main.ActiveProjectiles)
            if (p.ModProjectile is SR25AscendantNeedle && IsVisible(p)) { any = true; break; }
        if (!any) return;

        GraphicsDevice device = Main.instance.GraphicsDevice;
        int width = Math.Max(1, Main.screenWidth / 2), height = Math.Max(1, Main.screenHeight / 2);
        if (target == null || target.IsDisposed || target.Width != width || target.Height != height)
        {
            target?.Dispose();
            target = new RenderTarget2D(device, width, height);
        }

        var renderTargets = device.GetRenderTargets();
        var viewport = device.Viewport;
        var scissor = device.ScissorRectangle;
        var blend = device.BlendState;
        var raster = device.RasterizerState;
        var depth = device.DepthStencilState;
        var sampler = device.SamplerStates[1];
        Texture input = device.Textures[1];
        try
        {
            device.SetRenderTarget(target);
            device.Clear(Color.Transparent);
            device.BlendState = BlendState.AlphaBlend;
            device.RasterizerState = RasterizerState.CullNone;
            device.DepthStencilState = DepthStencilState.None;
            // The original uses full-screen projection on a half-resolution target.
            Effect shader = ModContent.Request<Effect>(ShaderPath, AssetRequestMode.ImmediateLoad).Value;
            shader.Parameters["uWorldViewProjection"].SetValue(Matrix.CreateOrthographicOffCenter(
                0, Main.screenWidth, Main.screenHeight, 0, -1f, 1f));
            shader.Parameters["uTime"].SetValue(Main.GlobalTimeWrappedHourly);
            foreach (Projectile p in Main.ActiveProjectiles)
            {
                if (p.ModProjectile is not SR25AscendantNeedle needle || !IsVisible(p))
                    continue;
                Vector2 offset = p.Size * .5f - Main.screenPosition;
                int count = 0;
                foreach (Vector2 old in p.oldPos)
                    if (old != Vector2.Zero)
                        source[count++] = old;
                if (count == 0)
                {
                    source[count++] = p.position;
                    source[count++] = p.position - p.velocity;
                }
                else if (source[0] != p.position)
                {
                    Array.Copy(source, 0, source, 1, count);
                    source[0] = p.position;
                    count++;
                }
                if (count < 3) continue;
                DrawRibbon(device, shader, needle, offset, count, false);
                DrawRibbon(device, shader, needle, offset, Math.Min(10, count), true);
                ready = true;
            }
        }
        finally
        {
            device.SetRenderTargets(renderTargets);
            device.Viewport = viewport;
            device.ScissorRectangle = scissor;
            Main.pixelShader.CurrentTechnique.Passes[0].Apply();
            device.Textures[1] = input;
            device.SamplerStates[1] = sampler;
            device.BlendState = blend;
            device.RasterizerState = raster;
            device.DepthStencilState = depth;
        }
    }

    private static bool IsVisible(Projectile p)
    {
        Vector2 screen = p.Center - Main.screenPosition;
        const int pad = 620;
        return screen.X >= -pad && screen.X <= Main.screenWidth + pad
            && screen.Y >= -pad && screen.Y <= Main.screenHeight + pad;
    }

    private void DrawBeforeProjectiles(On_Main.orig_DrawProjectiles orig, Main self)
    {
        if (ready && !Main.gameMenu && target is { IsDisposed: false })
        {
            Main.spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp,
                DepthStencilState.None, Main.Rasterizer, null, Main.GameViewMatrix.TransformationMatrix);
            Main.spriteBatch.Draw(target, Vector2.Zero, null, Color.White, 0f, Vector2.Zero, 2f, SpriteEffects.None, 0f);
            Main.spriteBatch.End();
        }
        orig(self);
    }

    private void DrawRibbon(GraphicsDevice device, Effect shader, SR25AscendantNeedle needle,
        Vector2 offset, int controlCount, bool core)
    {
        // Calamity's PrimitiveSettings defaults: Catmull-Rom, arc-length U, smooth
        // joins, parallel transport (equivalent to rotating the tangent in 2D).
        int samples = controlCount * 2;
        int n = samples + 1;
        int last = controlCount - 1;
        for (int i = 0; i < samples; i++)
        {
            float f = i / (float)samples * last;
            int k = (int)f;
            points[i] = Vector2.CatmullRom(source[Math.Max(0, k - 1)] + offset, source[k] + offset,
                source[Math.Min(last, k + 1)] + offset, source[Math.Min(last, k + 2)] + offset, f - k);
        }
        points[samples] = source[last] + offset;
        completions[0] = 0;
        for (int i = 1; i < n; i++)
            completions[i] = completions[i - 1] + Vector2.Distance(points[i], points[i - 1]);
        float length = completions[samples];
        if (length <= Epsilon) return;

        Vector2 lastTangent = Vector2.UnitX;
        for (int i = 0; i < n; i++)
        {
            Vector2 backward = i == 0 ? Vector2.Zero : points[i] - points[i - 1];
            Vector2 forward = i == samples ? Vector2.Zero : points[i + 1] - points[i];
            Vector2 tangent = backward + forward;
            if (tangent.LengthSquared() <= Epsilon)
                tangent = forward.LengthSquared() >= backward.LengthSquared() ? forward : backward;
            if (tangent.LengthSquared() <= Epsilon) tangent = lastTangent;
            lastTangent = tangent.SafeNormalize(lastTangent);
            normals[i] = new Vector2(-lastTangent.Y, lastTangent.X);
        }
        for (int i = 0; i < n; i++)
        {
            float t = completions[i] / length;
            float w = Math.Max(0, core ? needle.TrailCoreWidthFunction(t, points[i]) : needle.TrailWidthFunction(t, points[i]));
            Color tint = core ? needle.TrailCoreColorFunction(t, points[i]) : needle.TrailColorFunction(t, points[i]);
            Vector2 normal = normals[i];
            if (i > 0 && i < samples)
                normal = ((normals[i - 1] + normal + normals[i + 1]) / 3f).SafeNormalize(normal);
            Vector2 edge = normal * w;
            float correction = Math.Max(w, Epsilon);
            vertices[i * 2] = new TrailVertex(points[i] - edge, tint, t, .5f - correction * .5f, correction);
            vertices[i * 2 + 1] = new TrailVertex(points[i] + edge, tint, t, .5f + correction * .5f, correction);
        }
        Texture2D texture = ModContent.Request<Texture2D>(SR25AscendantNeedle.Art +
            (core ? "SylvestaffStreak" : "ScarletDevilStreak"), AssetRequestMode.ImmediateLoad).Value;
        device.Textures[1] = texture;
        device.SamplerStates[1] = SamplerState.LinearWrap;
        shader.CurrentTechnique.Passes["TrailPass"].Apply();
        device.DrawUserIndexedPrimitives(PrimitiveType.TriangleStrip, vertices, 0, n * 2, Indices, 0, n * 2 - 2);
    }

    private static short[] MakeStripIndices()
    {
        var data = new short[Maximum * 2];
        for (short i = 0; i < data.Length; i++) data[i] = i;
        return data;
    }

    private readonly struct TrailVertex : IVertexType
    {
        public readonly Vector2 Position;
        public readonly Color Color;
        public readonly Vector3 UV;
        private static readonly VertexDeclaration Declaration = new(
            new VertexElement(0, VertexElementFormat.Vector2, VertexElementUsage.Position, 0),
            new VertexElement(8, VertexElementFormat.Color, VertexElementUsage.Color, 0),
            new VertexElement(12, VertexElementFormat.Vector3, VertexElementUsage.TextureCoordinate, 0));
        VertexDeclaration IVertexType.VertexDeclaration => Declaration;
        internal TrailVertex(Vector2 position, Color color, float u, float v, float correction)
        {
            Position = position; Color = color; UV = new Vector3(u, v, correction);
        }
    }
}
