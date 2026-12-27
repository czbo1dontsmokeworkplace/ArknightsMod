using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;

namespace ArknightsMod.Content.Projectiles;

// Shared, lightweight visuals for weapon effects. Gameplay remains in each projectile.
internal static class ClassicWeaponVisuals
{
    internal static void DustAt(Vector2 position, Color color, int count = 3)
    {
        if (Main.dedServ) return;
        for (int i = 0; i < Math.Clamp(count, 1, 8); i++)
        {
            Dust dust = Dust.NewDustPerfect(position, DustID.MagicMirror,
                Main.rand.NextVector2Circular(2, 2), 100, color, .85f);
            dust.noGravity = true;
        }
    }

    internal static void Sprite(Vector2 position, float size, float rotation = 0,
        int type = ProjectileID.MagicMissile, Color? color = null)
    {
        if (Main.dedServ) return;
        Main.instance.LoadProjectile(type);
        Texture2D texture = TextureAssets.Projectile[type].Value;
        int height = texture.Height / Math.Max(1, Main.projFrames[type]);
        Rectangle frame = new(0, 0, texture.Width, height);
        float scale = Math.Clamp(size, 4, 64) / Math.Max(frame.Width, frame.Height);
        Main.EntitySpriteDraw(texture, position - Main.screenPosition, frame, color ?? Color.White,
            rotation, new Vector2(frame.Width, frame.Height) / 2, scale, SpriteEffects.None);
    }

    internal static void Line(Vector2 start, Vector2 end, float width, Color color)
    {
        if (Main.dedServ) return;
        Vector2 delta = end - start;
        if (delta.LengthSquared() < 1) return;
        Texture2D pixel = TextureAssets.MagicPixel.Value;
        Main.EntitySpriteDraw(pixel, start - Main.screenPosition, new Rectangle(0, 0, 1, 1),
            color, delta.ToRotation(), Vector2.Zero, new Vector2(delta.Length(), width), SpriteEffects.None);
    }
}
