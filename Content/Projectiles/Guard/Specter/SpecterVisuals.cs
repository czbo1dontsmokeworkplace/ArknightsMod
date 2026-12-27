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

namespace ArknightsMod.Content.Projectiles.Guard.Specter
{
	/// <summary>
	/// 幽灵鲨专用视觉：以冷白骨光和深海蓝作底，二技能才让暗红压过蓝色。
	/// 粒子主体使用项目自定义 DefaultParticle，原版 Dust 只做少量机械火星。
	/// </summary>
	internal static class SpecterVisuals
	{
		internal static SoundStyle MotorSound =>
			ContentSamples.ItemsByType[ItemID.SawtoothShark].UseSound ?? SoundID.Item22;

		internal static void DrawSawCurrent(Vector2 handWorld, Vector2 tipWorld, float spool,
			float chainPhase, int skillMode) { return; }

		internal static void DrawFrenzyAura(Vector2 worldCenter, float rotation, float opacity) { return; }

		internal static void SpawnSawMotes(Vector2 position, Vector2 tangent, int skillMode,
			float intensity, int count) { if (Main.rand.NextBool(4)) global::ArknightsMod.Content.Projectiles.ClassicWeaponVisuals.DustAt(position, new Color(120, 185, 220), 1); }

		internal static void SpawnImpactBurst(Vector2 position, Vector2 attackDirection, int skillMode) { global::ArknightsMod.Content.Projectiles.ClassicWeaponVisuals.DustAt(position, new Color(135, 180, 215), 4); }

		internal static void SpawnSkillActivation(Vector2 center, bool frenzy) { global::ArknightsMod.Content.Projectiles.ClassicWeaponVisuals.DustAt(center, frenzy ? Color.IndianRed : Color.LightBlue, 6); }

		internal static void SpawnFrenzyMotes(Vector2 center, int count) { if (Main.rand.NextBool(4)) global::ArknightsMod.Content.Projectiles.ClassicWeaponVisuals.DustAt(center, Color.IndianRed, 1); }

		internal static void SpawnRefusalBurst(Vector2 center) { global::ArknightsMod.Content.Projectiles.ClassicWeaponVisuals.DustAt(center, Color.IndianRed, 5); }

		internal static void SpawnFrenzyCollapse(Vector2 center) { global::ArknightsMod.Content.Projectiles.ClassicWeaponVisuals.DustAt(center, Color.LightBlue, 4); }

		internal static void SpawnExhaustionMotes(Player player, int timeLeft) { if (timeLeft % 15 == 0) global::ArknightsMod.Content.Projectiles.ClassicWeaponVisuals.DustAt(player.Center, Color.LightBlue, 1); }

		internal static void AddShake(Player player, int time, float strength) { return; }
	}
}
