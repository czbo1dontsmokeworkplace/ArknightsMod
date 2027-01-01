using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ModLoader;

namespace ArknightsMod.Content.NPCs.Enemy.Isharmla;

// Composite the scales at their native opacity before fading the whole silhouette.
// Switching targets during NPC.PreDraw could discard the world already on screen.
internal sealed class IsharmlaDragonLayer : ModSystem
{
    private const int Padding = 96;
    private static RenderTarget2D surface;
    private static SpriteBatch batch;
    private static IsharmlaDragon prepared;
    private static Vector2 origin;
    private bool failed;

    public override void Load()
    {
        if (!Main.dedServ) Main.OnPreDraw += Prepare;
    }

    public override void Unload()
    {
        if (Main.dedServ) return;
        Main.OnPreDraw -= Prepare;
        prepared = null;
        var oldSurface = surface;
        var oldBatch = batch;
        surface = null;
        batch = null;
        Main.QueueMainThreadAction(() => { oldSurface?.Dispose(); oldBatch?.Dispose(); });
    }

    // The camera transform (including zoom and gravity flips) belongs on the final draw only.
    internal static Matrix Transform(SpriteBatch target) =>
        target == batch ? Matrix.Identity : Main.GameViewMatrix.TransformationMatrix;

    internal static bool Draw(SpriteBatch target, IsharmlaDragon head, Vector2 screen)
    {
        if (prepared != head || surface == null || surface.IsDisposed) return false;
        target.Draw(surface, origin - screen, Color.White * head.BarrageOpacity);
        return true;
    }

    private void Prepare(GameTime time)
    {
        prepared = null;
        var boss = Main.gameMenu ? null : IsharmlaWorld.ActiveBoss();
        if (boss?.Dragon is not { } head)
        {
            surface?.Dispose();
            surface = null;
            failed = false;
            return;
        }
        if (failed || boss.CovenantNetActive || head.BarrageOpacity >= 1f) return;

        GraphicsDevice device = Main.instance.GraphicsDevice;
        // The camera can still move between OnPreDraw and the NPC pass.
        int width = Main.screenWidth + 2 * Padding, height = Main.screenHeight + 2 * Padding;
        origin = Main.screenPosition.Floor() - new Vector2(Padding);
        var targets = device.GetRenderTargets();
        var viewport = device.Viewport;
        var scissor = device.ScissorRectangle;
        var blend = device.BlendState;
        var depth = device.DepthStencilState;
        var raster = device.RasterizerState;
        var sampler = device.SamplerStates[0];
        var texture = device.Textures[0];
        var buffers = device.GetVertexBuffers();
        var indices = device.Indices;
        try
        {
            batch ??= new SpriteBatch(device);
            if (surface == null || surface.IsDisposed || surface.Width != width || surface.Height != height)
            {
                surface?.Dispose();
                surface = new RenderTarget2D(device, width, height, false, SurfaceFormat.Color, DepthFormat.None);
            }
            device.Textures[0] = null;
            device.SetRenderTarget(surface);
            device.Clear(Color.Transparent);
            batch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp,
                DepthStencilState.None, RasterizerState.CullNone);
            head.DrawBody(batch, origin);
            batch.End();
            prepared = head;
        }
        catch (Exception error)
        {
            failed = true;
            batch?.Dispose();
            batch = null;
            Mod.Logger.Warn("Isharmla dragon layer unavailable. Drawing the dragon directly.", error);
        }
        finally
        {
            device.SetRenderTargets(targets);
            device.Viewport = viewport;
            device.ScissorRectangle = scissor;
            device.BlendState = blend;
            device.DepthStencilState = depth;
            device.RasterizerState = raster;
            device.SetVertexBuffers(buffers);
            device.Indices = indices;
            device.Textures[0] = texture;
            device.SamplerStates[0] = sampler;
        }
    }
}
