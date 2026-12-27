using System;
using System.IO;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.Graphics;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.Sniper.Wisadel
{
	public class WisdelShotBigCircle : ModProjectile
	{
		public override string Texture => ArknightsMod.noTexture;
		public override void SetStaticDefaults()
		{
		}
        public Color color = Color.White;
        public override void SendExtraAI(BinaryWriter writer)
        {
            writer.WriteRGB(color);
        }
        public override void ReceiveExtraAI(BinaryReader reader)
        {
            color = reader.ReadRGB();
        }
        public int timeLeft = 20;
        public override void SetDefaults()
		{
			Projectile.width = 18;
			Projectile.height = 18;
			Projectile.aiStyle = -1;
			Projectile.penetrate = -1;
			Projectile.scale = 1f;
			Projectile.alpha = 255;
			Projectile.timeLeft = timeLeft;
			Projectile.tileCollide = false;
			Projectile.friendly = true;
		}
        public override bool ShouldUpdatePosition()
        {
            return false;
        }
        public override bool? CanDamage()
        {
            return false;
        }
        private bool syncPos;
        private Vector2 relPos;
        public override void AI()
{ Player player = Main.player[Projectile.owner]; if (!syncPos) { relPos = Projectile.position - player.position; syncPos = true; } Projectile.position = player.position + relPos; Projectile.rotation = Projectile.velocity.ToRotation() + MathHelper.PiOver2; if (!Main.dedServ && Projectile.timeLeft % 4 == 0) for (int i = 0; i < 12; i++) { float a = MathHelper.TwoPi * i / 12f; Vector2 offset = new Vector2((float)Math.Cos(a) * Projectile.ai[0], (float)Math.Sin(a) * Projectile.ai[1]).RotatedBy(Projectile.rotation); Dust.NewDustPerfect(Projectile.Center + offset, Terraria.ID.DustID.PinkTorch, Vector2.Zero); } }
        public override bool PreDraw(ref Color lightColor)
{ return false; }
    }
}
