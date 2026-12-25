using Microsoft.Xna.Framework;
using System;
using Terraria;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Items.Armor.SetVisuals;

internal readonly partial struct SetLight
{
	private void Resonance() {
		int mines = p.ownedProjectileCounts[ModContent.ProjectileType<Projectiles.Specialist.Dorothy.DorothyMine>()];
		Color gold = Hex(0xffd36a);
		if (back) {
			for (int i = 0; i < 2; i++) {
				float f = Frac(.8f * t + i * .5f);
				Arc(0, 15, 13 + f * 18, 4 + f * 5, 0, Tau, gold, Strength * (1 - f), 13, 1.6f);
			}
		}
		else {
			for (int i = 0; i < Math.Min(5, mines); i++) {
				float r = t * 1.9f + i * Tau / Math.Max(1, mines);
				Shard(20 * Cos(r), 8 + 7 * Sin(r), gold, .93f, 4);
			}
			Drift(Hex(0xffeeb3), 4, Strength, 18, .6f, -5);
		}
	}

	private void Veil() {
		// ManticoreSetPlayer fades the completed draw list, including these marks.
		var cloak = p.GetModPlayer<Specialist.Manticore.ManticoreSetPlayer>();
		// Stealthed is already true on tick one. Only hide our marks when
		// the 150-tick visual fade has actually completed.
		if (cloak.Transparency >= Specialist.Manticore.ManticoreStealthState.MaxTransparency)
			return;
		float grow = cloak.Transparency / 255f;
		if (back) {
			for (int j = 0; j < 9; j++) {
				float a = 1.5f + j * .41f + Sin(t * 3) * .18f;
				float x = -11 + 12 * Cos(a), y = 2 + 15 * Sin(a);
				Mark(x, y, 6 - j * .28f, 4, Hex(0x331d4f), Strength, a);
				Mark(x, y - 2, 4, 1, Hex(0xc59af3), .76f, a);
				if (j == 8)
					Star(x, y, Hex(0xea9dff), .8f);
			}
		}
		else {
			for (int i = 0; i < 5; i++) {
				float f = Frac(t * .7f + i * .37f);
				Mark(18 * Sin(i * 3 + f), 18 - 39 * f, 3 + grow * 8, 2, Hex(0xc494e5), Envelope(f) * Strength);
			}
		}
	}

	private void Jellyfish() {
		Color c = Hex(0x65d7ff);
		if (!back) {
			Arc(0, 15, 22, 5, t * 2, 3, c, Strength, 12);
			Drift(Hex(0xb194ff), 5, Strength, 18, .42f);
			return;
		}
		float x = -18, y = -5 + 4 * Sin(t * 3), r = 7 + 2 * Sin(t * 3);
		Arc(x, y, r, 7, 3.14f, 3.14f, c, Strength, 10, 2);
		Mark(x, y, 1.8f * r, 2, Hex(0xc8acff), Strength);
		Glow(x, y, c, 25, Strength);
		for (int j = -1; j <= 1; j++) {
			float ox = x + 4 * j;
			for (int i = 1; i <= 5; i++) {
				float nx = x + 4 * j + 3 * Sin(t * 4 + j - i);
				Line(ox, y + (i - 1) * 3, nx, y + i * 3, c, Strength * (1 - i * .11f));
				ox = nx;
			}
		}
	}

	private void Mask() {
		bool substitute = p.GetModPlayer<Specialist.Mortis.MortisSetPlayer>().IsSubstitute;
		Color c = substitute ? Hex(0xff5a70) : Hex(0x64e5c6);
		if (back) {
			for (int s = -1; s <= 1; s += 2)
				Line(s * 16, -23, s * (12 + 5 * Sin(3 * t + s)), 11, c, .72f * Strength);
		}
		else {
			float x = (substitute ? 17 : -17) + 3 * Sin(t * 2), y = -5 + 4 * Cos(t * 2);
			Glow(x, y, c, 29, Strength * .89f);
			Mark(x, y, 9, 7, Ink, .9f);
			Mark(x, y + 3, 6, 4, Ink, .87f, .78f);
			Mark(x, y - 2, 8, 2, c, .97f);
			for (int s = -1; s <= 1; s += 2)
				Mark(x + s * 2, y, 3, 1, Snow, .9f, -.32f * s);
		}
	}

	private void RainSwords() {
		if (!back) { Drift(Hex(0x88b6ff), 7, Strength, 21, .86f, 10, true); return; }
		for (int i = 0; i < 4; i++) {
			float f = Frac(t * .72f + i * .25f), x = (i % 2 == 0 ? 1 : -1) * (16 + 5 * (i / 2)), y = -20 + 33 * f;
			float a = Strength * Envelope(f);
			Mark(x, y, 3, 19, Hex(0x10255d), a, .22f);
			Mark(x + 1, y, 1, 17, Hex(0x659aff), a, .22f);
			Mark(x + 1, y - 6, 7, 1, Snow, a, .22f);
			Glow(x, y + 6, Hex(0x4f82ff), 17, a);
		}
	}
}
