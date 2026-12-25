using System;
using Microsoft.Xna.Framework;
using Terraria;

namespace ArknightsMod.Content.NPCs.Enemy.FurnaceFinale;

public sealed partial class FinaleArt
{
    // No child projectiles or persistent particles. The effect rewinds and
    // disappears with the action, including on retreat or a late join.
    private static void Fracture(Vector2 at, float t, float radius, float opacity)
    {
        float rise = Rush(t);
        float strength = (1 - Ease(t)) * opacity;
        if (strength < .01f) return;
        float r = 19 + rise * radius;
        for (int i = 0; i < 5; i++)
        {
            float a = i * MathHelper.TwoPi / 5 + t * .42f;
            CombatLight.Arc(at, 0, r, r * .83f, a, 1.09f, 15 - rise * 10, i % 2 == 0 ? Silver : Ember, strength);
        }
        for (int i = 0; i < 27; i++)
        {
            float a = i * 2.4f;
            Vector2 dir = a.ToRotationVector2();
            Vector2 pt = at + dir * (r * (.41f + i % 7 * .122f)) + Vector2.UnitY * (56 * t * t);
            if (i % 3 == 0)
                Shard(pt, a + 5 * t, .28f - t * .19f, i / 3, strength);
            else
                StrokeLine(pt, pt + dir * (r * .21f * (1 - t)), i % 3, (i % 4 == 1 ? Ember : Paper) * strength);
        }
        Sprite(breach.Value, at, t * .35f, r * .007f, Paper * (.74f * strength));
        CombatLight.Spot(at, 338, 249, 0, Ember, .91f * strength);
        CombatLight.Glint(at, 0, radius * 1.26f, Paper, (1 - rise) * opacity);
    }

    internal static void Arrival(Vector2 center, int t, float opacity)
    {
        float open = Rush(t / 43f);
        float value = (1 - Ease((t - 22) / 41f)) * opacity;
        float height = 178 - open * 32;
        CombatLight.Spot(center, 120 + open * 97, height * 3.6f, 0, Ash, value);
        for (int sign = -1; sign <= 1; sign += 2)
        {
            Vector2 edge = center + Vector2.UnitX * (sign * open * 92);
            CombatLight.Arc(center, 0, 92 * open, height, -MathHelper.PiOver2,
                sign * MathHelper.Pi, 11, Paper, value, 26);
            for (int i = 0; i < 8; i++)
            {
                Vector2 point = edge + new Vector2(sign * (i % 3 * 12 + open * 36), i * 33 - 61 - open * 66);
                Shard(point, sign * (i + open), .23f * (1 - i % 3 * .17f), i, value);
            }
        }
        CombatLight.Glint(center - Vector2.UnitY * (height - 4), 0, 112, Silver, value);
    }

    internal static void Reforge(Vector2 center, int t, float opacity)
    {
        Vector2 heart = center - Vector2.UnitY * 33;
        float gather = Ease(t / 80f);
        float release = Rush((t - 80) / 65f);
        float value = Ease(t / 21f) * (1 - Ease((t - 95) / 61f)) * opacity;
        float radius = 304 - gather * 227 + release * 174;
        // Gather the broken pieces during Revive_Loop. The seal breaks
        // exactly on the first frame of Revive_End.
        for (int i = 0; i < 14; i++)
        {
            float a = i * MathHelper.TwoPi / 14 + 1.28f * gather - .59f * release;
            Vector2 dir = a.ToRotationVector2();
            Vector2 at = heart + dir * (radius + 16 * (i % 2));
            Shard(at, a - gather + release * 2, .31f, i, value);
            StrokeLine(at, at + dir * (18 + 52 * gather), 1.6f, (i % 2 == 1 ? Ember : Paper) * value);
            if (i % 2 == 0) Jewel(at, a, 13, Ember, value);
        }
        float flare = value * (1 - release);
        CombatLight.Spot(heart, 290, 467, 0, Ember, gather * flare);
        CombatLight.Glint(heart, MathHelper.PiOver2, 530 * gather, Paper, flare);
        Vector2 crest = center - Vector2.UnitY * (196 - 48 * gather + release * 47);
        Sprite(crown.Value, crest, 0, .97f, Paper * value);
        CombatLight.Glint(crest, 0, 97, Amber, value);
        if (t >= 80) Fracture(heart, (t - 80) / 49f, 328, opacity);
    }

    internal static void Coronation(Vector2 center, int t, float opacity)
    {
        float reach = Ease(t / 126f);
        float strike = Rush((t - 199) / 39f);
        float value = opacity * (1 - Ease((t - 199) / 74f)) * reach;
        Vector2 crest = center - Vector2.UnitY * (117 + reach * 44 + strike * 27);
        for (int side = -1; side <= 1; side += 2)
        {
            Vector2 prior = crest;
            for (int i = 1; i <= 5; i++)
            {
                float x = i * (35 + strike * 15);
                Vector2 at = crest + new Vector2(side * x, i * i * 6 - strike * 55);
                Vector2 tip = at + new Vector2(side * (16 + i), -(i % 2 == 0 ? 29 : 44) * reach);
                StrokeLine(prior, at, 2, Silver * (.66f * value));
                StrokeLine(at, tip, 2, Ember * value);
                Jewel(tip, (tip - at).ToRotation(), 10, i % 2 == 1 ? Ember : Silver, value);
                prior = at;
            }
        }
        Sprite(crown.Value, crest, 0, 1.08f, Paper * value);
        CombatLight.Glint(crest, 0, 63 + 108 * Ease((t - 141) / 58f), Amber, value);
    }

    internal static void Farewell(Vector2 center, int t, int duration)
    {
        int split = duration - 22;
        float gather = Ease(t / (float)split);
        float fade = Ease((t - split) / 22f);
        Vector2 crest = center - Vector2.UnitY * (163 - gather * 175 + fade * 74);
        // C_Die and B_Die have different lengths, with the same final
        // release. A single ember remains while the rest lifts away.
        float wind = Ease(t / 9f) * (1 - fade);
        // Pass through the hands after the actor draw instead of getting
        // lost behind the white shell. Keep the face uncovered.
        if (t < split)
            Sprite(crown.Value, crest, 0, .73f - gather * .37f, Paper * (wind * (1 - Ease(gather * 1.6f))));
        for (int i = 0; i < 23; i++)
        {
            Vector2 dir = (i * 2.4f + gather * 1.3f).ToRotationVector2();
            float r = (178 - 156 * gather + fade * 97) * (.59f + .09f * (i % 6));
            Vector2 at = crest + dir * r - Vector2.UnitY * (fade * (35 + i * 5));
            float light = wind;
            if (i % 3 == 0) Shard(at, i + t * .046f, .21f, i, light);
            else CombatLight.Glint(at, -1.4f, 24, i % 2 == 0 ? Ember : Paper, light);
        }
        if (t >= split) Fracture(center + Vector2.UnitY * 12, (t - split) / 22f, 181, .76f);
        if (t < split) Jewel(crest, MathHelper.PiOver2, 14 - gather * 5, Ember, wind);
        CombatLight.Glint(crest, 0, 23 + 67 * gather, Amber, wind);
    }
}
