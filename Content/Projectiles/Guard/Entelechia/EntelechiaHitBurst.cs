using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.Guard.Entelechia
{
	// 隐德来希·命中爆开特效（纯代码绘制，三角图元）：
	//   向四周随机角度/方向/大小辐射的「三角角」爆发；颜色在极短时间内由外向内快速
	//   过渡到 红(#b4232d)→深红(#1c0405) 再淡出；整体白色很少，仅爆炸中心保持白色；
	//   伴随红色粒子与少量出现即逝的白色辐射线。
	public class EntelechiaHitBurst : ModProjectile
	{
		private const int LifeMax = 24;

		private static readonly Color White   = new(255, 255, 255);
		private static readonly Color Red     = new(180, 35, 45);  // #b4232d
		private static readonly Color DarkRed = new(28, 4, 5);     // #1c0405

		public override string Texture => ArknightsMod.noTexture;

		public override void Unload() { return; }

		public override void SetDefaults() {
			Projectile.width = Projectile.height = 8;
			Projectile.friendly    = false;
			Projectile.hostile     = false;
			Projectile.tileCollide = false;
			Projectile.ignoreWater = true;
			Projectile.penetrate   = -1;
			Projectile.timeLeft    = LifeMax;
		}

		public override void OnSpawn(IEntitySource source) {
			if (Projectile.ai[0] <= 0f)
				Projectile.ai[0] = Main.rand.Next(1, int.MaxValue);

			for (int i = 0; i < 8; i++) {
				Vector2 v = Main.rand.NextVector2Circular(4.5f, 4.5f);
				Dust d = Dust.NewDustPerfect(Projectile.Center, DustID.RedTorch, v, 0, default,
					Main.rand.NextFloat(1.0f, 1.7f));
				d.noGravity = true;
			}
		}

		public override void AI() {
			Lighting.AddLight(Projectile.Center, 0.6f, 0.2f, 0.15f);
		}

		public override bool PreDraw(ref Color lightColor) { return false; }
	}
}
