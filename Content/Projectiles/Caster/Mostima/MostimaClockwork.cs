using ArknightsMod.Common.Particle.T;
using System;
using ArknightsMod.Common.Particle;
using ArknightsMod.Common.VisualEffects;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;

namespace ArknightsMod.Content.Projectiles.Caster.Mostima;

// StarsofDestinyLEFTCLK reference: independent double tracks, twelve fixed indices,
// and two unequal hands assembled from living points. Geometry is reimplemented locally;
// no Calamity particles, invisible damage projectiles, assets or runtime references.
internal static class MostimaClockwork
{
    internal const float Radius = 280f;
    internal const int Lifetime = 325;
    // char_213_mostma at 2x: 0.70 s to OnAttack, 2.90 s between hits.
    // Key of Chronology has no attack interval modifier at any rank.
    internal const int MoveTicks = 21;
    internal const int BeatTicks = 87;
    internal const int FadeTicks = 15;
    internal const float BlastRadius = 620f;
    internal static bool IsBeat(int age) => age >= MoveTicks && age % BeatTicks == MoveTicks;
    internal static float BeatAge(float age) => age < MoveTicks ? -1f : (age - MoveTicks) % BeatTicks;
    internal static readonly Color Silver = new(198, 231, 255);
    internal static readonly Color Brass = new(227, 189, 118);
    private static readonly string[] RomanHours = { "XII", "I", "II", "III", "IV", "V", "VI", "VII", "VIII", "IX", "X", "XI" };
    internal static Color TimeColor(Color normal, float gold) => Color.Lerp(normal, new Color(255, 191, 74), MathHelper.Clamp(gold, 0f, 1f));

    internal static float FaceOpacity(float age)
        => MathHelper.Clamp(age / 12f, 0f, 1f) * .5f;

    // One minute-hand revolution / one hour division over the entire released clock.
    internal static float HandAngle(float age, bool minute)
    {
        float step = MathF.Floor(age / BeatTicks);
        float t = MathHelper.Clamp(age % BeatTicks / MoveTicks, 0f, 1f);
        float progress = step + 1f - MathF.Pow(1f - t, 3f);
        return -MathHelper.PiOver2 + (minute ? progress * MathHelper.Pi / 6f : .72f + progress * MathHelper.Pi / 72f);
    }

    internal static Vector2 Point(int track, int index, int count, float age)
    {
        float angle = index * MathHelper.TwoPi / count - MathHelper.PiOver2;
        float radius;
        if (track >= 3)
        {
            angle = HandAngle(age, track == 4);
            radius = MathHelper.Lerp(-16f, track == 4 ? 211f : 132f, index / (float)(count - 1));
        }
        else radius = track == 0 ? 270f : track == 1 ? 225f : (index % 5 == 0 ? 245f : 258f);
        float gather = 1f - MathHelper.SmoothStep(0f, 1f, MathHelper.Clamp(age / 9f, 0f, 1f));
        // Start outside each destination, but never outside the 280px collision circle.
        radius = MathHelper.Lerp(radius, Math.Min(276f, radius + 28f), gather);
        angle += (track < 2 ? (track == 0 ? 1 : -1) * .18f : 0f) * gather;
        float breakaway = 0f;
        angle += (track % 2 == 0 ? 1f : -1f) * breakaway * breakaway * .045f;
        return angle.ToRotationVector2() * radius;
    }

    internal static void Line(Vector2 a, Vector2 b, Color color, float width)
{ return; }

    // Called inside an additive pass. Sparse structural lines retain readability if the
    // particle budget is exhausted; the luminous beadwork is supplied by the local manager.
    internal static void Face(Vector2 center, float radius, float age, float opacity, bool preview = false, float gold = 0f)
{ return; }

    internal static void Backplate(Vector2 center, float opacity, float scale = 1f, float gold = 0f)
{ return; }

    internal static void Assemble(Vector2 center)
{ return; }
}
