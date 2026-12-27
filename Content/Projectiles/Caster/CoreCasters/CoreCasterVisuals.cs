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
    private static int DustFor(CoreCasterKind kind) => kind == CoreCasterKind.Eyjafjalla ? 6 : 15;
    internal static void Retire(Projectile p, CoreCasterKind kind, int mode = 0) => OperatorDust.Scatter(p.Center, DustFor(kind), 3);
    internal static void Trail(Projectile p, CoreCasterKind kind, int mode = 0) => OperatorDust.Scatter(p.Center, DustFor(kind), 1);
    internal static void Muzzle(Vector2 at, Vector2 direction, CoreCasterKind kind, bool empowered, int mode = 0)
        => OperatorDust.Scatter(at, DustFor(kind), empowered ? 6 : 3);
    internal static void Impact(Vector2 at, Vector2 velocity, CoreCasterKind kind, bool empowered = false, int mode = 0)
        => OperatorDust.Scatter(at, DustFor(kind), empowered ? 10 : 5);
    internal static void Burst(Vector2 at, CoreCasterKind kind, float radius) => OperatorDust.Scatter(at, DustFor(kind), 12);
    internal static void Activate(Vector2 at, CoreCasterKind kind) => Burst(at, kind, 40);
    internal static void Mend(Vector2 at, Vector2 velocity) => OperatorDust.Scatter(at, 172, 1);
    internal static void WindMote(Vector2 at, Vector2 velocity, float scale, bool spark) => OperatorDust.Scatter(at, 15, 1);
}
