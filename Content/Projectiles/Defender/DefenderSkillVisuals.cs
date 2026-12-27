using ArknightsMod.Common.Particle;
using ArknightsMod.Common.Particle.T;
using ArknightsMod.Common.VisualEffects;
using Microsoft.Xna.Framework;
using Terraria;

namespace ArknightsMod.Content.Projectiles.Defender;

internal static class DefenderSkillVisuals
{
    internal static void Burst(Vector2 center, Color color, int count = 10)
{ global::ArknightsMod.Content.Projectiles.ClassicWeaponVisuals.DustAt(center, color, System.Math.Min(count, 6)); }

    internal static void Swing(Player owner, Vector2 tip, int age)
{ if (age % 8 == 0) global::ArknightsMod.Content.Projectiles.ClassicWeaponVisuals.DustAt(tip, DefenderRules.Color(owner.HeldItem), 1); }

    internal static void Field(Vector2 center, float radius, DefenderAreaKind kind, Color color, int age)
{ if (age % 12 == 0) global::ArknightsMod.Content.Projectiles.ClassicWeaponVisuals.DustAt(center + Main.rand.NextVector2Circular(radius, radius * .45f), color, 2); }
}
