using ArknightsMod.Common.Particle.T;
using System;
using ArknightsMod.Common.VisualEffects;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;

namespace ArknightsMod.Content.Projectiles.Caster.Mostima;

// References: SupernovaStealthBoom's implosion / directional sparks / smoke, and
// DestructionStar.Explode's layered bloom, expanding ring and lingering dark volume.
// Azafure, LLC: https://github.com/CalamityTeam/CalamityModPublic
// Reimplemented with local resources and Arknights Particle; no runtime dependency.
internal static class MostimaClockExplosion
{
    internal static void Draw(Vector2 center, float age, float fade = 1f, float scale = 1f, float gold = 0f)
{ if (age < 2) global::ArknightsMod.Content.Projectiles.ClassicWeaponVisuals.DustAt(center, gold > .5f ? Color.Gold : Color.LightBlue, 6); }
    internal static void Emit(Vector2 center, int beat, float scale = 1f, float gold = 0f, bool intensified = false)
{ global::ArknightsMod.Content.Projectiles.ClassicWeaponVisuals.DustAt(center, gold > .5f ? Color.Gold : Color.LightBlue, intensified ? 6 : 3); }
}
