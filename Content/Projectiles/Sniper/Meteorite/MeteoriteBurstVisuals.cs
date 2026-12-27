using System;
using ArknightsMod.Content.Projectiles.Sniper.Artillery;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.Sniper.Meteorite;

internal static class MeteoriteBurstVisuals
{
    private static readonly Color Ochre = new(185, 135, 58);
    private static readonly Color Sand = new(230, 194, 119);
    internal static void DustBurst(Vector2 center, float radius)
    {
        if (Main.dedServ) return;
        int count = ArtilleryImpactVisuals.BoostCount(24);
        for (int i = 0; i < count; i++)
        {
            Vector2 direction = (i * MathHelper.TwoPi / count + Main.rand.NextFloat(-.12f, .12f)).ToRotationVector2();
            Vector2 velocity = direction * Main.rand.NextFloat(3f, 11f) * ArtilleryImpactVisuals.ParticleIntensity;
            Dust dust = Dust.NewDustPerfect(center + direction * Main.rand.NextFloat(5f, radius * .42f),
                i % 4 == 0 ? DustID.Dirt : DustID.Sand, velocity, 65, i % 3 == 0 ? Sand : Ochre,
                Main.rand.NextFloat(1.1f, 1.9f));
            dust.noGravity = i % 3 != 0;
            if (i % 5 == 0)
            {
                Dust smoke = Dust.NewDustPerfect(center + direction * radius * .15f, DustID.Smoke,
                    velocity * .55f - Vector2.UnitY, 140, new Color(125, 101, 65), Main.rand.NextFloat(1.4f, 2.1f));
                smoke.noGravity = true;
            }
        }
    }
}