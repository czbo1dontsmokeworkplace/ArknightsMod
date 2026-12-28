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

	internal static void DrawCharge(Vector2 center, Vector2 direction, Color color, float opacity, bool heavy) {
		DrawBloom(center, new Vector2(36f, 32f), color, opacity * .28f);
		if (heavy) {
			Vector2 tip = center + direction * 25f;
			DrawLine(tip, tip + direction * 100f, 4f, Additive(color, opacity * .10f));
			DrawLine(tip, tip + direction * 54f, 1f, Additive(color, opacity * .55f));
		}
	}

	internal static void DrawMark(Vector2 center, Color energy, int age) {
		float pulse = .72f + .18f * MathF.Sin(age * .13f);
		DrawBloom(center, new Vector2(45, 52), energy, pulse * .32f);
		Vector2 top = center - new Vector2(0, 43);
		DrawLine(top + new Vector2(-7, 0), top + new Vector2(0, 5), 2f, Additive(energy, pulse));
		DrawLine(top + new Vector2(7, 0), top + new Vector2(0, 5), 2f, Additive(energy, pulse));
	}

	internal static void DrawGround(Projectile projectile, RosmontisAttack attack, float progress, float radius, Color lightColor) {
		bool basic = attack == RosmontisAttack.Basic;
		bool heavy = attack == RosmontisAttack.TerminalBlockade;
		Vector2 center = projectile.Center - Main.screenPosition;
		float age = progress * RosmontisProjectileExplosionInGround.Duration;
		float flash = MathHelper.Clamp(1f - progress * (basic ? 8f : 5f), 0, 1);
		if (basic)
			DrawBasicImpact(center, (projectile.ai[1] + MathHelper.PiOver2).ToRotationVector2(), radius, age, projectile.identity);
		else
			DrawBurst(projectile, progress, radius, EnergyColor(attack), ground: true, heavy: heavy);

		Texture2D rubble = ModContent.Request<Texture2D>(RosmontisProjectileBase.Art
			+ (heavy ? "RosmontisHeavyRubble" : "RosmontisImpactRubble")).Value;
		float rise = MathHelper.Clamp(progress * (basic ? 17f : 9f), 0, 1);
		float size = (heavy ? 1.25f : 1f) * (.74f + rise * .26f);
		Main.EntitySpriteDraw(rubble, center + new Vector2(0, 4f - rise * 5f), null,
			Color.Lerp(lightColor, Color.White, .28f + .45f * flash) * MathHelper.SmoothStep(1f, 0f, progress),
			0f, new Vector2(rubble.Width * .5f, rubble.Height * .72f), size, SpriteEffects.None);

		if (basic)
			DrawBasicDebris(center, lightColor, age, projectile.identity);
		else
			DrawFragments(center, progress, lightColor, projectile.identity, heavy ? 15 : 7, heavy ? 1.7f : 1f, false);
	}

	private static void DrawBasicImpact(Vector2 contact, Vector2 incoming, float radius, float age, int seed) {
		const float impulseTime = 10f;
		if (age >= impulseTime)
			return;

		float t = age / impulseTime;
		float spread = 1f - MathF.Pow(1f - t, 3f);
		float flash = MathF.Pow(MathF.Max(0f, 1f - age / 6f), 1.6f);
		float pressure = (1f - t) * (1f - t);
		float column = MathF.Pow(MathF.Max(0f, 1f - age / 7f), 1.6f);
		Color cold = new(115, 218, 253);
		Color pale = new(220, 250, 255);
		Texture2D lance = ModContent.Request<Texture2D>("ArknightsMod/Content/Textures/CoreCasters/EnergyLance").Value;
		Texture2D wedges = ModContent.Request<Texture2D>("ArknightsMod/Content/Textures/Vector/PressureFlash").Value;
		Texture2D core = ModContent.Request<Texture2D>("ArknightsMod/Content/Textures/Vector/ImpactFlare").Value;

		// The falling blade leaves a short backlit streak aligned to the actual contact angle.
		float axis = incoming.ToRotation() - MathHelper.PiOver2;
		Vector2 columnSize = new Vector2(radius * .94f, radius * MathHelper.Lerp(2.65f, 2.06f, t));
		Vector2 columnCenter = contact - incoming * (columnSize.Y * .5f - 5f);
		Main.EntitySpriteDraw(lance, columnCenter, null, Additive(cold, column * .82f), axis,
			lance.Size() * .5f, columnSize / lance.Size(), SpriteEffects.None);
		Main.EntitySpriteDraw(lance, columnCenter + incoming * 6f, null, Additive(Color.White, flash * .96f), axis,
			lance.Size() * .5f, columnSize * new Vector2(.47f, .82f) / lance.Size(), SpriteEffects.None);
		DrawBloom(contact - Vector2.UnitY * 7f, new Vector2(radius * 2.7f, radius * .96f), cold, pressure * .34f);

		// Two broad sheets lead the ground burst; smaller wedges break off at unequal heights.
		int frameHeight = wedges.Height / 4;
		Vector2 wedgeSize = new(wedges.Width, frameHeight);
		for (int i = 0; i < 8; i++) {
			bool lead = i is 0 or 7;
			float heading = MathHelper.Pi + MathHelper.Pi * (i + .37f) / 7.74f
				+ (Variation(seed, i + 17) - .5f) * (lead ? .12f : .36f);
			Vector2 direction = heading.ToRotationVector2();
			float variation = .76f + Variation(seed, i + 51) * .49f;
			Vector2 point = contact + direction * (radius * (.26f + spread * (lead ? .91f : .65f)) * variation)
				- Vector2.UnitY * (lead ? 6f : 9f);
			Vector2 size = (lead ? new Vector2(1.78f, .83f) : new Vector2(1.04f, .43f))
				* (radius * (.82f + spread * .36f) * variation);
			int frame = (seed + i) & 3;
			Rectangle source = new(0, frameHeight * frame, wedges.Width, frameHeight);
			float angle = heading - MathHelper.Pi;
			Main.EntitySpriteDraw(wedges, point, source, Additive(cold, pressure * (lead ? .85f : .68f)), angle,
				wedgeSize * .5f, size / wedgeSize, SpriteEffects.None);
			Main.EntitySpriteDraw(wedges, point - direction * (lead ? 4f : 3f), source, Additive(pale, pressure * .9f),
				angle, wedgeSize * .5f, size * new Vector2(.84f, .70f) / wedgeSize, SpriteEffects.None);
		}

		Vector2 focus = contact - Vector2.UnitY * 9f - incoming * 10f;
		Vector2 coreSize = new(radius * (1.64f + .85f * spread), radius * (1.56f + .32f * spread));
		DrawBloom(focus, coreSize * new Vector2(.94f, .72f), pale, flash * .85f);

		Main.EntitySpriteDraw(core, focus, null, Additive(pale, pressure * .9f), 0f, core.Size() * .5f,
			coreSize / core.Size(), SpriteEffects.None);
		Main.EntitySpriteDraw(core, focus, null, Additive(Color.White, flash), .32f, core.Size() * .5f,
			coreSize * .73f / core.Size(), SpriteEffects.None);
	}

	private static void DrawBasicDebris(Vector2 contact, Color lightColor, float age, int seed) {
		if (age >= 22f)
			return;

		Texture2D stones = ModContent.Request<Texture2D>(RosmontisProjectileBase.Art + "RosmontisStoneFragments").Value;
		float fade = MathHelper.Clamp((22f - age) / 8f, 0f, 1f);
		for (int i = 0; i < 9; i++) {
			float heading = MathHelper.Pi + MathHelper.Pi * (i + .35f + Variation(seed, i * 4) * .4f) / 9f;
			float velocity = 3.9f + 3.4f * Variation(seed, i * 4 + 1);
			Vector2 offset = heading.ToRotationVector2() * velocity * (age + .8f) + Vector2.UnitY * (.27f * age * age - 4f);
			if (offset.Y > 1f)
				continue;

			float size = .62f + .49f * Variation(seed, i * 4 + 2);
			float spin = (Variation(seed, i * 4 + 3) - .5f) * age * .25f;
			Rectangle source = new(0, (i & 1) * 14, 14, 14);
			Color tint = Color.Lerp(new Color(155, 180, 190), lightColor, .30f);
			Main.EntitySpriteDraw(stones, contact + offset, source, tint * fade, spin, new Vector2(7f), size, SpriteEffects.None);
		}
	}

	internal static void DrawAir(Projectile projectile, float progress, float radius) {
		Vector2 center = projectile.Center - Main.screenPosition;
		Color energy = EnergyColor(RosmontisAttack.MarkSword);
		DrawBurst(projectile, progress, radius, energy, ground: false, heavy: false);
		DrawFragments(center, progress, Color.White, projectile.identity, 8, 1f, true);
	}

	private static void DrawFragments(Vector2 center, float progress, Color lightColor, int seed, int count, float scale, bool air) {
		Texture2D stones = ModContent.Request<Texture2D>(RosmontisProjectileBase.Art + "RosmontisStoneFragments").Value;
		float fade = 1f - MathHelper.SmoothStep(0f, 1f, progress);
		float age = progress * 25f;
		for (int i = 0; i < count; i++) {
			float angle = (air ? 0f : MathHelper.Pi) + (air ? MathHelper.TwoPi : MathHelper.Pi) * (i + .75f * Variation(seed, i * 3)) / count;
			Vector2 velocity = angle.ToRotationVector2() * (1.6f + 2.8f * Variation(seed, i * 3 + 1)) * scale;
			Vector2 offset = velocity * age + Vector2.UnitY * (.052f * age * age);
			Vector2 at = center + offset;
			if (!air && offset.Y > 4f)
				continue;

			float spin = 5f * (Variation(seed, i * 3 + 2) - .5f) * progress;
			Rectangle frame = new(0, i % 2 * 14, 14, 14);
			Main.EntitySpriteDraw(stones, at, frame, Color.Lerp(lightColor, Color.White, .38f) * fade,
				spin, new Vector2(7), (.48f + .37f * Variation(seed, i)) * scale, SpriteEffects.None);
		}
	}

	private static void DrawBurst(Projectile projectile, float progress, float radius, Color energy, bool ground, bool heavy) {
		float remaining = 1f - progress;
		float expansion = 1f - remaining * remaining * remaining;
		float flash = MathF.Pow(MathF.Max(0f, 1f - progress * 4f), 2f);
		float blastFade = MathF.Pow(remaining, 1.7f);
		float sweep = radius * MathHelper.Lerp(.24f, .81f, expansion);
		Vector2 worldCenter = projectile.Center;
		int seed = projectile.identity;
		int clouds = heavy ? 7 : 5;

		// The same soft smoke atlas used by the mod's layered flame blasts.
		Texture2D smoke = ModContent.Request<Texture2D>("ArknightsMod/Content/Textures/HelldiverExplosions/SmokePuffs").Value;
		float opacity = MathF.Sin(MathHelper.Pi * MathHelper.Lerp(.07f, 1f, progress));
		Color smokeColor = Color.Lerp(new Color(78, 89, 113), energy, .32f);
		for (int i = 0; i < clouds; i++) {
			float offset = .23f + Variation(seed, i * 3) * .49f;
			float heading = (ground ? MathHelper.Pi : 0f)
				+ (ground ? MathHelper.Pi : MathHelper.TwoPi) * (i + offset) / clouds;
			Vector2 drift = heading.ToRotationVector2() * sweep;
			float size = radius * MathHelper.Lerp(.65f, 1.05f, expansion) * (.8f + offset * .38f);
			Vector2 position = worldCenter + drift * new Vector2(1f, .50f) - Main.screenPosition;
			if (ground)
				position.Y -= size * .34f + radius * progress * .10f;
			int frame = (seed + i) & 3;
			Rectangle source = new(0, frame * smoke.Width, smoke.Width, smoke.Width);
			float rotation = (Variation(seed, i * 3 + 1) - .5f) * (1f + progress);
			Vector2 scale = new Vector2(1.04f, ground ? .81f : .94f) * (size / smoke.Width);
			Main.EntitySpriteDraw(smoke, position, source, smokeColor * (opacity * (heavy ? .85f : .72f)),
				rotation, new Vector2(smoke.Width * .5f), scale, SpriteEffects.None);
			if (i % 2 == 0)
				Main.EntitySpriteDraw(smoke, position, source, Additive(energy, blastFade * .24f),
					rotation, new Vector2(smoke.Width * .5f), scale * .92f, SpriteEffects.None);
		}

		// Mostima's textured blast face and pale core, compressed vertically for ground impacts.
		float sizeFactor = heavy ? 1f : .91f;
		Vector2 bodySize = new Vector2(3.38f, ground ? 2.42f : 3.38f)
			* (radius * sizeFactor * MathHelper.Lerp(.36f, 1f, expansion));
		Vector2 body = worldCenter - Vector2.UnitY * (ground ? bodySize.Y * .26f : radius * progress * .13f);
		Vector2 flashCenter = worldCenter - Vector2.UnitY * (ground ? radius * .23f : 0f);
		float angle = (Variation(seed, 31) - .5f) * .72f + progress * .37f;
		Color accent = Color.Lerp(energy, new Color(208, 235, 255), .52f);
		float strength = blastFade * (heavy ? 1f : .76f);

		using (SpreadArtsMaterial.Begin()) {
			SpreadArtsMaterial.Sprite("ChargeBloom", body, bodySize * .65f, Additive(energy, strength * .37f));
			SpreadArtsMaterial.Sprite("ImpactPetals", body, bodySize, Additive(energy, strength * .69f), angle);
			SpreadArtsMaterial.Sprite("ImpactPetals", body, bodySize * .76f, Additive(accent, strength * .48f), -angle - .49f);
			SpreadArtsMaterial.Sprite("ChargeBloom", flashCenter, new Vector2(radius * 1.22f, radius * (ground ? .77f : 1.22f)),
				Additive(accent, strength * .45f));
			if (flash > 0f)
				SpreadArtsMaterial.Sprite("ChargeBloom", flashCenter, new Vector2(radius * .78f, radius * (ground ? .54f : .78f)),
					Additive(Color.White, flash * .92f));
		}
	}

	private static void DrawBloom(Vector2 center, Vector2 size, Color energy, float opacity) {
		Texture2D bloom = ModContent.Request<Texture2D>("ArknightsMod/Content/Textures/ShpcEnergy/BloomCircle").Value;
		Main.EntitySpriteDraw(bloom, center, null, Additive(energy, opacity), 0f, bloom.Size() * .5f,
			size / bloom.Size(), SpriteEffects.None);
	}

	private static void DrawLine(Vector2 from, Vector2 to, float width, Color color) {
		Vector2 delta = to - from;
		Texture2D pixel = TextureAssets.MagicPixel.Value;
		Main.EntitySpriteDraw(pixel, from, new Rectangle(0, 0, 1, 1), color, delta.ToRotation(), new Vector2(0, .5f),
			new Vector2(delta.Length() + .6f, width), SpriteEffects.None);
	}

	private static float Variation(int seed, int index) {
		uint hash = unchecked((uint)(seed * 1140671485 + index * 12820163));
		hash ^= hash >> 16;
		hash *= 0x7feb352d;
		return (hash & 1023) / 1023f;
	}
}
