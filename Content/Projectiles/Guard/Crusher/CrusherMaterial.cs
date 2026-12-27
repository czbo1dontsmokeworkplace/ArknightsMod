using System;
using ArknightsMod.Content.Items.Weapons.Guard.Crusher;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.Guard.Crusher;

internal static class CrusherMaterial
{
    internal static void Unload() { return; }
    internal static void DrawTrail(Vector2[] outer, Vector2[] inner, int samples, CrusherKind kind, float opacity)
{ return; }
    internal static void DrawSeal(Vector2 point, CrusherKind kind, float opacity, float charge, float gravity)
{ return; }
    internal static void DrawImpact(Vector2 point, Vector2 direction, CrusherKind kind, float progress, float strength)
{ return; }
    internal static void DrawAnchorExplosion(Vector2 point, float progress)
{ return; }
}
public sealed class CrusherVisualSystem : ModSystem
{
    public override void Unload() { CrusherMaterial.Unload(); CrusherWaveMaterial.Unload(); CrusherUpheavalVisuals.Unload(); CrusherVisuals.Unload(); }
}
