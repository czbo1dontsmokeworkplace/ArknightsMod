using Microsoft.Xna.Framework;
using System;
using Terraria;

namespace ArknightsMod.Content.Items.Armor.SetVisuals;

internal readonly partial struct SetLight
{
	private void HexSmoke() {
		bool night = !Main.dayTime;
		float a = night ? .98f : Strength * .8f;
		if (back) {
			for (int i = 0; i < 7; i++) {
				float f = Frac(.68f * t + i * .151f), x = 16 * Sin(i * 11 + 2 * f), y = 16 - f * 39;
				Mark(x, y, 5 + 6 * f, 6 + 6 * f, Hex(0x360f32), a * Envelope(f) * .8f, f + i);
				Glow(x, y, Hex(0xe42c5d), 25, a * Envelope(f) * .56f);
			}
		}
		else {
			Drift(Hex(0xff6774), night ? 9 : 4, a, 18, .78f);
			if (night)
				Star(13, -6, Hex(0xff394a), .83f, 3.6f);
		}
	}

	private void Clockwork() {
		Color blue = Hex(0x5ab8ff), brass = Hex(0xffd078);
		if (back) {
			float r = 19 + power * 5;
			Glow(0, 0, Hex(0x238aff), 76, .38f * Strength);
			Arc(0, -4, r, r, t * .44f, 4.6f, blue, Strength, 23, 1.5f);
			if (power > .01f) {
				Arc(0, -4, r + 2, r + 2, MathF.PI, MathF.PI, brass, .84f * power, 16, 2);
				Star(0, -6 - r, Hex(0xffefad), power, 4);
			}
			Arc(0, -4, r - 3, r - 3, -t * .71f, 3.2f, Hex(0x3353c9), Strength, 16, 2);
			for (int i = 0; i < 12; i++) {
				float a = i * Tau / 12;
				Mark(Cos(a) * r, -4 + Sin(a) * r, i % 3 == 0 ? 5 : 3, 1.6f, i % 3 == 0 ? brass : Snow, Strength, a);
			}
			float b = MathF.Floor(t * 3) * Tau / 12;
			Line(0, -4, r * Cos(b), -4 + r * Sin(b), brass, Strength, 1.5f);
			Line(0, -4, 17 * Cos(t), -4 + 17 * Sin(t), Snow, Strength);
		}
		else
			Star(0, 16, brass, Strength * (.42f + .58f * Wave(t * 6)), 3);
	}

	private void Chimera() {
		Color c = Hex(0xb282ff);
		if (!back) {
			for (int i = 0; i < 4; i++) {
				float a = Frac(t * .84f + i * .25f);
				Shard(-14 + 27 * a, 14 - 10 * a, c, Strength * Envelope(a), 3);
			}
			return;
		}
		for (int s = -1; s <= 1; s += 2) {
			float x = s * (15 + 5 * power), y = 3 * Sin(t * 4 + s);
			Glow(x, y, c, 35, .68f * Strength);
			for (int j = 0; j < 3; j++) {
				float a = t * 2.8f + s * j * Tau / 3;
				Mark(x + 6 * Cos(a), y + 8 * Sin(a), 3, 9, Hex(0x290f45), Strength, a + .5f);
				Mark(x + 7 * Cos(a), y + 8 * Sin(a), 1, 7, Hex(0xe6caff), Strength, a + .5f);
			}
			Star(x, y, Hex(0xffbe6a), Strength);
		}
	}

	private void Lattice() {
		Color c = Hex(0xce88ff);
		if (back) {
			for (int i = 0; i < 2; i++) {
				float a = t * (i == 0 ? 2 : -2);
				Arc(0, 4, 22, 14, a, 4.5f, i == 0 ? c : Hex(0x725fff), Strength, 15, 2);
				Shard(22 * Cos(a + 4.5f), 4 + 14 * Sin(a + 4.5f), c, Strength, 4);
			}
		}
		else {
			float x = 17 + 3 * Cos(t * 3), y = 3 + 4 * Sin(t * 3);
			Arc(x, y, 5, 5, t * 3, 5, Hex(0x67269e), Strength, 8, 2);
			Star(x, y, Hex(0xffaef4), Strength, 3.6f);
		}
	}

	private void Cinders() {
		if (back) {
			for (int i = 0; i < 4; i++) {
				float u = Frac(t * .9f + i * .25f), x = -19 + 38 * u;
				float y = 18 - 27 * Envelope(u);
				Mark(x, y, 4, 7, Hex(0xea4b14), Strength, -.4f);
				Glow(x, y, Hex(0xff751c), 20, Strength);
				Mark(x, y + 1, 2, 4, Hex(0xffe086), Strength);
			}
		}
		else
			Drift(Hex(0xff9b35), 7, Strength, 21, 1.24f, 7);
	}

	private void Frost() {
		Color c = Hex(0x7edaff);
		if (back) {
			Glow(-10, 6, Hex(0x3884ff), 46, Strength * .5f);
			Drift(c, 6, Strength, 21, .51f, -6, true);
		}
		else {
			for (int i = 0; i < 3; i++) {
				float u = Frac(.36f * t + i / 3f), x = 17 * Sin(i * 4 + 2 * u), y = -16 + 33 * u;
				for (int j = 0; j < 3; j++)
					Mark(x, y, 7, 1, c, Strength * Envelope(u), u * 3 + j * 1.0472f);
				Glow(x, y, Snow, 11, Envelope(u) * Strength);
			}
		}
	}
}