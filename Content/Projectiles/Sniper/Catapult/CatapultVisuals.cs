using System;
using ArknightsMod.Common.Particle.T;
using ArknightsMod.Content.Projectiles.Sniper.Artillery;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.Sniper.Catapult;

internal static class CatapultVisuals
{
    // 仓库内现有遮罩：未预乘RGBA，普通层NonPremultiplied，发光层Additive且保留Alpha。
    private const string Bloom = "ArknightsMod/Content/Projectiles/Sniper/Fiammetta/Assets/FiammettaExplosionBloom";
    private const string Ring = "ArknightsMod/Content/Textures/circle_03";
    private static readonly Color Amber = new(239, 148, 49);
    private static readonly Rectangle Pixel = new(0, 0, 1, 1);

    internal static void MuzzleFlash(Vector2 center, Vector2 aim)
{ global::ArknightsMod.Content.Projectiles.ClassicWeaponVisuals.DustAt(center, Amber, 3); }

    internal static void FlightTrail(Projectile shell)
{ if (shell.timeLeft % 5 == 0) global::ArknightsMod.Content.Projectiles.ClassicWeaponVisuals.DustAt(shell.Center, Color.Gray, 1); }

    internal static void Impact(Vector2 center, float radius)
{ global::ArknightsMod.Content.Projectiles.ClassicWeaponVisuals.DustAt(center, Amber, 5); }

    internal static void Explosion(Vector2 center, float diameter, float progress)
{ return; }
}
