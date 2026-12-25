using Microsoft.Xna.Framework;
using System;
using Terraria;

namespace ArknightsMod.Content.Items.Armor.SetVisuals;

internal readonly partial struct SetLight
{
	private void Fearless() {
		int stacks = Math.Min(5, p.GetModPlayer<Guard.Melantha.MelanthaSetPlayer>().FearlessStacks);
		if (back) {
			Arc(0, 9, 17, 7, 2.2f + t * 2, 2.5f, Hex(0xf495f0), Strength, 10);
			Glow(-8, 8, Hex(0xc937aa), 32, Strength * .5f);
		}
		else {
			for (int i = 0; i < stacks; i++) {
				float x = -(stacks - 1) * 3 + i * 6;
				Shard(x, 16 + 2 * Sin(t * 4 + i), Hex(0xff92e6), .9f, 3);
			}
			Drift(Hex(0xffbcea), 4, Strength, 15, .85f, 3);
		}
	}

	private void Temper() {
		float rage = MathF.Min(1, (1 - Life) / .6f);
		Color c = Color.Lerp(Hex(0x8ef792), Hex(0xff50d7), rage);
		if (back) {
			for (int j = 0; j < 2; j++) {
				float f = Frac(t * .85f + j * .5f);
				Arc(0, 16 - 18 * f, 16 + 8 * f, 4 + 4 * f, t * 3 + j * 3, 4.2f, c, Envelope(f) * (.48f + .45f * rage), 13, 2);
			}
			Glow(0, 11, c, 47, Strength * .47f);
		}
		else
			Drift(c, 7, Strength, 19, .6f + rage * .6f, 6);
	}

	private void Oni() {
		if (!back) { Drift(Hex(0xff5967), 5, Strength, 21, .86f, 4); return; }
		for (int s = -1; s <= 1; s += 2) {
			for (int i = 0; i < 6; i++) {
				float f = Frac(t * .66f + .16f * i), x = s * (15 + 5 * Sin(f * 6 + t * 3)), y = 19 - 39 * f;
				Mark(x, y, 10 - 5 * f, 10, Hex(0x530f27), Envelope(f) * Strength * .76f, f * 3);
				Mark(x + s * 3, y, 2, 9, Hex(0xff3445), Envelope(f) * Strength, s * .28f * Sin(t * 4));
			}
		}
	}

	private void AbyssTide(bool anchor) {
		bool surge = anchor ? Life < .5f : p.GetModPlayer<Guard.Skadi.SkadiSetPlayer>().UndyingBuffActive;
		Color c = anchor ? Hex(0x648bff) : Hex(0x96e4ff);
		float size = surge ? 1 : .63f;
		if (back) {
			for (int j = 0; j < 2; j++) {
				int s = j == 0 ? -1 : 1;
				float x = 14 * s, y = 9 + Sin(t * 3 + j) * 3;
				float wave = 11 + 7 * size + 4 * Sin(t * 3 + j);
				Arc(x, y, 13, wave, s > 0 ? 1.6f : 1.54f, -s * 3.6f, Hex(0x182949), Strength, 14, 5);
				Arc(x, y, 15, wave + 2, s > 0 ? 1.6f : 1.54f, -s * 3.4f, c, Strength, 13, 2);
				if (surge)
					Glow(x, y, c, 34, .53f);
			}
		}
		else if (anchor) {
			for (int i = 0; i < 6; i++) {
				float a = Frac(t * .42f + i / 6f), x = 19 - 10 * a, y = 19 - 35 * a;
				Mark(x, y, i % 2 == 0 ? 4 : 2, 5, Hex(0x13284b), Envelope(a), .34f);
				Mark(x, y, 1, 3, c, Envelope(a), .34f);
			}
		}
		else {
			Arc(0, 14, 22, 5, .1f, 2.8f, c, Strength, 10, 2);
			Drift(surge ? Hex(0xff6868) : Snow, 6, Strength, 24, .51f);
		}
	}

	private void Candles() {
		int n = 1 + Math.Min(3, p.GetModPlayer<Guard.Entelechia.EntelechiaSetPlayer>().BonusLifeFromSet / 60);
		if (back) {
			Drift(Hex(0xe45c55), 8, Strength, 20, .43f, -8);
			if (power > .02f) {
				for (int i = 0; i < 2; i++) {
					float a = t * 2.3f + i * MathF.PI;
					Arc(0, -1, 22, 21, a, 2.51f, Hex(0x790d2b), power * .76f, 12, 4);
					Arc(0, -1, 24, 23, a + .5f, 1.97f, Hex(0xff4966), power * .85f, 10, 1.6f);
				}
			}
			return;
		}
		for (int j = 0; j < n; j++) {
			int s = j % 2 == 0 ? -1 : 1;
			float x = s * (17 + j / 2 * 7), y = 10 - 13 * (j / 2) + 3 * Sin(t * 3 + j);
			Mark(x, y, 3, 7, Hex(0x3a1519), .84f);
			Mark(x, y - 5, 3, 5 + Sin(t * 13 + j) * 2, Hex(0xff6961), .85f);
			Mark(x, y - 5, 1, 3, Hex(0xffdfab), 1);
			Glow(x, y - 5, Hex(0xff514b), 19, Strength);
		}
	}

	private void ChiXiao() {
		float f = p.GetModPlayer<Guard.Chen.ChenSetPlayer>().RecoveryFrame / 180f;
		float spark = MathF.Max(0, 1 - f * 6);
		Color c = Hex(0xff4249);
		if (back) {
			Line(-17, 15, 16, -9, Ink, .75f, 4);
			Line(-18, 15, 15, -9, c, Strength, 1.6f);
			Glow(-6, 6, c, 31, .35f + spark * .44f);
		}
		else {
			for (int i = 0; i < 3; i++) {
				float k = Frac(f * 3 + i * .34f);
				Star(-17 + 30 * k, 15 - 18 * k, c, Envelope(k) * Strength, 2.4f);
			}
			if (spark > 0)
				Arc(0, 9, 15 + 15 * (1 - spark), 7, .1f, 3, c, spark, 13, 2);
		}
	}

	private void BlackFeathers() {
		int n = p.GetModPlayer<Guard.LaPluma.LaPlumaSetPlayer>().KillSpeedStacks;
		if (back) {
			for (int i = 0; i < 3; i++) {
				float a = t * .95f + i * Tau / 3;
				Arc(0, 8, 24, 9, a, 1.25f, Hex(0x362545), Strength, 7, 3);
			}
			return;
		}
		for (int i = 0; i < 3 + Math.Min(6, n / 2); i++) {
			float f = Frac(t * (.36f + n * .014f) + i * .39f);
			float x = 19 * Sin(i * 4 + f * 3), y = -20 + 39 * f, angle = .8f * Sin(i + f * 5);
			float a = Envelope(f) * (.7f + .28f * power);
			Mark(x, y, 4, 8, Ink, a, angle);
			Mark(x, y, 1, 8, Hex(0xd58fbf), a, angle);
			Mark(x + 1, y - 2, 3, 1, Hex(0x96648c), a, angle - .45f);
		}
	}

	private void WhiteWolf() {
		if (back) {
			for (int s = -1; s <= 1; s += 2) {
				float x = 18 * s, y = -2 + 3 * Sin(t * 3 + s);
				Mark(x, y, 10, 8, Ink, Strength, .7f * s);
				Mark(x - s * 4, y - 6, 3, 7, Snow, Strength, -.25f * s);
				Mark(x + s * 4, y - 4, 2, 6, Ink, Strength, .52f * s);
				Mark(x + s, y, 6, 2, Snow, Strength, .25f * s);
				Glow(x, y, Hex(0xb5b1ff), 17, .55f * Strength);
			}
		}
		else
			Drift(Snow, 5, Strength, 21, .6f, -10);
	}

	private void MoonEdge() {
		if (!back) { Drift(Hex(0x83b9ff), 4, Strength, 19, .7f); return; }
		float y = -6 + 3 * Sin(t * 2);
		Arc(-12, y, 11, 13, 1.28f, 3.7f, Hex(0x35349e), Strength, 13, 4);
		Arc(-12, y, 13, 15, 1.28f, 3.7f, Hex(0x92cbff), Strength, 14, 1.6f);
		Star(-12 + 12 * Cos(3 + t), y + 13 * Sin(3 + t), Snow, Strength, 3);
	}

	private void GoldenFlare() {
		Color c = Hex(0xffc155);
		Arc(0, 16, 23, 5, back ? MathF.PI : 0, MathF.PI, Hex(0xffc44d), Strength * .85f, 13, 1.6f);
		if (back) {
			for (int j = 0; j < 5; j++) {
				float f = Frac(t * .54f + j * .2f);
				float x = -25 + 8 * j + 7 * f;
				Mark(x, 7 - 14 * f, 1 + (j % 2), 10 + 31 * Envelope(f), c, Strength * Envelope(f), .41f);
				Glow(x, 5, c, 25, .47f * Strength);
			}
		}
		else {
			float u = Frac(.73f * t);
			Line(-20, 14, 17, -2, Hex(0xffd37b), .6f * Strength);
			Star(-20 + 37 * u, 14 - 16 * u, Hex(0xffde82), Envelope(u) * Strength, 4);
		}
	}

	private void Nocturne() {
		bool fever = global::ArknightsMod.Systems.Gameplay.MujicaFeverSystem.Meter.Active;
		Color c = fever ? Hex(0xffb159) : Hex(0xc382ff);
		if (back) {
			for (int i = 0; i < 3; i++)
				Arc(0, 2, 24, 6 + i * 2, t * 1.45f + i * .14f, 3.6f, c, Strength * .73f, 13);
		}
		else {
			for (int i = 0; i < 4; i++) {
				float u = Frac(t * .45f + i * .25f), x = (i % 2 == 0 ? -1 : 1) * (16 + 5 * Sin(i * 4.9f + u * 3)), y = 18 - 35 * u;
				float a = Strength * Envelope(u);
				Mark(x, y, 5, 3, c, a, -.43f);
				Mark(x + 2, y - 3, 1, 7, c, a);
				Mark(x + 3, y - 6, 3, 1, c, a, .5f);
				Glow(x, y, c, 13, a);
			}
		}
	}

	private void SawTeeth() {
		if (back) {
			float x = -15, y = 8;
			for (int j = 0; j < 8; j++) {
				float rot = t * 3 + j * .785f;
				Mark(x + 8 * Cos(rot), y + 8 * Sin(rot), 5, 3, Hex(0xffac76), Strength, rot + .55f);
			}
			Arc(x, y, 6, 6, t * 3, Tau, Ink, Strength, 13, 3);
			Glow(x, y, Hex(0xff9055), 25, Strength * .7f);
		}
		else
			Drift(Hex(0xffc370), 5, Strength, 16, 1.14f, 12);
	}

	private void Twilight() {
		bool undying = p.GetModPlayer<Guard.Surtr.SurtrSetPlayer>().SurtrUndyingActive;
		Color c = Hex(0xff4724);
		if (!back) { Drift(Hex(0xffb34a), undying ? 12 : 6, Strength, 22, 1.1f, 5); return; }
		for (int j = -3; j <= 3; j++) {
			float u = Frac(t * 1.38f + j * .39f);
			float x = j * 7 + Sin(7 * u + j) * 3, y = 19 - (undying ? 42 : 22) * u;
			float a = Envelope(u) * (undying ? 1 : Strength);
			Mark(x, y, 7, 14, Hex(0x621123), a, -.2f);
			Mark(x + 1, y, 4, 15, c, a, .27f);
			Mark(x, y + 3, 2, 8, Hex(0xffd155), a, .27f);
			Glow(x, y, c, 30, a);
		}
	}
}