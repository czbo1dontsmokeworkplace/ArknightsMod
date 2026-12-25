using Microsoft.Xna.Framework;
using System;
using Terraria;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Items.Armor.SetVisuals;

internal readonly partial struct SetLight
{
	// cqbw_buff_01_start: dark underlay + fangkuai. Each fragment has its own
	// short hold and release. Keep the eyes clear, even when the burst peaks.
	private void Ambush() {
		Color red = Hex(0xff1828), pink = Hex(0xff798a);
		float intensity = .31f + .65f * power;
		if (back) {
			Glow(1, 6, red, 62, .24f * intensity);
			for (int i = 0; i < 5; i++) {
				float f = Frac(t * .9f + i * .41f), y = -4 + 5 * i;
				Mark(-1, y + 2, 29 + 7 * Sin(7 * f), 4, Hex(0x320817), intensity * Envelope(f) * .63f);
			}
			return;
		}
		for (int i = 0; i < 11; i++) {
			float k = t * (.88f + .09f * (i % 4)) + i * .618f, f = Frac(k);
			float band = (i % 4) switch { 0 => 1, 1 => 6, 2 => 12, _ => 18 };
			float x = 17 * Sin(15.1f * i + MathF.Floor(k) * 2.3f) + MathF.Floor(f * 4) * 1.5f - 2;
			float y = band - 3 * f;
			float a = Envelope(f) * intensity * (i < 4 ? 1 : power);
			int w = 3 + i * 7 % 6, h = i % 3 == 0 ? 2 : 3;
			Mark(x - 1, y + 1, w + 1, h, Hex(0x65071b), a * .83f);
			Mark(x, y, w, h, red, a * .85f);
			Mark(x + 1, y - 1, w - 1, h - 1, pink, a * .86f);
			Glow(x, y, red, 13, a * .54f, 1.7f);
			if (i % 3 == 0)
				Mark(x - 3, y, 15, 1, Hex(0xff3353), a * .91f);
		}
		Mark(0, 0, 34 + 12 * flash, 1, red, (.48f + .28f * Wave(t * 11)) * power);
		Glow(1, 0, red, 7, power * .43f, 5);
	}

	private void AutumnCrossbow() {
		Color c = Hex(0xff8734);
		if (back) {
			Arc(0, 9, 25, 9, t * 3, 3.2f, c, .68f * Strength, 12);
			Glow(-10, 10, c, 42, Strength * .47f);
		}
		for (int i = 0; i < 6; i++) {
			float f = Frac(.65f * t + i / 6f), a = f * Tau + 1.5f;
			if ((Sin(a) < 0) != back)
				continue;
			float x = 24 * Cos(a), y = 18 - 40 * f + 3 * Sin(a);
			Mark(x, y, 6, 3, Hex(0xbe3917), Strength * Envelope(f), a);
			Mark(x, y - 1, 5, 1, Hex(0xffc06a), Strength * Envelope(f), a);
		}
	}

	private void Angel(bool alternate) {
		Color c = alternate ? Hex(0xff5835) : Hex(0xffae48);
		if (!back) {
			if (!alternate)
				Drift(Hex(0xffda85), 6, Strength, 23, .52f, 3, true);
			else
				for (int i = 0; i < 3; i++) {
					float u = Frac(t * .8f + i / 3f);
					Shard(19 - 4 * u, 16 - u * 25, c, Strength * Envelope(u), 3);
				}
			return;
		}
		for (int s = -1; s <= 1; s += 2) {
			for (int i = 0; i < (alternate ? 4 : 3); i++) {
				float y = -7 + 5 * i, len = 9 + 9 * power - 2 * i + 2 * Sin(3 * t + i);
				float x = s * (16 + len * .55f), rot = s * (alternate ? -.95f + .25f * i : -.55f + .3f * i);
				Mark(x, y, len, alternate ? 4 : 3, alternate ? Ink : Hex(0x985821), Strength, rot);
				Mark(x, y - 1, len, 1.5f, c, Strength, rot);
				Glow(x, y, c, 17, .58f * Strength);
				if (alternate)
					Mark(x, y, 3, 2, Snow, Strength * .77f, rot);
			}
		}
		if (alternate)
			Star(-14, -14, Hex(0x82bcff), Strength, 4);
		else
			Arc(0, -30, 12, 3, t * 2, 5.3f, Hex(0xffe79b), Strength, 14);
	}

	private void GuideArrow() {
		if (back) { Drift(Hex(0xffc859), 5, Strength, 17, .6f, 12); return; }
		for (int i = 0; i < 3; i++) {
			float f = Frac(t * .78f + i / 3f), x = 12 + 17 * f, y = 4 + 3 * Sin(t * 2);
			float a = Strength * Envelope(f);
			Line(x - 3, y - 3, x, y, Hex(0xffce64), a, 2);
			Line(x - 3, y + 3, x, y, Snow, a, 2);
			Glow(x, y, Hex(0xffa92e), 13, a * .6f);
		}
	}

	private void Fuse() {
		if (!back) { Drift(Hex(0xff8f37), 7, Strength, 16, 1.1f, 14); return; }
		for (int i = 0; i < 3; i++) {
			float f = Frac(t * .86f + i * .33f), x = -20 + 41 * f, y = 11 - 25 * Envelope(f);
			Arc(0, 11, 20, 25, 3.14f + f * 3.14f - .56f, .55f, Hex(0xff8846), Strength * Envelope(f), 5);
			Star(x, y, Hex(0xffce61), Strength * Envelope(f), 2.8f);
		}
	}

	private void FarSight() {
		bool ready = p.GetModPlayer<Sniper.Fartooth.FartoothSetPlayer>().SightReady;
		Color c = ready ? Hex(0xff5832) : Hex(0xffca87);
		if (back) {
			Drift(c, 5, Strength, 22, .55f, 8);
			Glow(12, -3, c, 32, ready ? .45f : .1f);
		}
		else {
			float x = 23 + 3 * Sin(t * 2), y = -4;
			for (int i = 0; i < 4; i++) {
				float rot = i * Tau / 4 + (ready ? 0 : t * .6f);
				float d = ready ? 6 : 10;
				Mark(x + d * Cos(rot), y + d * Sin(rot), ready ? 5 : 3, 1, c, ready ? .93f : .58f, rot);
			}
			if (ready) { Star(x, y, c, .78f + power * .2f); Mark(x - 9, y, 25, 1, c, .36f * power); }
		}
	}

	private void Phoenix() {
		int tier = Life > .8f ? 2 : Life > .5f ? 1 : 0;
		Color c = tier == 2 ? Hex(0xffae2d) : Hex(0xff4a20);
		if (!back) { Drift(c, 3 + tier * 3, Strength, 19, 1.2f, -4); return; }
		for (int s = -1; s <= 1; s += 2) {
			for (int j = 0; j < tier + 1; j++) {
				float e = Wave(6 * t - j), x = s * (12 + j * 5), y = 10 - j * 5;
				Arc(x, y, 7 + 2 * j, 8 + 4 * e + j * 2, s > 0 ? 1.6f : 1.54f, -s * 2.6f, c, .85f * Strength, 7, 2);
				Glow(x, y, c, 30, Strength * .55f);
				Mark(x + s * 6, y - 7, 2, 4 + 5 * e, Hex(0xffe594), Strength, s * .36f);
			}
		}
	}

	private void TwinBolts() {
		if (!back) { Star(13, -2, Hex(0xffb434), Wave(6 * t) * Strength, 3.4f); return; }
		for (int i = 0; i < 2; i++) {
			float f = Frac(t * .85f + .26f * i), x = -19 + 9 * f, y = 16 - 38 * f;
			float a = Envelope(f) * Strength;
			Mark(x, y, 2, 12, Hex(0xff9a32), a, .23f);
			Shard(x + 1, y - 6, Hex(0xffd47b), a, 3);
			Glow(x, y, Hex(0xffb442), 13, a);
		}
	}

	private void BlueJet() {
		Color c = Hex(0x735aff);
		bool first = p.GetModPlayer<Sniper.Melanite.MelaniteSetPlayer>().FirstSkillBoost;
		if (back) {
			Glow(-10, 10, c, first ? 55 : 30, .44f + power * .18f);
			for (int i = 0; i < 6; i++) {
				float f = Frac(t * 1.5f + i * .41f);
				float x = -10 - i % 3 * 4 - 7 * f, y = 13 - 29 * f;
				Mark(x, y, 2, 3 + f * 7, i % 2 == 0 ? c : Hex(0xa5d4ff), Strength * Envelope(f), -.32f);
			}
		}
		else if (first) {
			Star(13, 2, Hex(0xbdacff), .94f, 5);
			Arc(13, 2, 6, 6, t * 5, 4.2f, c, .95f, 9);
		}
	}

	private void WolfEye() {
		Color c = Hex(0xc25aff);
		if (back) {
			for (int i = 0; i < 3; i++)
				Arc(-10, 7, 17 + i * 2, 10 + i * 2, 1.72f, 1.9f + .6f * Sin(3 * t + i * .4f), c, Strength * (1 - i * .19f), 9, 2);
			return;
		}
		float y = -3 + 2 * Sin(2 * t);
		Glow(16, y, c, 24, Strength);
		Mark(16, y, 9, 4, Ink, Strength, -.25f);
		Mark(16, y, 7, 2, Hex(0xed95ff), Strength, -.25f);
		Mark(16, y, 1, 4, Snow, Strength);
	}

	private void TacticalSignal() {
		Color c = Hex(0x6cddff);
		int n = p.ownedProjectileCounts[ModContent.ProjectileType<Projectiles.Sniper.Rosmontis.RosmontisTacticalEquipment>()];
		if (back && n > 0) {
			Glow(0, 0, Hex(0x1673ff), 64, .5f);
			for (int i = 0; i < 5; i++) {
				float f = Frac(t * 1.12f + i * .2f);
				Mark((i - 2) * 9, 17 - 40 * f, 2, 16, c, .48f * Envelope(f));
			}
		}
		if (back) {
			for (int s = -1; s <= 1; s += 2) {
				float x = s * (18 + 3 * power), y = 3 * Sin(3 * t + s);
				for (int j = -1; j <= 1; j += 2) {
					Line(x, y + 11 * j, x - 4 * s, y + 11 * j, c, Strength, 2);
					Line(x, y + 11 * j, x, y + 6 * j, c, Strength, 2);
				}
				Glow(x, y, c, 20, Strength * .56f);
			}
		}
		else {
			float f = Frac(t * (n > 0 ? 1.7f : .68f));
			Mark(0, 14 - 18 * f, 31, 1, c, Envelope(f) * Strength * .72f);
			if (n > 0)
				for (int s = -1; s <= 1; s += 2)
					Star(19 * s, 5, c, .91f, 3);
		}
	}

	private void Siege() {
		int n = p.GetModPlayer<Sniper.Typhon.TyphonSetPlayer>().PenetrationLayers;
		if (back) {
			Glow(-14, -3, Hex(0x9c57ff), 31, Strength);
			Arc(0, 2, 22, 24, 2.24f, 1.76f, Hex(0xcca2ff), Strength, 13);
			for (int i = 0; i < 5; i++) {
				float a = 2.35f + i * .38f;
				Shard(22 * Cos(a), 2 + 24 * Sin(a), i < n ? Hex(0xf3caff) : Hex(0x614686), i < n ? .99f : .54f, i < n ? 5 : 3, a + .78f);
			}
		}
		else
			Drift(Hex(0xdeb5ff), 4, Strength, 17, .48f, 5);
	}

	private void Revenants() {
		if (!back) { Drift(Hex(0xff7f51), 6, Strength, 17, 1, -8); return; }
		var shadows = p.GetModPlayer<Sniper.Wisadel.WisadelSetPlayer>();
		for (int i = 0; i < 3; i++) {
			if (shadows.revenantSlotCooldown[i] > 0)
				continue;
			float r = shadows.globalOrbitAngle + i * Tau / 3;
			Arc(0, 6, 26, 10, r - 1.45f, 1.45f, Ink, Strength, 7, 3);
			Arc(0, 6, 26, 10, r - .86f, .86f, Hex(0xff562c), Strength, 6);
			Glow(Cos(r) * 26, 6 + Sin(r) * 10, Hex(0xff5c24), 15, Strength);
		}
	}
}