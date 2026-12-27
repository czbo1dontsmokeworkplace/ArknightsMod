using ArknightsMod.Content.Projectiles.Caster.CoreCasters;
using Microsoft.Xna.Framework;
using Terraria;
using System;

namespace ArknightsMod.Content.Projectiles.Caster.Hoolheyak;

// The wind fields share the energy spell's textured clouds, palette and particle budget.
internal static class HoolheyakWindVisuals
{
    internal static void Bolt(Vector2 center, float rotation, float age, float scale)
{ global::ArknightsMod.Content.Projectiles.ClassicWeaponVisuals.Sprite(center, scale * 24, rotation, Terraria.ID.ProjectileID.MagicMissile); }
    internal static void Vortex(Vector2 center, float age, float scale, float opacity, int seed)
{ if (opacity > 0) { global::ArknightsMod.Content.Projectiles.ClassicWeaponVisuals.Sprite(center, scale * 48, 0, Terraria.ID.ProjectileID.WaterBolt); } }
    internal static void Mote(Vector2 position, Vector2 velocity, float scale) { return; }
    internal static void WindSpark(Vector2 position, Vector2 velocity, float scale) { return; }
    internal static void Burst(Vector2 center, Vector2 velocity, int count)
    {
        if (!Terraria.Main.dedServ)
            Terraria.Dust.NewDustPerfect(center, Terraria.ID.DustID.MagicMirror, null, 100, default, 0.85f);
    }
}
