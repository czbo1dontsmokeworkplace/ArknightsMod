using Microsoft.Xna.Framework;
using System;
using Terraria;

namespace ArknightsMod.Content.Items.Armor.SetVisuals;

internal readonly partial struct SetLight
{
	private void Turbine() {
		Color c = Hex(0xff9434);
		if (back) {
			float x = -14, y = 7;
			Glow(x, y, c, 30, Strength);
			for (int j = 0; j < 3; j++) {
				float a = t * 4 + j * Tau / 3;
				Arc(x, y, 9, 9, a, 1.5f, j == 1 ? Hex(0x77bdff) : c, Strength, 6, 2);
			}
		}
		else {
			for (int j = 0; j < 5; j++) {
				float u = Frac(t * 1.28f + j * .21f), x = -13 - u * 15, y = 10 + u * (j - 2) * 4;
				Mark(x, y, 4 + 3 * u, 1.5f, c, Strength * Envelope(u), .17f * (2 - j));
			}
		}
	}

	private void Recovery() {
		float f = p.GetModPlayer<Vanguard.Fang.FangSetPlayer>().RecoveryFrame / 240f;
		Color c = Hex(0x83dfff);
		if (back) {
			for (int j = 0; j < 4; j++) {
				float x = -15 - j * 2, y = 13 - j * 7;
				Mark(x, y, 5, 3, Hex(0x193663), .78f, -.52f);
				float a = MathHelper.Clamp(4 * f - j, 0, 1);
				Mark(x, y, 4, 2, c, a, -.52f);
				Glow(x, y, c, 13, a);
			}
		}
		else {
			float x = 14 + 3 * Sin(t * 3);
			Star(x, 15 - 25 * f, c, Strength, 2.8f);
			Drift(Hex(0xbde8ff), 4, Strength, 14, .55f, 8);
		}
	}

	private void Tailwind() {
		if (back) {
			for (int i = 0; i < 4; i++) {
				float f = Frac(.86f * t + i * .25f), x = -10 - 22 * f, y = 12 - i * 6 + 3 * Sin(f * 5);
				float a = Strength * Envelope(f);
				Mark(x, y, 11, 3, Hex(0xf2d59f), a, -.35f);
				Mark(x, y, 16, 1, Snow, a, -.35f);
				Mark(x + 2, y - 2, 4, 1, Snow, a, -.68f);
				Glow(x, y, Hex(0xffc780), 13, a * .56f);
			}
		}
		else
			Drift(Hex(0xffe6a4), 5, Strength, 14, .77f, -12);
	}

	private void TwinSwords() {
		if (back) {
			for (int s = -1; s <= 1; s += 2) {
				float y = Sin(t * 2.2f + s) * 3;
				Line(-s * 18, 17 + y, s * 14, -11 + y, Ink, Strength, 4);
				Line(-s * 18, 16 + y, s * 14, -12 + y, Hex(0xffab54), Strength, 1.4f);
				Line(-s * 16, 9 + y, -s * 9, 17 + y, Hex(0xffe0a7), Strength, 2);
			}
		}
		else {
			float u = Frac(t * .76f);
			for (int s = -1; s <= 1; s += 2)
				Star(s * (17 - 32 * u), 16 - 23 * u, Hex(0xffad45), Envelope(u) * Strength, 2.6f);
		}
	}

	private void DragonScale() {
		bool ready = p.GetModPlayer<OperatorDeployCostPlayer>().DeployCost > 50;
		Color c = ready ? Hex(0xffd45b) : Hex(0xa2c9ff);
		if (back) {
			for (int s = -1; s <= 1; s += 2) {
				for (int j = 0; j < 3; j++) {
					float x = s * (12 + 2 * j), y = 15 - 6 * j + 2 * Sin(t * 3 + j);
					Shard(x, y, c, Strength, ready ? 6 : 4);
				}
			}
		}
		else {
			Drift(c, 4, Strength, 17, .69f, 4);
			if (ready)
				Arc(0, 10, 20, 7, 0, MathF.PI, c, .81f, 12, 2);
		}
	}
}