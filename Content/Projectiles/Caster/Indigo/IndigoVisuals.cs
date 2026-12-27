using ArknightsMod.Common.Particle.T;
using ArknightsMod.Content.Items.Weapons.Caster;
using System;
using ArknightsMod.Common.Particle;
using ArknightsMod.Common.VisualEffects;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;

namespace ArknightsMod.Content.Projectiles.Caster.Indigo;

// 淡紫色水光：透明液体轮廓、弧形焦散、珍珠高光与水纹。
// 只使用现有纹理和局部曲线，不切换 SpriteBatch，不依赖额外技能图或全屏滤镜。
internal static class IndigoVisuals
{
    internal static readonly Color Lilac = new(184, 157, 247);
    internal static readonly Color Pearl = new(235, 225, 255);
    private static readonly Color Blue = new(148, 210, 245);
    private static readonly Color Deep = new(58, 42, 109);
    private static readonly Rectangle Pixel = new(0, 0, 1, 1);

    internal static Color Light(Color color, float opacity)
{ return color * MathHelper.Clamp(opacity, 0f, 1f); }

    internal static void Ripple(Vector2 center, float radius, float phase, float squash, Color color, float width)
{ return; }

    internal static void Droplet(Vector2 center, float radius, float time, int seed, float rotation, float opacity = 1f)
{ global::ArknightsMod.Content.Projectiles.ClassicWeaponVisuals.Sprite(center, radius * 2, rotation, Terraria.ID.ProjectileID.WaterBolt); }

    internal static void Trail(Projectile projectile, bool wisp)
{ return; }

    internal static void Scatter(Vector2 center, int count, float speed)
    {
        if (!Terraria.Main.dedServ)
            Terraria.Dust.NewDustPerfect(center, Terraria.ID.DustID.MagicMirror, null, 100, default, 0.85f);
    }

    internal static void Muzzle(Vector2 center, Vector2 aim, bool charged)
    {
        if (!Terraria.Main.dedServ)
            Terraria.Dust.NewDustPerfect(center, Terraria.ID.DustID.MagicMirror, null, 100, default, 0.85f);
    }

    internal static void Explosion(Vector2 center, float progress, float radius, int seed)
{ if (progress < .05f) global::ArknightsMod.Content.Projectiles.ClassicWeaponVisuals.DustAt(center, Lilac, 5); }

    internal static void SkillAura(Vector2 center, float age, int mode, float bloom)
{ return; }

    internal static void Seal(Vector2 center, float radius, float age, float opacity)
{ return; }
}
