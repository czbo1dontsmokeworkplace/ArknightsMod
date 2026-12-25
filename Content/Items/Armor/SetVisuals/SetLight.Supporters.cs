using Microsoft.Xna.Framework;
using System;
using Terraria;

namespace ArknightsMod.Content.Items.Armor.SetVisuals;

internal readonly partial struct SetLight
{
	private void Dustlight() {
		// Existing motes are actual projectiles, including when waiting to return.
		// Keep the light close to the wearer so there are no fake pickups.
		Color c = Hex(0xffdfaa);
		if (back) {
			for (int i = 0; i < 5; i++) {
				float x = 6 * (i - 2), y = -26 + 2 * Sin(2 * t) - MathF.Abs(i - 2);
				float h = i % 2 == 0 ? 6 : 3;
				Mark(x, y, 2, h, c, Strength);
				Mark(x, y + h / 2, 6, 1, c, Strength);
				Glow(x, y, c, 14, Strength * .57f);
			}
		}
		else {
			Drift(Hex(0xffefdb), 7, Strength, 17, .45f);
			Star(10, 4, c, Strength * Wave(5 * t), 2.8f);
		}
	}

	private void InkDragon() {
		int n = p.GetModPlayer<Supporter.Ling.LingSetPlayer>().SummonDamageStacks;
		if (back) {
			float ox = -19, oy = 14;
			for (int j = 0; j < 16; j++) {
				float f = (j + 1) / 16f, x = -20 + 8 * Sin(f * 6 + t * 2.7f), y = 14 - 38 * f;
				Line(ox, oy, x, y, Hex(0x0c1a4a), Strength, 6 - 2 * f);
				Line(ox - 2, oy, x - 2, y, Hex(0x58e8ea), Strength, 1.6f);
				ox = x;
				oy = y;
			}
			Line(ox, oy, ox + 7, oy - 2, Hex(0x195079), Strength, 4);
			Star(ox + 3, oy - 1, Hex(0xffe497), Strength, 2.4f);
		}
		else {
			for (int i = 0; i < n; i++) {
				float a = t * 2 + i * Tau / 5;
				Shard(Cos(a) * 21, 11 + 6 * Sin(a), Hex(0x62f7e4), .89f, 3);
			}
			Drift(Hex(0x9fe6ff), 4, Strength, 18, .49f);
		}
	}

	private void Iris() {
		Color c = Hex(0x85cbff);
		if (back) {
			for (int i = -1; i <= 1; i++) {
				float a = t * .83f + i * Tau / 3;
				Arc(0, 3, 20, 15, a, 1.9f, Hex(0x4659bf), Strength, 8, 2);
				Star(20 * Cos(a + 1.9f), 3 + 15 * Sin(a + 1.9f), c, Strength, 2.3f);
			}
		}
		else {
			float f = Frac(t * .56f);
			for (int j = 0; j < 4; j++) {
				float a = f * Tau + j * Tau / 4;
				Mark(15 + 4 * Cos(a), 1 + 4 * Sin(a), 5, 2, c, Strength, a + .41f);
			}
			Glow(15, 1, Hex(0xa8a1ff), 16, Strength);
		}
	}

	private void Signal() {
		Color c = Hex(0x5cefff);
		bool locked = p.HasMinionAttackTargetNPC;
		if (back) {
			for (int s = -1; s <= 1; s += 2) {
				float ox = s * 10, oy = 14;
				for (int j = 1; j <= 6; j++) {
					float nx = s * (11 + 3 * j + 3 * Sin(j * 23 + t * 12)), ny = 14 - 3 * j + 3 * Cos(t * 9 + j);
					Line(ox, oy, nx, ny, Hex(0x354698), Strength, 3);
					Line(ox, oy, nx, ny, c, Strength, 1);
					ox = nx;
					oy = ny;
				}
				Star(ox, oy, Hex(0xe4acff), Strength, 2.7f);
			}
		}
		else {
			float x = locked ? 16 : 16 + 3 * Sin(t * 3);
			Shard(x, 6, locked ? Snow : c, Strength, locked ? 6 : 4);
			if (locked)
				Arc(x, 6, 7, 7, t * 3, 5, c, .92f, 10);
		}
	}
}