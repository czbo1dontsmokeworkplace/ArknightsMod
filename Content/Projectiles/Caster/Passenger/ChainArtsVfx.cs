using System;
using ArknightsMod.Common.VisualEffects;
using ArknightsMod.Common.Particle;
using ArknightsMod.Common.Particle.T;
using Microsoft.Xna.Framework;
using Terraria;

namespace ArknightsMod.Content.Projectiles.Caster.Passenger;

internal static class ChainArtsVfx
{

    // Each flying discharge travels at a fixed speed. Measure the middle of each emitted
    // segment in pixels so the three staves reach their full spread after the same ten tiles.
    internal static float Spread(float pixels) =>
        MathHelper.SmoothStep(.19f, 1f, Math.Clamp(pixels / (10f * 16f), 0f, 1f));

    internal static void Flight(Vector2 start, Vector2 end, float scale, int phase, int seed, LightningPalette palette, int tier)
{ return; }

    internal static void Discharge(Vector2 start, Vector2 end, float intensity, LightningPalette palette)
{ global::ArknightsMod.Content.Projectiles.ClassicWeaponVisuals.DustAt(Vector2.Lerp(start, end, .5f), palette.Edge, 2); }

    internal static void Hop(Vector2 start, Vector2 end, float scale, float intensity, int seed, int tier, LightningPalette palette, bool target)
{ global::ArknightsMod.Content.Projectiles.ClassicWeaponVisuals.DustAt(end, palette.Edge, target ? 4 : 2); }

    internal static void Impact(Vector2 center, float intensity, int tier, LightningPalette palette)
    {
        if (!Terraria.Main.dedServ)
            Terraria.Dust.NewDustPerfect(center, Terraria.ID.DustID.MagicMirror, null, 100, default, 0.85f);
    }
}
