using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;

namespace ArknightsMod.Content.Projectiles;

internal static class ClassicWeaponSprite
{
    // Keep the mod projectile for collision and networking. Draw a single vanilla frame.
    internal static bool Draw(Projectile shot, int spriteId, Color tint)
    {
        Main.instance.LoadProjectile(spriteId);
        var texture = TextureAssets.Projectile[spriteId].Value;
        int count = System.Math.Max(1, Main.projFrames[spriteId]);
        var frame = texture.Frame(1, count, 0, (shot.timeLeft / 5 % count + count) % count);
        Main.EntitySpriteDraw(texture, shot.Center - Main.screenPosition, frame, tint,
            shot.velocity.ToRotation() + MathHelper.PiOver2, frame.Size() * 0.5f,
            shot.scale, SpriteEffects.None);
        return false;
    }
}
