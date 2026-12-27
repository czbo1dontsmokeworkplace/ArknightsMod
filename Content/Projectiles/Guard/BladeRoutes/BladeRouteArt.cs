using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.Guard.BladeRoutes;

internal static class BladeRouteArt
{
    internal static Texture2D Read(string path) { return ModContent.Request<Texture2D>(path, ReLogic.Content.AssetRequestMode.ImmediateLoad).Value; }
    private static Texture2D Mask(string name) => Read("ArknightsMod/Content/Textures/OperatorVfx/" + name);
    internal static void Icon(SpriteBatch batch, int kind, Vector2 position, Color color, float size, float rotation = 0)
    {
        Texture2D texture = Read(BladeRouteRules.WeaponTexture(kind));
        batch.Draw(texture, position, null, color, rotation, texture.Size() * .5f, size / Math.Max(texture.Width, texture.Height), SpriteEffects.None, 0);
    }
    internal static void Blade(Vector2 center, float angle, float length, int kind, Color color)
    {
        Texture2D texture = Read(BladeRouteRules.WeaponTexture(kind));
        Vector2 grip = kind == 7 ? new(texture.Width - 8, 8) : new(6, texture.Height - 6);
        Vector2 axis = (kind == 7 ? new Vector2(1, texture.Height - 1) : new Vector2(texture.Width - 3, 3)) - grip;
        Main.spriteBatch.Draw(texture, center - Main.screenPosition, null, color, angle - axis.ToRotation(), grip, length / axis.Length(), SpriteEffects.None, 0);
    }
    internal static void Aura(Vector2 center, float angle, float scale, float progress, int kind, float direction,Color lightColor)
{ Main.instance.LoadProjectile(ProjectileID.TrueExcalibur);
 var tex = TextureAssets.Projectile[ProjectileID.TrueExcalibur].Value;
 var frame = tex.Frame(1, 4);
 Main.spriteBatch.Draw(tex, center - Main.screenPosition, frame, BladeRouteRules.Theme(kind) * Math.Clamp(progress * 3, 0, 1),
 angle, frame.Size() * .5f, scale, direction < 0 ? SpriteEffects.FlipVertically : SpriteEffects.None, 0); }
    private static void Sprite(string name, Vector2 at, Vector2 size, Color color, float angle = 0)
    {
        Texture2D texture = Mask(name);
        Main.spriteBatch.Draw(texture, at - Main.screenPosition, null, color, angle, texture.Size() * .5f, size / texture.Size(), SpriteEffects.None, 0);
    }
    internal static void Slash(Vector2 center, float angle, float progress, int kind)
{ global::ArknightsMod.Content.Projectiles.ClassicWeaponVisuals.Sprite(center, 42, angle, ProjectileID.TrueExcalibur, BladeRouteRules.Theme(kind)); }
    internal static void SwordmasterWave(Projectile wave)
{ global::ArknightsMod.Content.Projectiles.ClassicWeaponVisuals.Sprite(wave.Center, 36 * wave.scale, wave.rotation, ProjectileID.TrueExcalibur, BladeRouteRules.Theme((int)wave.ai[0])); }
    internal static void Wave(Projectile q)
{ Main.instance.LoadProjectile(ProjectileID.TerraBlade2Shot);
 var tex = TextureAssets.Projectile[ProjectileID.TerraBlade2Shot].Value;
 var frame = tex.Frame(1, 4);
 Main.spriteBatch.Draw(tex, q.Center - Main.screenPosition, frame, BladeRouteRules.Theme((int)q.ai[0]), q.rotation, frame.Size() * .5f, q.scale, SpriteEffects.None, 0); }
    internal static void Bolt(Projectile q)
{ global::ArknightsMod.Content.Projectiles.ClassicWeaponVisuals.Sprite(q.Center, 22 * q.scale, q.rotation, ProjectileID.MagicMissile, BladeRouteRules.Theme((int)q.ai[0])); }
    internal static void Mote(Vector2 at, int kind)
    {
        if (Main.dedServ) return;
        Dust dust = Dust.NewDustPerfect(at, DustID.FireworksRGB, Main.rand.NextVector2Circular(1.7f, 1.7f), 110, BladeRouteRules.Theme(kind), .65f);
        dust.noGravity = true;
    }
    internal static void Impact(Vector2 at, int kind)
    {
        if (!Terraria.Main.dedServ)
            Terraria.Dust.NewDustPerfect(at, Terraria.ID.DustID.MagicMirror, null, 100, default, 0.85f);
    }
}
