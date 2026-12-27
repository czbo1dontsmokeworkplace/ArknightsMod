using ArknightsMod.Common.Particle.T;
using System;
using ArknightsMod.Content.Projectiles.Sniper.Artillery;
using ArknightsMod.Common.Particle;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.Graphics.CameraModifiers;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.Sniper.Fiammetta
{
	/// <summary>
	/// 所有菲亚梅塔炮击共用的伤害爆炸。生成纹理只负责形状，颜色、层次、冲击环和粒子均由代码控制，
	/// 因而同一素材可以分别表达普通炮击、S2 终爆、S3 内外圈和沿途灼痕。
	/// </summary>
	public sealed class FiammettaExplosion : ModProjectile
	{
		private const int StandardVisualLifetime = 8;
		private bool fieldCast;
		private const int NormalVisualLifetime = 14;
		private const int ReponiteVisualLifetime = 18;
		private int Mode => Math.Clamp((int)Projectile.ai[0], 0, 4);
		private float Radius => Projectile.width * 0.5f;
		private float VisualLifetime => Mode switch
		{
			0 => NormalVisualLifetime,
			3 => ReponiteVisualLifetime,
			_ => StandardVisualLifetime
		};

		public override string Texture => "Terraria/Images/MagicPixel";

		/// <summary>Plays the supernova particles without spawning a damaging explosion.</summary>
		public static void PlaySupernovaParticles(Vector2 center, float radius)
		{
			if (!Main.dedServ)
				FiammettaVisuals.SpawnExplosionParticles(center, radius, 3);
		}

		public override void SetDefaults()
		{
			Projectile.width = ArtilleryBlast.Diameter;
			Projectile.height = ArtilleryBlast.Diameter;
			Projectile.friendly = true;
			Projectile.hostile = false;
			Projectile.tileCollide = false;
			Projectile.ignoreWater = true;
			Projectile.penetrate = -1;
			Projectile.timeLeft = StandardVisualLifetime;
			Projectile.DamageType = DamageClass.Ranged;
			Projectile.usesLocalNPCImmunity = true;
			Projectile.localNPCHitCooldown = -1;
		}

		public override void OnSpawn(IEntitySource source)
		{
			fieldCast = global::ArknightsMod.Content.OperatorSupport.OperatorWeaponRuntime.Performance(Projectile.owner) != null;
            // Main impacts share Meteorite's footprint; S2's five auxiliary scorch marks stay small.
			int size = Mode == 4 ? 100 : ArtilleryBlast.Diameter;
			Vector2 center = Projectile.Center;
			Projectile.width = size;
			Projectile.height = size;
			Projectile.Center = center;
			Projectile.timeLeft = (int)VisualLifetime;
		}

		public override bool? CanDamage() => Projectile.localAI[0] <= 2f ? null : false;

		public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
		{
			float nearestX = MathHelper.Clamp(Projectile.Center.X, targetHitbox.Left, targetHitbox.Right);
			float nearestY = MathHelper.Clamp(Projectile.Center.Y, targetHitbox.Top, targetHitbox.Bottom);
			return Vector2.DistanceSquared(Projectile.Center, new Vector2(nearestX, nearestY)) <= Radius * Radius;
		}

		public override void AI()
		{
			if (Projectile.localAI[0] == 0f)
			{
				if (Mode != 4 && !fieldCast)
					ArtilleryImpactVisuals.Spawn(Projectile);
				FiammettaVisuals.SpawnExplosionParticles(Projectile.Center, Radius, Mode, fieldCast);
				if (!Main.dedServ)
				{
					SoundEngine.PlaySound(SoundID.Item14 with
					{
						Volume = Mode == 4 ? 0.46f : Mode == 3 ? 0.96f : 0.78f,
						Pitch = Mode == 4 ? 0.24f : Mode == 3 ? -0.32f : -0.12f,
						PitchVariance = 0.09f,
						MaxInstances = 8
					}, Projectile.Center);
					if (Mode is 2 or 3)
						SoundEngine.PlaySound(SoundID.Item74 with
						{
							Volume = Mode == 3 ? 0.66f : 0.38f,
							Pitch = Mode == 3 ? -0.38f : -0.22f
						}, Projectile.Center);
					if (Mode == 3)
						SoundEngine.PlaySound(SoundID.DD2_ExplosiveTrapExplode with
						{
							Volume = 0.52f,
							Pitch = -0.28f,
							MaxInstances = 4
						}, Projectile.Center);

					}
            }
            float lightProgress = MathHelper.Clamp(Projectile.localAI[0] / VisualLifetime, 0f, 1f);
			Lighting.AddLight(Projectile.Center,
				new Vector3(1f, 0.22f, 0.035f) * (1f - lightProgress)
				* (Mode == 3 ? 1.65f : 1f));
			Projectile.localAI[0]++;
		}

		public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers)
		{
			// “你须偿还”的小内圈承担真正的高倍率；外圈仍保留大范围压制，但不会全屏吃满伤害。
			if (Mode == 3 && Vector2.Distance(target.Center, Projectile.Center) <= 62f)
				modifiers.SourceDamage *= 2.05f;
		}

		public override bool PreDraw(ref Microsoft.Xna.Framework.Color lightColor) => false;

		internal static int Spawn(IEntitySource source, Vector2 position, int damage, float knockback,
			int owner, int mode, int critChance)
		{
			int index = Projectile.NewProjectile(source, position, Vector2.Zero, ModContent.ProjectileType<FiammettaExplosion>(),
				damage, knockback, owner, mode);
			if (Main.projectile.IndexInRange(index))
				Main.projectile[index].CritChance = critChance;
			return index;
		}
	}

	/// <summary>
	/// 菲亚梅塔专用绘制库。爆炸 PNG 是灰度发光遮罩：代码负责红、橙、金三层着色，
	/// 原版 SharpTears 负责高速拖尾，因此没有任何灾厄素材或着色器依赖。
	/// </summary>
	internal static class FiammettaVisuals
    {
        internal static void SpawnExplosionParticles(Vector2 center, float radius, int mode, bool fieldCast = false)
        {
            if (Main.dedServ) return;
            int count = fieldCast ? 6 : mode == 3 ? 28 : 12;
            for (int i = 0; i < count; i++)
            {
                var ray = (i * MathHelper.TwoPi / count).ToRotationVector2();
                var dust = Dust.NewDustPerfect(center + ray * radius * .42f, i % 3 == 0 ? DustID.GoldFlame : DustID.Torch,
                    ray * Main.rand.NextFloat(1.8f, 5.4f) - Vector2.UnitY, 65, default, 1.45f);
                dust.noGravity = true;
            }
        }

        internal static void DrawExplosion(Vector2 worldPosition, float diameter, float progress, int mode)
        {
            int type = ProjectileID.DD2ExplosiveTrapT1Explosion;
            Main.instance.LoadProjectile(type);
            var tex = TextureAssets.Projectile[type].Value;
            int n = Math.Max(1, Main.projFrames[type]);
            var frame = tex.Frame(1, n, 0, Math.Clamp((int)(progress * n), 0, n - 1));
            Main.EntitySpriteDraw(tex, worldPosition - Main.screenPosition, frame, Color.White * (1 - progress),
                0, frame.Size() / 2, Math.Clamp(diameter / frame.Width, .4f, 1.15f), SpriteEffects.None);
        }
    }
}
