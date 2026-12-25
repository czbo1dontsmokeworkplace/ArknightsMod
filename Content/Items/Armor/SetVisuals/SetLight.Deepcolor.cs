using Microsoft.Xna.Framework;
using System;
using Terraria;

namespace ArknightsMod.Content.Items.Armor.SetVisuals;

internal readonly partial struct SetLight
{
	private void PaintTide() {
		if (!back) { Drift(Hex(0x88f7ba), 6, Strength, 20, .57f); return; }
		for (int s = -1; s <= 1; s += 2) {
			float ox = 7 * s, oy = 18;
			for (int j = 1; j <= 10; j++) {
				float f = j / 10f;
				float x = s * (8 + 12 * Sin(f * 2) + 5 * Sin(f * 7 + t * 3 + s)), y = 18 - f * (21 + 10 * power + 3 * Sin(t * 3));
				Line(ox, oy, x, y, Hex(0x191247), Strength, 6 - 3 * f);
				Line(ox + s, oy, x + s, y, Hex(0x5484fb), Strength, 3 - 2 * f);
				ox = x;
				oy = y;
			}
			Star(ox, oy, Hex(0x71ffa9), Strength);
		}
	}
}