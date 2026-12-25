using Microsoft.Xna.Framework;
using System;
using Terraria;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Items.Armor.SetVisuals;

internal readonly partial struct SetLight
{
	private void DoubleHeal() {
		Color c = Hex(0x78ffa6);
		if (back) { Glow(-4, 6, c, 46, .34f * Strength); return; }
		for (int j = 0; j < 2; j++) {
			float f = Frac(.65f * t + j * .32f), x = 22 * f - 12 + (j == 0 ? 3 : -4), y = 17 - f * 24;
			float a = Envelope(f) * Strength;
			Line(x - 6, y + 6, x, y, c, a * .63f);
			Cross(x, y, c, a, j == 0 ? 7 : 5);
		}
	}

	private void Petals() {
		if (back) { Drift(Hex(0x9dff93), 6, Strength, 21, .43f, -6); return; }
		float x = -15, y = 3 + 4 * Sin(t * 2);
		for (int i = 0; i < 5; i++) {
			float a = t * 1.6f + i * Tau / 5;
			Mark(x + 5 * Cos(a), y + 5 * Sin(a), 5, 3, Hex(0xffb9df), Strength, a);
		}
		Glow(x, y, Hex(0xff9fdf), 21, Strength * .62f);
		Cross(x, y, Hex(0xa2ff77), Strength);
	}

	private void Catalyst() {
		bool companion = p.ownedProjectileCounts[ModContent.ProjectileType<Projectiles.Medic.Kaltsit.Mon3tr>()] > 0;
		Color c = companion ? Hex(0x6bffbb) : Hex(0xa3cbe3);
		if (back) {
			for (int j = 0; j < 3; j++) {
				float x = 14 + 5 * j, y = 9 - 7 * j + Sin(3 * t + j) * 2;
				Mark(x, y, 6, 11 - j, Hex(0x13232c), Strength, .35f);
				Mark(x - 1, y, 1, 9 - j, c, Strength, .35f);
				Glow(x, y, c, 18, Strength * .65f);
			}
		}
		else {
			float f = Frac(.58f * t);
			Mark(15, 13 - 25 * f, 11, 1, c, Strength * Envelope(f));
			if (companion)
				Cross(-12, 8, c, Strength, 5);
		}
	}

	private void Blood() {
		float a = Life < .5f ? .97f : Strength;
		if (back) {
			for (int s = -1; s <= 1; s += 2) {
				float y = -1 + 4 * Sin(t * 6);
				Line(s * 10, 4, s * 18, y, Hex(0x420e2b), a, 4);
				Line(s * 18, y, s * 26, y - 1, Hex(0xcd173a), a, 2);
				Mark(s * 21, y + 2, 4, 4, Hex(0x731735), a, .75f);
			}
			return;
		}
		for (int j = 0; j < 5; j++) {
			float f = Frac(t * .76f + j * .2f), x = 16 * Cos(f * 4 + j * 3), y = -9 + 26 * f;
			Mark(x, y, 4, 4, Hex(0x700f20), a * Envelope(f), .785f);
			Mark(x, y - 2, 2, 4, Hex(0xff4152), a * Envelope(f));
			Glow(x, y, Hex(0xff1823), 15, a * Envelope(f));
		}
	}
}