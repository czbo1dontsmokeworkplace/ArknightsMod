using ArknightsMod.Content.Items.Weapons.Guard.Chen;
using ArknightsMod.Content.Items.Weapons.Guard.Frostleaf;
using ArknightsMod.Content.SwingHelper;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using System;
using System.Collections.Generic;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.GameInput;
using Terraria.ModLoader;
using Vertex = ArknightsMod.Content.SwingHelper.Vertex;


namespace ArknightsMod.Content.Projectiles.Guard.Frostleaf
{
	public class Frostleaf_Projectile : ModProjectile
	{
		private Player player=> Main.player[Projectile.owner];
		private enum ProjMode{Attack,Buff}
		private ProjMode mode = ProjMode.Attack;
		public override void SetDefaults() {
			Projectile.width = 10;
			Projectile.height = 10;
			Projectile.friendly = true;
			Projectile.penetrate = 1;
			Projectile.tileCollide = false;
			Projectile.usesLocalNPCImmunity = true;
			Projectile.ownerHitCheck = true;
			Projectile.DamageType = DamageClass.MeleeNoSpeed;
			Projectile.ignoreWater = true;
			Projectile.timeLeft = 60;
			Projectile.aiStyle = -1;
		}

		public Vector2 mousePosition;
		public float projRotation;
		public override void OnSpawn(IEntitySource source) {
			mousePosition = Main.MouseWorld - player.Center;
			projRotation = MathF.Atan2(mousePosition.Y, mousePosition.X);
		}


		public override void AI() {
			Projectile.velocity = mousePosition.SafeNormalize(Vector2.Zero) * 12;
			Projectile.rotation = projRotation + MathF.PI;
		}
		public Texture2D tex => TextureAssets.Projectile[Projectile.type].Value;
		public Vector2 TexWidth => new Vector2(TextureAssets.Projectile[Projectile.type].Value.Height, 0);
		public Effect noise => SwingHelper.SwingHelper.NoiseTrail;
		public override bool PreDraw(ref Color lightColor) { return true; }
	}
}