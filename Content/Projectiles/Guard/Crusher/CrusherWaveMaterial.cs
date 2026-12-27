using System;
using ArknightsMod.Content.Items.Weapons.Guard.Crusher;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.Guard.Crusher;

internal static class CrusherWaveMaterial
{
    internal const float CoreWidthMultiplier = 2f;
    internal static void Unload() { return; }
    internal static void DrawRim(Projectile projectile, CrusherKind kind)
{ return; }
    internal static void DrawCore(Projectile projectile, Vector2[] history, int samples, CrusherKind kind)
{ global::ArknightsMod.Content.Projectiles.ClassicWeaponVisuals.Sprite(projectile.Center, 38 * projectile.scale, projectile.rotation, Terraria.ID.ProjectileID.TerraBeam, CrusherRules.Tint(kind) * projectile.Opacity); }
    internal static void DrawAnchorTrail(Projectile projectile,Vector2[] history,int samples)
{ return; }
    internal static void DrawUpheavalTrail(Projectile projectile, Vector2[] history, int samples, CrusherKind kind)
{ return; }
}
