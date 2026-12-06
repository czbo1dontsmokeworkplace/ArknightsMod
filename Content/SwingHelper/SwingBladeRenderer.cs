using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ArknightsMod.Content.SwingHelper;

/// <summary>前后刀身使用同一贴图网格绘制器，显式绑定矩阵，避免继承刀光的 shader 状态。</summary>
internal static class SwingBladeRenderer
{
    private static BasicEffect effect;

    // 调用前由上层确保没有待提交的 SpriteBatch 数据。
    internal static void Draw(GraphicsDevice device, Texture2D texture, Vertex[] vertices,
        int count, Matrix view)
    {
        if (count == 0) return;
        if (effect == null || effect.IsDisposed || effect.GraphicsDevice != device)
        {
            effect?.Dispose();
            effect = new BasicEffect(device) { TextureEnabled = true, VertexColorEnabled = true };
        }
        var blend = device.BlendState;
        var depth = device.DepthStencilState;
        var rasterizer = device.RasterizerState;
        var sampler = device.SamplerStates[0];
        var oldTexture = device.Textures[0];
        var indices = device.Indices;
        var buffers = device.GetVertexBuffers();
        try
        {
            effect.World = Matrix.Identity;
            effect.View = view;
            effect.Projection = Matrix.CreateOrthographicOffCenter(0f, device.Viewport.Width,
                device.Viewport.Height, 0f, 0f, 1f);
            effect.Texture = texture;
            device.BlendState = BlendState.AlphaBlend;
            device.DepthStencilState = DepthStencilState.None;
            device.RasterizerState = RasterizerState.CullNone;
            effect.CurrentTechnique.Passes[0].Apply();
            device.SamplerStates[0] = SamplerState.AnisotropicClamp;
            device.DrawUserPrimitives(PrimitiveType.TriangleList, vertices, 0, count / 3);
        }
        finally
        {
            device.BlendState = blend;
            device.DepthStencilState = depth;
            device.RasterizerState = rasterizer;
            device.SamplerStates[0] = sampler;
            device.Textures[0] = oldTexture;
            device.Indices = indices;
            device.SetVertexBuffers(buffers);
        }
    }

    internal static void Unload()
    {
        effect?.Dispose();
        effect = null;
    }
}
