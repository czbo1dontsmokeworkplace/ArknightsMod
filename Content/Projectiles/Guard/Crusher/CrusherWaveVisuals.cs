using System;
using ArknightsMod.Common.Particle;
using ArknightsMod.Common.Particle.T;
using ArknightsMod.Content.Items.Weapons.Guard.Crusher;
using ArknightsMod.Content.Projectiles.Charged;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;

namespace ArknightsMod.Content.Projectiles.Guard.Crusher;

internal static class CrusherWaveVisuals
{
    internal static void DrawWave(Projectile projectile, CrusherKind kind, float progress)
{ global::ArknightsMod.Content.Projectiles.ClassicWeaponVisuals.Sprite(projectile.Center, 36 * projectile.scale, projectile.rotation, Terraria.ID.ProjectileID.DD2OgreSmash, Color.White); }
    internal static void WaveMotes(Projectile projectile, CrusherKind kind)
{ if (projectile.timeLeft % 4 == 0) global::ArknightsMod.Content.Projectiles.ClassicWeaponVisuals.DustAt(projectile.Center, Color.Orange, 1); }
    internal static void Emission(Vector2 at, Vector2 velocity, CrusherKind kind)
{ global::ArknightsMod.Content.Projectiles.ClassicWeaponVisuals.DustAt(at, Color.Orange, 2); }
    internal static void CoreMote(Projectile projectile, CrusherKind kind)
{ return; }
    internal static void Impact(Vector2 point, CrusherKind kind, float size)
{ global::ArknightsMod.Content.Projectiles.ClassicWeaponVisuals.DustAt(point, Color.Orange, 5); }
    internal static void Dissipate(Vector2 point, float rotation, CrusherKind kind, float scale)
{ return; }
}
