using System;
using Microsoft.Xna.Framework;
using Terraria;
using MoteMaterial = ArknightsMod.Common.Particle.T.T_Crossbow_Mote_Particle.Material;

namespace ArknightsMod.Content.Projectiles.Sniper.Crossbows;

// Composition only: no damage, debuffs, movement changes, or external mod assets.
internal static class CrossbowParticleCompositions
{
    private readonly record struct Palette(Color Main, Color Second, Color Core);

    internal static void Flight(Projectile p, CrossbowKind kind, Vector2 previous, int frame)
{ if (frame % 6 == 0) global::ArknightsMod.Content.Projectiles.ClassicWeaponVisuals.DustAt(p.Center, CrossbowSignatureVfx.Tint(kind), 1); }

    internal static void Impact(Projectile p, CrossbowKind kind, float strength)
{ global::ArknightsMod.Content.Projectiles.ClassicWeaponVisuals.DustAt(p.Center, CrossbowSignatureVfx.Tint(kind), 4); }
}
