using System;
using ArknightsMod.Common.VisualEffects;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.Sniper.Rosmontis;

internal static class RosmontisImpactVisuals
{
	internal static Color EnergyColor(RosmontisAttack attack) => attack switch {
		RosmontisAttack.ExpandingMind => new Color(152, 230, 255),
		RosmontisAttack.TerminalBlockade => new Color(81, 204, 255),
		RosmontisAttack.MarkedVolley or RosmontisAttack.MarkSword => new Color(130, 171, 255),
		_ => new Color(82, 192, 228)
	};

	internal static Color Additive(Color color, float strength) =>
		new Color(color.R, color.G, color.B, 0) * MathHelper.Clamp(strength, 0, 1);

	internal static float WaveReach(float progress) => MathHelper.SmoothStep(.22f, 1f, MathHelper.Clamp(progress / .60f, 0, 1));

	internal static bool IntersectsWave(Vector2 center, float radius, Rectangle target) {
		Vector2 nearest = Vector2.Clamp(center, new Vector2(target.Left, target.Top), new Vector2(target.Right, target.Bottom));
		return Vector2.DistanceSquared(center, nearest) <= radius * radius;
	}

	internal static void PlayImpact(Vector2 center, RosmontisAttack attack, bool air) {
		if (air) {
			SoundEngine.PlaySound(SoundID.Item93 with { Volume = .34f, Pitch = .27f, MaxInstances = 3 }, center);
			return;
		}

		bool heavy = attack == RosmontisAttack.TerminalBlockade;
		SoundEngine.PlaySound(SoundID.Item14 with { Volume = heavy ? .52f : .27f, Pitch = heavy ? -.2f : .38f, MaxInstances = 3 }, center);
	}

	internal static void DrawCharge(Vector2 center, Vector2 direction, Color color, float opacity, bool heavy) { if (opacity > 0) global::ArknightsMod.Content.Projectiles.ClassicWeaponVisuals.DustAt(center, color, 1); }

	internal static void DrawMark(Vector2 center, Color energy, int age) { if (age % 15 == 0) global::ArknightsMod.Content.Projectiles.ClassicWeaponVisuals.DustAt(center, energy, 1); }

	internal static void DrawGround(Projectile projectile, RosmontisAttack attack, float progress, float radius, Color lightColor) { if (progress < .035f) global::ArknightsMod.Content.Projectiles.ClassicWeaponVisuals.DustAt(projectile.Center, EnergyColor(attack), 6); }

	internal static void DrawAir(Projectile projectile, float progress, float radius) { if (progress < .035f) global::ArknightsMod.Content.Projectiles.ClassicWeaponVisuals.DustAt(projectile.Center, Color.LightBlue, 4); }
}
