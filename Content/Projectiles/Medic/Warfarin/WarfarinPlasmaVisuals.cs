using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;

namespace ArknightsMod.Content.Projectiles.Medic.Warfarin;

// Purely visual Unstable Plasma material. Every element is a bounded sprite, never a world-length beam.
internal static class WarfarinPlasmaVisuals
{
    private static readonly Color Red = new(218, 9, 54, 0);
    private static readonly Color Dark = new(76, 2, 20, 0);
    private static readonly Color White = new(255, 199, 215, 0);

    internal static void ActivationBurst(Vector2 center)
{ global::ArknightsMod.Content.Projectiles.ClassicWeaponVisuals.DustAt(center, Color.Crimson, 5); }

    internal static void EmitAuraParticles(Vector2 center, float age)
{ if ((int)age % 12 == 0) global::ArknightsMod.Content.Projectiles.ClassicWeaponVisuals.DustAt(center, Color.Crimson, 1); }

    internal static void DrawActivationPulse(Vector2 center, float age, float fade)
{ return; }

    internal static void DrawAuraParticles(Vector2 center, float age, float fade, float pulse)
{ return; }

    internal static void DrawDressingDetails(Projectile projectile, float age, bool returning)
{ return; }

    internal static void DressingBurst(Vector2 center)
{ global::ArknightsMod.Content.Projectiles.ClassicWeaponVisuals.DustAt(center, Color.Crimson, 4); }
}
