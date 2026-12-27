using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.Guard.Hellagur;

// Port of Fran ShiFu normal swings. Both weapons share one client-side mesh and material.
internal static class OdachiArc
{
    internal const int Samples = 97;
    private static Texture2D flow, erosion;

    internal static void Unload()
{ return; }

    internal static void Draw(Vector2 pivot, ReadOnlySpan<float> angles, float reach,
        Color shadow, Color energy, float strength, int style)
{ if (Main.dedServ || angles.Length == 0 || strength <= 0) return; float angle = angles[angles.Length / 2]; global::ArknightsMod.Content.Projectiles.ClassicWeaponVisuals.Sprite(pivot + angle.ToRotationVector2() * reach * .7f, reach * .65f, angle, Terraria.ID.ProjectileID.TerraBeam, energy * strength); }
}
