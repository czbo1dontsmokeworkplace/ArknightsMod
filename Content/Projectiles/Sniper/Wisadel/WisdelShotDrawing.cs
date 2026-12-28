using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.Graphics;
using Terraria.Graphics.Shaders;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.Sniper.Wisadel
{
	internal static class WisdelShotDrawing
	{
		private static MiscShaderData flame;

		internal static void Unload() => flame = null;

		// 使用与原版 FlameLash 相同的通道，独立保留本武器的纹理、饱和度和亮度。
		private static void BindFlame(GraphicsDevice device)
		{
#pragma warning disable CS0618
			flame ??= new MiscShaderData(Main.VertexPixelShaderRef, "MagicMissile").UseProjectionMatrix(true)
				.UseImage0(TextureAssets.Extra[194]).UseImage1(TextureAssets.Extra[189]).UseImage2(TextureAssets.Extra[190]);
#pragma warning restore CS0618
			flame.UseSaturation(-2f).UseOpacity(50f).Apply(null);
		}

		internal static void Round(Projectile shot, bool large, bool collided)
		{
			if (!collided) {
				Texture2D star = ModContent.Request<Texture2D>("ArknightsMod/Content/Projectiles/Sniper/Wisadel/star_02").Value;
				Color tint = Color.HotPink;
				Main.spriteBatch.Draw(star, shot.Center - Main.screenPosition, null,
					new Color(tint.R, tint.G, tint.B, shot.alpha), shot.rotation, star.Size() * .5f,
					shot.scale * new Vector2(.2f, .4f) * (large ? 1.5f : 1f), SpriteEffects.None, 0f);
			}

			float dark = Utils.GetLerpValue(0f, 6f, .1f, true);
			Color TrailColor(float progress)
			{
				float t = Utils.GetLerpValue(-.1f * dark, .7f - .2f * dark, progress, true);
				Color tint = Color.Lerp(Color.HotPink, Color.Red, t) * (1f - Utils.GetLerpValue(0f, .98f, progress, false));
				tint.A /= 8;
				return tint * shot.Opacity;
			}

			float Width(float progress) => (large ? 28f : 12f) * MathHelper.Lerp(1f, .5f, progress / 1.5f);
			Vector2 offset = shot.Size * .5f + new Vector2(large ? -2f : -1f, 0).RotatedBy(shot.rotation);
			var strip = new VertexStrip();
			strip.PrepareStrip(shot.oldPos, Rotations(shot.oldPos), TrailColor, Width, offset - Main.screenPosition);
			DrawStrip(strip, BlendState.NonPremultiplied, BindFlame, collided ? null : shot,
				large ? new Vector2(.8f, 1.5f) : Vector2.One);
		}

		internal static float[] Rotations(Vector2[] positions)
		{
			var angles = new float[positions.Length];
			for (int i = 1; i < positions.Length; i++)
				angles[i] = (positions[i - 1] - positions[i]).ToRotation();
			if (angles.Length > 1) angles[0] = angles[1];
			return angles;
		}

		// 一次 PreDraw 内完成拖尾和弹体，其他模组跳过本次绘制时也不依赖 PostDraw 收尾。
		internal static void DrawStrip(VertexStrip strip, BlendState blend, Action<GraphicsDevice> bind,
			Projectile body = null, Vector2 scale = default)
		{
			SpriteBatch batch = Main.spriteBatch;
			GraphicsDevice device = batch.GraphicsDevice;
			batch.End();
			BlendState oldBlend = device.BlendState;
			DepthStencilState depth = device.DepthStencilState;
			RasterizerState raster = device.RasterizerState;
			Texture t0 = device.Textures[0], t1 = device.Textures[1], t2 = device.Textures[2];
			SamplerState s0 = device.SamplerStates[0], s1 = device.SamplerStates[1], s2 = device.SamplerStates[2];
			try {
				batch.Begin(SpriteSortMode.Immediate, blend, SamplerState.AnisotropicClamp, DepthStencilState.None,
					RasterizerState.CullNone, null, Main.GameViewMatrix.TransformationMatrix);
				try {
					bind(device);
					strip.DrawTrail();
				}
				finally {
					batch.End();
				}

				if (body != null) {
					Texture2D tex = TextureAssets.Projectile[body.type].Value;
					batch.Begin(SpriteSortMode.Deferred, BlendState.NonPremultiplied, SamplerState.AnisotropicClamp,
						DepthStencilState.None, RasterizerState.CullNone, null, Main.GameViewMatrix.TransformationMatrix);
					try {
						batch.Draw(tex, body.Center - Main.screenPosition, null, Color.White * body.Opacity,
							body.rotation, tex.Size() * .5f, body.scale * scale, SpriteEffects.None, 0f);
					}
					finally {
						batch.End();
					}
				}
			}
			finally {
				try {
					Main.pixelShader.CurrentTechnique.Passes[0].Apply();
					device.Textures[0] = t0;
					device.Textures[1] = t1;
					device.Textures[2] = t2;
					device.SamplerStates[0] = s0;
					device.SamplerStates[1] = s1;
					device.SamplerStates[2] = s2;
					device.BlendState = oldBlend;
					device.DepthStencilState = depth;
					device.RasterizerState = raster;
				}
				finally {
					batch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, Main.DefaultSamplerState,
						DepthStencilState.None, Main.Rasterizer, null, Main.GameViewMatrix.TransformationMatrix);
				}
			}
		}
	}
}
