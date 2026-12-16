using ArknightsMod.Common.Particle;
using ArknightsMod.Common.Particle.T;
using Microsoft.Xna.Framework;
using System;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.Caster.CoreCasters;

internal static class CoreCasterVisuals
{
    internal static bool Ready()
    {
        if (Main.dedServ) return false;
        if (!CoreCasterArt.Ready) CoreCasterArt.Assign(n => ModContent.Request<Texture2D>(CoreCasterArt.Assets + n, AssetRequestMode.ImmediateLoad).Value);
        return true;
    }
    private static bool Visible(Vector2 at) => !Main.dedServ && ParticleManager.activeParticles.Count < 1100 &&
        Vector2.DistanceSquared(at, Main.screenPosition + new Vector2(Main.screenWidth, Main.screenHeight) / 2) < 1800 * 1800;
    private static void Add(Vector2 at, Vector2 drift, CoreCasterKind kind, int life, float size, int variant)
    {
        if (Visible(at)) new T_CoreCasterParticle(at, drift, kind, life, size, variant).Spawn();
    }
    internal static void Bolt(Projectile p, CoreCasterKind kind, int mode = 0)
        => CoreCastArt.Bolt(p, kind, mode);
    internal static void Retire(Projectile p, CoreCasterKind kind, int mode = 0)
    {
        // Keep only the trailing particles already laid along the actual path.
        if (Visible(p.Center)) CoreCastArt.Trail(p, kind, mode);
    }
    internal static void Trail(Projectile p, CoreCasterKind kind, int mode = 0)
    {
        if (Visible(p.Center)) CoreCastArt.Trail(p, kind, mode);
    }
    internal static void Muzzle(Vector2 at, Vector2 direction, CoreCasterKind kind, bool empowered, int mode = 0)
    {
        if (Visible(at)) CoreCastArt.Flash(at, direction, kind, mode, empowered, false);
    }
    internal static void Impact(Vector2 at, Vector2 velocity, CoreCasterKind kind, bool empowered = false, int mode = 0)
    {
        if (!Visible(at)) return;
        // Volcano and charged ignition own the splash, so each shell only needs its central spark here.
        if (kind == CoreCasterKind.Eyjafjalla && mode >= 2)
        {
            Add(at, Vector2.Zero, kind, 11, 25, 8);
            return;
        }
        CoreCastArt.Flash(at, velocity, kind, mode, empowered, true);
    }
    internal static void Burst(Vector2 at, CoreCasterKind kind, float radius)
    {
        if (!Visible(at)) return;
        Add(at, Vector2.Zero, kind, 28, radius, 2);
        for (int i = 0; i < (radius > 65 ? 14 : 7); i++)
        {
            Add(at, Main.rand.NextVector2Circular(5, 5) - Vector2.UnitY, kind, Main.rand.Next(16, 29), Main.rand.NextFloat(10, 20), 0);
            if (kind == CoreCasterKind.Eyjafjalla && i % 3 == 0)
                Add(at + Main.rand.NextVector2Circular(radius * .25f, radius * .15f), Main.rand.NextVector2Circular(.7f, .7f) - Vector2.UnitY,
                    kind, 36, radius * .7f, 1);
        }
    }
    internal static void Activate(Vector2 at, CoreCasterKind kind) => Burst(at, kind, kind == CoreCasterKind.Eyjafjalla ? 60 : 42);
    internal static void Mend(Vector2 at, Vector2 velocity) => Add(at, -velocity.SafeNormalize(Vector2.UnitX) * .2f,
        CoreCasterKind.Nightmare, 16, 7, 5);
    internal static void WindMote(Vector2 at, Vector2 velocity, float scale, bool spark) =>
        Add(at, velocity, CoreCasterKind.Hoolheyak, spark ? 19 : 24, (spark ? 7 : 13) * scale, spark ? 5 : 4);
    internal static void Brand(Vector2 center, float radius, float time, float opacity)
    {
        if (Ready()) CoreCasterArt.Brand(Main.spriteBatch, center - Main.screenPosition, radius, time, opacity);
    }
}
