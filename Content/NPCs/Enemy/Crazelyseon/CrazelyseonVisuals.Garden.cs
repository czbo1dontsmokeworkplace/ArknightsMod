using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;

namespace ArknightsMod.Content.NPCs.Enemy.Crazelyseon;

public sealed partial class CrazelyseonVisuals
{
    private static void DrawGarden(SpriteBatch batch, CrazelyseonHazard h, float time)
    {
        int run = h.FlightAge;
        Vector2 center = h.Projectile.Center;
        float fade = Crazelyseon.Smooth((h.Age + 1) / 10f) * Crazelyseon.Smooth((h.Lifetime - h.Age) / 17f);
        float pulse = Crazelyseon.Smooth((run + 22) / 22f);
        if (h.Kind == HazardKind.Thorn)
        {
            Layer(batch, center + h.Axis * h.Turn * .5f, new Vector2(h.Turn, 105),
                h.Axis.ToRotation(), Material.Fracture, time, h.Live ? PaleGold : Rose,
                fade * (.62f + .38f * pulse), CrazelyseonHazard.ThornWidth / 105f, pulse, live: h.Live ? 1 : 0);
            return;
        }

        // A permanent rim carries the exact radius even while the petals unfold.
        const float radius = CrazelyseonHazard.BloomRadius;
        float open = Crazelyseon.Smooth((run + 48) / 48f);
        float flare = Crazelyseon.Smooth((run + 4) / 5f) * Crazelyseon.Smooth((18 - run) / 17f);
        float spin = h.Turn * (time * .38f + open * 1.1f);
        Color edge = h.Live ? Color.Lerp(Rose, PaleGold, .48f + .40f * flare) : Color.Lerp(Lilac, Rose, pulse);
        Layer(batch, center, new Vector2(206), 0, Material.Ring, time, edge,
            fade * (.61f + .35f * pulse), radius / 103, spin, 0, h.Live ? 1 : 0);
        Layer(batch, center, new Vector2(96 + 65 * open), -spin, Material.Mandorla, time, Lilac,
            fade * .76f, .41f, spin * .24f, 9, open);
        for (int i = 0; i < 6; i++)
        {
            float a = i * MathHelper.Pi / 3 + spin;
            Vector2 at = center + a.ToRotationVector2() * (12 + 26 * open);
            Layer(batch, at, new Vector2(22 + 20 * open, 46 + 40 * open + 19 * flare),
                a + MathHelper.PiOver2 + .34f, Material.Rift, time + i * .13f,
                (i & 1) == 0 ? edge : Rose, fade * (.48f + open * .47f), live: pulse);
        }
        Layer(batch, center, new Vector2(96 + flare * 34), spin, Material.Knot, time, edge, fade, live: pulse);
        Layer(batch, center, new Vector2(69), spin * 2, Material.Mandorla, time, PaleGold,
            fade * (.5f + .46f * pulse), .35f, -spin, 6, open);
    }
}
