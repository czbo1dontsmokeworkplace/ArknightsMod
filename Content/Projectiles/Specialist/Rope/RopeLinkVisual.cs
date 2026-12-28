using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;

namespace ArknightsMod.Content.Projectiles.Specialist.Rope;

// Pure visual: tile-cut link samples follow the actual curve without stretching the link art.
internal static class RopeLinkVisual
{
    internal static int DrawSpan(Vector2 start, Vector2 end, int budget)
    {
        Vector2 d = end - start;
        float length = d.Length();
        if (!float.IsFinite(length) || length < .8f || length > 1220f || budget <= 0) return 0;
        Vector2 axis = d / length;
        Texture2D link = TextureAssets.Chain.Value;
        float natural = Math.Max(4, link.Height * .88f);
        int count = Math.Min(budget, (int)MathF.Ceiling(length / natural));
        float stretch = Math.Clamp(length / count / link.Height, .62f, 1.08f);
        int croppedH = Math.Clamp((int)MathF.Round(length / count / stretch), 1, link.Height);
        Rectangle crop = new(0, (link.Height - croppedH) / 2, link.Width, croppedH);
        Vector2 origin = new(link.Width * .5f, croppedH * .5f);
        for (int i = 0; i < count; i++)
        {
            Vector2 pos = Vector2.Lerp(start, end, (i + .5f) / count);
            if (!WorldGen.InWorld((int)(pos.X / 16), (int)(pos.Y / 16), 4) ||
                Collision.SolidCollision(pos - Vector2.One, 2, 2)) continue;
            Color color = Color.Lerp(Lighting.GetColor(pos.ToTileCoordinates()), new Color(174, 143, 164), .18f);
            Main.EntitySpriteDraw(link, pos - Main.screenPosition, crop, color, axis.ToRotation() - MathHelper.PiOver2,
                origin, new Vector2(.91f, stretch), SpriteEffects.None, 0);
        }
        return count;
    }
}
