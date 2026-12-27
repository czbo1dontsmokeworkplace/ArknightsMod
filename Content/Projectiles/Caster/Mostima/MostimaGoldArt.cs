using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;

namespace ArknightsMod.Content.Projectiles.Caster.Mostima;

// skchr_mostma_2: range_02 stays on the ground, range/fangkuia falls on each beat.
// Project the original vertical motion onto screen Y. Never rotate the hit rectangle.
internal static class MostimaGoldArt
{
    private const float Side = MostimaTimeLock.Side;
    private const string Edge = "TimeLock/mask_37_C", Flow = "TimeLock/flow_35_2",
        Flame = "TimeLock/flow_02_ab_02", Floor = "TimeLock/mostma_03", Spark = "TimeLock/star_18";
    private static readonly Color Amber = new(255, 139, 12), Sun = new(255, 208, 35), Hot = new(255, 245, 151);

    private static float Clamp(float t) => Math.Clamp(t, 0f, 1f);

    internal static void Draw(Vector2 center, int age, int duration, int Period, Vector2 caster)
{ if (age % Math.Max(Period, 1) == 0) global::ArknightsMod.Content.Projectiles.ClassicWeaponVisuals.DustAt(center, Color.Gold, 2); }

    internal static void Hit(Vector2 center, int age, float size)
{ global::ArknightsMod.Content.Projectiles.ClassicWeaponVisuals.DustAt(center, Color.Gold, 4); }
}
