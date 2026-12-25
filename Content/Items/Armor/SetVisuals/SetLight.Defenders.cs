using Microsoft.Xna.Framework;
using System;
using Terraria;

namespace ArknightsMod.Content.Items.Armor.SetVisuals;

internal readonly partial struct SetLight
{
	private void Calcify() {
		int n = p.GetModPlayer<Defender.Saria.SariaSetPlayer>().GuardStacks;
		if (back) {
			Glow(0, 7, Hex(0xff7440), 48, Strength * .57f);
			for (int s = -1; s <= 1; s += 2) {
				float x = s * 17, y = 6 + 3 * Sin(4 * t + s);
				Line(x - 3 * s, y - 12, x, y - 8, Hex(0xfef0db), Strength, 2);
				Line(x, y - 8, x, y + 9, Hex(0xff8351), Strength, 2);
				Line(x, y + 9, x - 4 * s, y + 12, Hex(0xffbc72), Strength, 2);
			}
		}
		else {
			for (int i = 0; i < n; i++) {
				float a = 2.62f - i * .52f;
				Shard(15 * Cos(a), 10 + 8 * Sin(a), Hex(0xff945d), .93f, 4);
			}
			Cross(-13, 9 - 17 * Frac(t * .6f), Hex(0xffe1aa), Strength * Envelope(Frac(t * .6f)));
		}
	}

	private void GuardPlates() {
		int n = p.GetModPlayer<Defender.Beagle.BeagleSetPlayer>().EmptySlotLights;
		if (back) { Glow(0, 11, Hex(0xffb55c), 38, .41f * Strength); return; }
		float y = 6 + Sin(3 * t) * 2;
		for (int i = 0; i < 3; i++) {
			int x = 16 + 3 * (i % 2);
			Mark(x, y - 7 + i * 7, 5, 6, Ink, .62f);
			Mark(x, y - 7 + i * 7, 3, 5, i < n ? Hex(0xfcb648) : Hex(0x766858), .94f);
			if (i < n)
				Glow(x, y - 7 + i * 7, Hex(0xffcc73), 13, Strength * .71f);
		}
		Drift(Hex(0xffdc8e), 4, Strength, 15, .64f);
	}

	private void Puppy() {
		Color blue = Hex(0x89ceff);
		if (back) {
			Arc(0, 13, 21, 7, t * 2, 4.5f, blue, Strength, 14, 2);
			Glow(-13, 9, blue, 32, Strength * .55f);
		}
		else {
			for (int i = 0; i < 2; i++) {
				float f = Frac(t * .53f + i * .5f), x = (i == 0 ? 1 : -1) * (14 + 3 * Sin(f * 4)), y = 15 - 27 * f;
				float a = Strength * Envelope(f);
				Mark(x, y, 5, 5, Hex(0xffacc7), a, .7854f);
				Mark(x - 2, y - 2, 3, 3, Hex(0xffdae5), a);
				Mark(x + 2, y - 2, 3, 3, Hex(0xffdae5), a);
				Glow(x, y, blue, 18, a);
			}
		}
	}

	private void Bastion(bool porcelain) {
		int n = porcelain ? p.GetModPlayer<Defender.Nian.NianSetPlayer>().ShieldLayers
			: p.GetModPlayer<Defender.Mudrock.MudrockSetPlayer>().ShieldLayers;
		Color rim = porcelain ? Hex(0xffb150) : Hex(0xffadc6);
		Color face = porcelain ? Hex(0x84261b) : Hex(0x342c42);
		// Mudrock's pale stone shell wraps the full silhouette. Splits are
		// distributed per live layer, and the rim vanishes at zero shields.
		if (!porcelain && n > 0 && back) {
			for (int j = 0; j < 3; j++) {
				float a = j * Tau / 3 + .12f * Sin(t * 2);
				Arc(0, -3, 24, 26, a, 1.98f, Hex(0xe0e3ef), .42f + .1f * n, 10, 1.5f);
				float x = Cos(a) * 24, y = -3 + Sin(a) * 26;
				Line(x, y, x * .79f + 1, y * .77f, Snow, Strength);
				Line(x * .79f + 1, y * .77f, x * .73f - 2, y * .7f, Snow, Strength);
			}
		}
		if (back)
			Drift(porcelain ? Hex(0x89ffeb) : Hex(0xb59b94), 6, Strength, 21, .68f);
		for (int i = 0; i < n; i++) {
			float angle = t * (porcelain ? 1.18f : -1.05f) + i * Tau / 3;
			if ((Sin(angle) < 0) != back)
				continue;
			float x = 23 * Cos(angle), y = 5 + 9 * Sin(angle) + 1.7f * Sin(t * 3 + i);
			float w = 3 + 4 * MathF.Abs(Sin(angle));
			Glow(x, y, rim, 27, .42f + power * .32f);
			if (porcelain) {
				Mark(x, y, w + 2, 12, face, .88f);
				Mark(x, y, w, 10, Hex(0xf6eed6), .95f);
				Mark(x, y - 1, 2, 6, face, .94f);
				Mark(x, y - 2, w, 1, face, .85f);
				Mark(x, y + 6, w + 1, 2, rim, .95f);
			}
			else {
				Mark(x, y, w + 2, 12, face, .93f, .14f);
				Mark(x, y + 1, w, 10, Hex(0x685465), .94f, .14f);
				Line(x + 2, y - 6, x - 1, y, rim, .99f, 1.6f);
				Line(x - 1, y, x + 1, y + 1, Snow, .91f);
				Line(x + 1, y + 1, x - 2, y + 5, rim, 1, 1.5f);
				Mark(x + 2, y + 9, 3, 3, face, .88f, t + i);
			}
		}
	}

	private void MedicMist() {
		bool dodge = p.HasBuff<Buffs.ArmorSets.SpotHealDodgeBuff>();
		if (back) {
			for (int i = 0; i < 5; i++) {
				float f = Frac(t * .67f + i / 5f);
				Glow(20 * Sin(i * 8 + f), 16 - 32 * f, Hex(0x75e8eb), 24, Strength * Envelope(f));
			}
		}
		else {
			Cross(-15, 7 + 2 * Sin(t * 3), Hex(0x8affe2), Strength);
			if (dodge) {
				Arc(0, 7, 23, 7, 0, MathF.PI, Hex(0x9cfcff), .9f, 12);
				Star(23 * Cos(t * 5), 7 + 7 * MathF.Abs(Sin(t * 5)), Snow, .97f);
			}
		}
	}

	private void Forge() {
		if (back) {
			for (int i = 0; i < 5; i++) {
				float x = -19 + i * 9.5f, h = 4 + power * (7 + 9 * Wave(t * 7 + i));
				Mark(x, 19 - h / 2, 4, h, Hex(0x622932), Strength);
				Mark(x, 19 - h / 2, 2, h, Hex(0xff7838), Strength);
				Glow(x, 19 - h, Hex(0xff641c), 21, Strength * .68f);
			}
		}
		else {
			Drift(Hex(0xffc751), 7, Strength, 20, 1.1f, 7);
			if (power > 0)
				Cross(15, 10 - 16 * Frac(t), Hex(0xffdc8a), power * Envelope(Frac(t)));
		}
	}
}