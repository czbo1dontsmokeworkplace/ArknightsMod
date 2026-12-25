using System;
using Microsoft.Xna.Framework;
using Terraria;

namespace ArknightsMod.Content.NPCs.Enemy.FurnaceFinale;

public sealed partial class FinaleArt
{
    private static float Ease(float t) => MathHelper.SmoothStep(0, 1, t);
    private static float Rush(float t)
    {
        float tail = Math.Clamp(1 - t, 0, 1);
        return 1 - tail * tail * tail;
    }

    // A split lozenge shared by the three guideposts and the seven seals.
    private static void Jewel(Vector2 at, float angle, float size, Color hue, float opacity)
    {
        if (opacity <= .01f) return;
        Vector2 x = angle.ToRotationVector2() * size;
        Vector2 y = new(-x.Y * .49f, x.X * .49f);
        CombatLight.Spot(at, size * 5, size * 3, angle, hue, opacity * .75f);
        StrokeLine(at - x, at + x, size * .75f, Ink * opacity);
        for (int side = -1; side <= 1; side += 2)
        {
            Vector2 edge = at + side * y;
            StrokeLine(at - x, edge, 1.6f, Paper * opacity);
            StrokeLine(edge, at + x, 1.6f, hue * opacity);
        }
        StrokeLine(at - x * .57f, at + x * .76f, size * .32f, hue * opacity);
    }

    private static void Orbit(Vector2 center, bool phaseB, float opacity, float time)
    {
        Vector2 pole = center - Vector2.UnitY * 27;
        float breath = MathF.Sin(time * 2.4f);
        float r = (phaseB ? 111 : 98) + breath * 3;
        Color fire = phaseB ? Ember : Ash;
        // An open halo, cut away at the face and under the actor's feet.
        CombatLight.Spot(pole, 363, 325, 0, fire, .21f * opacity);
        for (int side = -1; side <= 1; side += 2)
        {
            float top = -MathHelper.PiOver2;
            float start = top + side * (.28f + .045f * breath);
            CombatLight.Arc(pole, 0, r, r, start, side * 2.08f, 6, Silver, .57f * opacity, 19);
            CombatLight.Arc(pole, 0, r + 9, r + 9, start + side * .86f, side * 1.64f, 4, fire, .85f * opacity);
            for (int i = 0; i < 3; i++)
            {
                float a = start + side * (i * .17f + .38f);
                Vector2 dir = a.ToRotationVector2();
                float height = (i == 1 ? 22 : 9) + 2 * breath;
                StrokeLine(pole + dir * (r - 4), pole + dir * (r + height), 1.5f, Silver * (.74f * opacity));
                if (i == 1) Jewel(pole + dir * (r + height), a, 7, fire, opacity);
            }
        }
    }

    internal static void CastFocus(Vector2 focus, int facing, int lead, bool phaseB, float opacity)
    {
        Color glow = phaseB ? Ember : Ash;
        float wind = Ease(1 - lead / 30f);
        float flash = 1 - Rush(-lead / 13f);
        float radius = 37 - wind * 26 + 40 * (1 - flash);
        float power = opacity * wind * flash;
        for (int i = 0; i < 3; i++)
        {
            float a = (lead * .09f + i * MathHelper.TwoPi / 3) * facing;
            CombatLight.Arc(focus, a, radius, radius, 0, 1.45f, 6, Paper, power, 8);
            Shard(focus + a.ToRotationVector2() * radius, a, .105f, i, power);
        }
        CombatLight.Spot(focus, 108, 98, 0, glow, .83f * power);
        CombatLight.Glint(focus, .12f * facing, lead > 0 ? 51 : 130, Paper, power);
    }

    private static Vector2 Link(Vector2 start, Vector2 end, float u)
    {
        float bow = Math.Min(96, MathF.Abs(end.X - start.X) * .16f);
        return Vector2.Lerp(start, end, u) - Vector2.UnitY * (4 * u * (1 - u) * bow);
    }

    internal static void Tethers(NPC owner, int serial, int side, Vector2 center, float opacity)
    {
        Vector2 crest = center - Vector2.UnitY * 147;
        int alive = 0;
        foreach (NPC n in Main.ActiveNPCs)
        {
            if (n.ModNPC is not PastGuidepost post || post.Serial != serial || (int)n.ai[0] != owner.whoAmI)
                continue;
            int index = side > 0 ? 2 - (int)n.ai[2] : (int)n.ai[2];
            alive |= 1 << index;
            Vector2 start = crest + new Vector2((index - 1) * 29, index == 1 ? -10 : 0);
            Vector2 end = n.Center - Vector2.UnitY * 70;
            bool charged = n.ai[3] > 0;
            Color hue = charged ? Amber : Silver;
            // Fine dotted threads above the fight. The live spark always
            // travels on its own solid white curve between the posts.
            for (int i = 0; i < 27; i++)
            {
                float u = i / 27f;
                Vector2 from = Link(start, end, u), to = Link(start, end, u + .022f);
                StrokeLine(from, to, 1.55f, hue * ((charged ? .94f : .5f) * opacity));
            }
            float pulse = charged ? 1 - n.ai[3] / FurnaceAmiya.RelayTicks : (Time * .69f + index * .3f) % 1;
            CombatLight.Glint(Link(start, end, pulse), 0, charged ? 29 : 16, hue, opacity);
        }
        for (int i = 0; i < 3; i++)
        {
            Vector2 gem = crest + new Vector2((i - 1) * 29, i == 1 ? -10 : 0);
            float glow = (alive & (1 << i)) != 0 ? opacity : .17f * opacity;
            StrokeLine(gem, crest + new Vector2(0, 15), 2, Silver * glow);
            Jewel(gem, MathHelper.PiOver2, i == 1 ? 15 : 11, Silver, glow);
        }
    }

    internal static void BrokenCrown(Vector2 center, int elapsed, int remaining, float opacity)
    {
        Vector2 crest = center - Vector2.UnitY * 145;
        if (elapsed < 28) Fracture(crest, elapsed / 28f, 122, opacity);
        float left = remaining / (float)Math.Max(1, elapsed + remaining);
        // Empty ends move down together. Keep the face and body clear.
        Vector2 at = center - Vector2.UnitY * 18;
        const float radius = 125, sweep = 2.49f;
        for (int sign = -1; sign <= 1; sign += 2)
        {
            float a = MathHelper.PiOver2 - sign * .32f;
            float tip = a - sign * sweep * left;
            CombatLight.Arc(at, 0, radius, radius, a, -sign * sweep, 5, Ash, .42f * opacity, 24);
            CombatLight.Arc(at, 0, radius, radius, a, -sign * sweep * left, 12, Amber, opacity, 24);
            Jewel(at + tip.ToRotationVector2() * radius, tip, 12, Amber, opacity);
        }
        for (int i = -1; i <= 1; i += 2)
            Sprite(crown.Value, crest + new Vector2(i * (18 + 16 * Rush(elapsed / 20f)), 8),
                i * .64f, .55f, Paper * opacity,
                new Rectangle(i < 0 ? 0 : 85, 0, 85, 170));
        CombatLight.Glint(crest, MathHelper.PiOver2, 41, Amber, opacity * (.71f + .29f * MathF.Cos(Time * 8)));
    }

    internal static void SevenLights(Vector2 center, int t, float opacity)
    {
        Vector2 origin = center + Vector2.UnitY * 12;
        // Each facet is born at the snapshot. The first collision update
        // runs in the spawn frame, so the stroke lands 45 updates later.
        for (int i = 0; i < 7; i++)
        {
            int age = t - (24 + i * 22);
            if (age > 64) continue;
            float a = -MathHelper.PiOver2 + (i - 3) * .233f;
            float shatter = Rush((age - 45) / 19f);
            Vector2 gem = origin + a.ToRotationVector2() * (195 + (i % 2 == 1 ? -7 : 6) + shatter * 54);
            float lit = opacity * Ease(t / 15f) * (1 - shatter);
            StrokeLine(gem, gem - a.ToRotationVector2() * (21 + i % 2 * 8), 1.5f, Silver * (.58f * lit));
            Jewel(gem, a, i == 3 ? 16 : 13, age < 0 ? Silver : Ember, age < 0 ? lit * .78f : lit);
            if (age < 0) continue;
            float heat = Ease(age / 45f);
            CombatLight.Glint(gem, a, age < 45 ? 17 + heat * 27 : 97, age < 45 ? Amber : Paper, lit);
        }
    }
}
