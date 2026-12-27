using ArknightsMod.Common.Particle.T;
using ArknightsMod.Content.Items.Weapons.Caster;
using System;
using ArknightsMod.Common.Particle;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.Caster.Harmonie;

// 青绿乐谱与香槟金音符，直接复用已有音符纹理；不创建技能图标，也不切换 SpriteBatch。
internal static class HarmonieVisuals
{
    internal static readonly Color Mint = new(126, 237, 191);
    internal static readonly Color Gold = new(249, 220, 155);
    private static readonly Color Ivory = new(240, 255, 224);
    private static readonly Color Teal = new(43, 104, 100);
    private const string NoteRoot = "ArknightsMod/Content/Projectiles/Guard/Saki/Note";
    internal static string NotePath(int seed) => NoteRoot + (1 + (seed & int.MaxValue) % 4);
    internal static Color Light(Color color, float opacity)
{ return color * MathHelper.Clamp(opacity, 0f, 1f); }
    internal static void Ripple(Vector2 center, float radius, float phase, float squash, Color color, float width)
{ return; }

    internal static void Note(Vector2 center, float radius, float time, int seed, float flightRotation, float opacity = 1f)
{ if (Main.dedServ || opacity <= 0) return;
 var tex = ModContent.Request<Texture2D>(NotePath(seed)).Value;
 Main.EntitySpriteDraw(tex, center - Main.screenPosition, null, Color.White * Math.Clamp(opacity, 0f, 1f), flightRotation,
 tex.Size() * .5f, Math.Clamp(radius * 2 / Math.Max(tex.Width, tex.Height), .1f, 2f), SpriteEffects.None); }

    internal static void Trail(Projectile projectile, bool echo)
{ return; }

    internal static void Staff(Vector2 center, float width, float age, float opacity)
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
{ if (progress < .05f) global::ArknightsMod.Content.Projectiles.ClassicWeaponVisuals.DustAt(center, Mint, 5); }

    internal static void SkillAura(Vector2 center, float age, int mode, float bloom)
{ return; }

    internal static void Resonance(Vector2 center, float radius, float age, float remaining)
{ return; }
}
