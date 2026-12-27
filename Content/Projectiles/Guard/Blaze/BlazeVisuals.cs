using ArknightsMod.Common.Particle.T;
using System;
using ArknightsMod.Common.Particle;
using ArknightsMod.Common.VisualEffects;
using ArknightsMod.Content.Projectiles.BasePROJ;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.Guard.Blaze
{
	/// <summary>
	/// 煌链锯专用的程序化视觉层。所有颜色都保留有效 Alpha；调用 Draw* 前需要已经切到 Additive。
	/// </summary>
	internal static class BlazeVisuals
	{
		private static readonly Rectangle PixelSource = new(0, 0, 1, 1);

		internal static SoundStyle ButcherMotorSound =>
			ContentSamples.ItemsByType[ItemID.ButchersChainsaw].UseSound ?? SoundID.Item22;

		internal static void DrawBladeHeat(Vector2 handWorld, Vector2 tipWorld, float heat,
			float chainPhase, float opacity = 1f, bool extended = false) { return; }

		internal static void DrawBurstTextures(Vector2 worldCenter, float progress,
			float rotation, bool finalBurst) { return; }

		internal static void DrawScarletTears(Vector2 worldCenter, float rotation, float scale, float opacity) { return; }

		internal static void DrawRing(Vector2 worldCenter, float radius, float width, Color color,
			float opacity, int segments = 48, float rotation = 0f) { return; }

		internal static void DrawRadialRays(Vector2 worldCenter, float innerRadius, float outerRadius,
			int rayCount, float width, Color color, float opacity, float rotation) { return; }

		internal static void SpawnMetalSparks(Vector2 position, Vector2 tangent, int count,
			float heat = 0.35f, float speed = 5f) { global::ArknightsMod.Content.Projectiles.ClassicWeaponVisuals.DustAt(position, new Color(255, 155, 70), Math.Min(count, 4)); }

		// Rework: hard metal contact sparks for chainsaw hits. Orange-yellow stars with a few red slanted chips.
		internal static void SpawnContactSparks(Vector2 position, Vector2 direction, bool strong) { global::ArknightsMod.Content.Projectiles.ClassicWeaponVisuals.DustAt(position, new Color(255, 155, 70), 3); }

		internal static void SpawnHeatMotes(Vector2 position, int count, float heat, float radius) { if (Main.rand.NextBool(4)) global::ArknightsMod.Content.Projectiles.ClassicWeaponVisuals.DustAt(position, new Color(255, 130, 55), 1); }

		internal static void SpawnImpactBurst(Vector2 position, Vector2 attackDirection, bool heavy,
			float heat) { global::ArknightsMod.Content.Projectiles.ClassicWeaponVisuals.DustAt(position, new Color(255, 120, 40), heavy ? 6 : 3); }

		internal static void AddImpactShake(Player player, int time, float strength) { return; }

		internal static void AddShake(Player player, int time, float strength) { return; }
	}
}
