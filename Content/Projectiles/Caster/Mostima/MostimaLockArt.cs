using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;

namespace ArknightsMod.Content.Projectiles.Caster.Mostima;

internal static class MostimaLockArt
{
    internal const int Side = 600;
    private const string Root = "TimeLock/mostma_sk2_";
    private static readonly Color Ice = new(133, 213, 255), Violet = new(145, 130, 252),
        Gold = new(255, 208, 129), White = new(223, 244, 255);

    internal static void Draw(Vector2 center, int age, float visibility)
{ if (age % 12 == 0) global::ArknightsMod.Content.Projectiles.ClassicWeaponVisuals.DustAt(center, Color.LightBlue, 2); }
}
