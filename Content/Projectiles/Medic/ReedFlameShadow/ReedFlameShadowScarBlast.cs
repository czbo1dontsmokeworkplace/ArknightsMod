using ArknightsMod.Content.Items.Weapons.Medic.ReedFlameShadow;
using Microsoft.Xna.Framework;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.Medic.ReedFlameShadow
{
	/// <summary>
	/// 三技能「生命火种」：带灼痕的敌人死亡时的 320px 爆炸表现（纯视觉，不参与任何伤害）。
	/// 伤害在 <see cref="ReedFlameShadowScarGlobalNPC.OnKill"/> 里由服务器/单机结算，
	/// 这个弹幕只负责画一圈扩张的火环 + 撒火星。
	/// </summary>
	public class ReedFlameShadowScarBlast : ModProjectile
	{
		private const int Lifetime = 24;
		private const float StartRadius = 36f;

		public override string Texture => ReedFlameVisuals.Folder + "circle_04";

		public override void SetDefaults()
		{
			Projectile.width = 1;
			Projectile.height = 1;
			Projectile.friendly = false;
			Projectile.hostile = false;
			Projectile.tileCollide = false;
			Projectile.ignoreWater = true;
			Projectile.penetrate = -1;
			Projectile.timeLeft = Lifetime;
			Projectile.netImportant = true;
		}

		/// <summary>由服务器/单机生成（生成后自动同步到各客户端），纯表现、不结算伤害。</summary>
		public static void Spawn(Vector2 center, int owner)
		{
			if (Main.netMode == NetmodeID.MultiplayerClient)
				return;

			// 专用服务器上 Main.myPlayer 没有意义，用"施加灼痕的玩家"当归属；拿不到就给无主编号
			if (owner < 0 || owner >= Main.maxPlayers)
				owner = Main.maxPlayers;

			Projectile.NewProjectile(new EntitySource_Misc("ReedFlameShadowScarBlast"), center, Vector2.Zero,
				ModContent.ProjectileType<ReedFlameShadowScarBlast>(), 0, 0f, owner);
		}

		public override bool ShouldUpdatePosition() => false;

		public override void OnSpawn(IEntitySource source)
		{
			if (Main.dedServ)
				return;

			SoundEngine.PlaySound(SoundID.Item14 with { Volume = 0.55f, Pitch = 0.15f }, Projectile.Center);
		}

		public override void AI()
		{
			Lighting.AddLight(Projectile.Center, 1.1f, 0.45f, 0.16f);

			if (Main.dedServ)
				return;

			// 环上撒火星：越接近成形越往外
			float progress = Progress;
			float radius = CurrentRadius(progress);
			int count = progress < 0.5f ? 4 : 2;

			for (int i = 0; i < count; i++) {
				Vector2 dir = Main.rand.NextVector2Unit();
				Dust dust = Dust.NewDustPerfect(
					Projectile.Center + dir * radius * Main.rand.NextFloat(0.75f, 1f),
					Main.rand.NextBool(3) ? DustID.GoldFlame : DustID.Torch,
					dir * Main.rand.NextFloat(0.5f, 2.5f), 100, default, Main.rand.NextFloat(0.9f, 1.6f));
				dust.noGravity = true;
			}
		}

		private float Progress => 1f - Projectile.timeLeft / (float)Lifetime;

		private static float Ease(float t) => 1f - MathF.Pow(1f - t, 3f);

		private static float CurrentRadius(float progress) =>
			MathHelper.Lerp(StartRadius, ReedFlameShadowScarGlobalNPC.BlastRadius, Ease(progress));

		public override bool PreDraw(ref Color lightColor)
		{
			if (Main.dedServ)
				return false;

			float progress = Progress;
			float radius = CurrentRadius(progress);
			float fade = 1f - progress;
			Vector2 at = Projectile.Center;
			// reed2_debuff_boom_01 uses the ray_32 ring, smoke and stone fragments.
			ReedFlameVisuals.Sprite("circle_04", at, new Vector2(radius * 2.2f),
				ReedFlameVisuals.Flame, fade, progress * .45f);
			ReedFlameVisuals.Sprite("circle_01", at, new Vector2(radius * 1.5f, radius * .75f),
				Color.White, fade * .78f, additive: false);
			ReedFlameVisuals.Sprite("smoke_03_ab_ZT", at, new Vector2(radius * 1.85f),
				new Color(137, 72, 48), fade * .68f, -progress, additive: false);
			for (int i = 0; i < 7; i++) {
				float angle = Projectile.identity + i * 2.4f;
				Vector2 debris = at + angle.ToRotationVector2() * (radius * (.42f + .08f * (i % 5)));
				ReedFlameVisuals.Sprite("stone_06_ab", debris, new Vector2(8f + i), Color.White,
					fade, angle + progress * 5f, additive: false);
			}
			return false;
		}
	}
}
