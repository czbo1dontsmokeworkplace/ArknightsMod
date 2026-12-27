using System;
using ArknightsMod.Common.Particle;
using ArknightsMod.Common.Particle.T;
using ArknightsMod.Content.Items.Weapons.Charged;
using Microsoft.Xna.Framework;
using Terraria;

namespace ArknightsMod.Content.Projectiles.Charged;

internal static class ChargedSniperFlightVisuals
{
    private const float SampleSpacing = 6f;
    private const float Wavelength = 192f;

    internal static bool UsesHelix(ChargedOperatorKind kind) => kind is
        ChargedOperatorKind.Firewatch;

    internal static void EmitHelix(Projectile projectile, ChargedOperatorKind kind, float traveled)
    {
        if (!Terraria.Main.dedServ)
            Terraria.Dust.NewDustPerfect(projectile.Center, Terraria.ID.DustID.MagicMirror, null, 100, default, 0.85f);
    }

    private static Vector2 Offset(Vector2 aim, Vector2 normal, float phase) =>
        aim * (-MathF.Sin(phase) * 7.5f) + normal * (MathF.Cos(phase) * 15f);
}
