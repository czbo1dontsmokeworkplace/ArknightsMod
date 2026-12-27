using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ModLoader;
using ArknightsMod.Content.Projectiles;

namespace ArknightsMod.Content.Projectiles.Sniper.Typhon;

internal static class TyphonAstralVisuals
{
    private const string Arrow = "ArknightsMod/Content/Projectiles/Sniper/Typhon/TyphonArrow";
    internal static Color Tint(float phase) => new(190, 105, 240);
    internal static Color DarkTint(float amount) => Color.Lerp(new Color(78, 24, 112), new Color(7, 3, 13), MathHelper.Clamp(amount, 0, 1));
    internal static int ArrowLength => ModContent.Request<Texture2D>(Arrow).Value.Height;
    internal static void Unload() { }

    internal static void DrawHead(Vector2 center, float rotation, float scale, float phase, float opacity = 1, float flash = 0)
        => DrawArrow(center, rotation, scale, phase, true, opacity, flash);

    internal static void DrawArrow(Vector2 center, float rotation, float scale, float phase, bool outlined, float opacity = 1, float flash = 0)
    {
        if (Main.dedServ) return;
        Texture2D arrow = ModContent.Request<Texture2D>(Arrow).Value;
        Main.EntitySpriteDraw(arrow, center - Main.screenPosition, null, Color.White * opacity,
            rotation + MathHelper.PiOver2, arrow.Size() * .5f, scale, SpriteEffects.None);
    }

    internal static void DrawShot(Projectile projectile)
        => DrawArrow(projectile.Center, projectile.rotation, projectile.scale, 0, false);
    internal static void DrawTrail(Projectile projectile) { }

    internal static void Fire(Vector2 center, Vector2 aim, bool large)
        => ClassicWeaponVisuals.DustAt(center, new Color(190, 105, 240), large ? 5 : 3);

    internal static void Flight(Projectile projectile)
    {
        if (!Main.dedServ && projectile.timeLeft % 5 == 0)
            ClassicWeaponVisuals.DustAt(projectile.Center, new Color(190, 105, 240), 1);
    }
}
