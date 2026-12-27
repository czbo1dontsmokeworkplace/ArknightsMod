using System;
using ArknightsMod.Content.Items.Weapons.Caster;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;

namespace ArknightsMod.Content.Projectiles.Caster.Ebenholz;

// 使用本地几何和透明边缘的程序纹理；不引用灾厄资源，也不改变外部 SpriteBatch 状态。
internal static class EbenholzVisuals
{
    internal static readonly Color Gold = new(214, 179, 113);
    private static readonly Color Ivory = new(250, 232, 201);
    private static readonly Rectangle Pixel = new(0, 0, 1, 1);
    internal static void Line(Vector2 a, Vector2 b, Color color, float width)
    {
        Vector2 delta = b - a;
        float length = delta.Length();
        if (!float.IsFinite(a.X) || !float.IsFinite(a.Y) || !float.IsFinite(length) || length < .01f || length > 96f) return;
        Main.EntitySpriteDraw(TextureAssets.MagicPixel.Value, a - Main.screenPosition, Pixel, color,
            delta.ToRotation(), new Vector2(0f, .5f), new Vector2(length, MathHelper.Clamp(width, .35f, 10f)), SpriteEffects.None);
    }
    internal static Color Light(Color color, float opacity) { return color * MathHelper.Clamp(opacity, 0f, 1f); }
    internal static void Soft(Vector2 center, float radius, Color color)
{ return; }
    internal static void Cube(Vector2 center, float radius, float time, int seed, float opacity = 1f)
{ if (opacity > 0) { global::ArknightsMod.Content.Projectiles.ClassicWeaponVisuals.Sprite(center, radius * 3, 0, Terraria.ID.ProjectileID.CrystalShard); } }
    internal static void Arc(Vector2 center, float radius, float start, float sweep, float squash, Color color, float width)
{ return; }
    internal static void Trail(Projectile p, bool wisp)
{ return; }
    internal static void Well(Vector2 center, float age, float amount, int seed)
{ global::ArknightsMod.Content.Projectiles.ClassicWeaponVisuals.Sprite(center, 32, 0, Terraria.ID.ProjectileID.CrystalShard); }
    internal static void Explosion(Vector2 center, float progress, float radius, int seed)
{ if (progress < .05f) global::ArknightsMod.Content.Projectiles.ClassicWeaponVisuals.DustAt(center, Gold, 5); }
    internal static void Scatter(Vector2 center, int count, float speed)
    {
        if (!Terraria.Main.dedServ)
            Terraria.Dust.NewDustPerfect(center, Terraria.ID.DustID.MagicMirror, null, 100, default, 0.85f);
    }
}
