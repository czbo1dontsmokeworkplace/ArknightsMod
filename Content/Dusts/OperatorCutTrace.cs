using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Dusts;

// A client-only cut mark. No hostile or friendly projectiles, immunity or extra hits.
public sealed class OperatorCutTrace : ModDust
{
    public override string Texture => "Terraria/Images/MagicPixel";
    private static Texture2D mask;
    private static Texture2D source;

    internal static void Emit(Vector2 center, float angle, Color color, float size = 1f)
    {
        if (Main.dedServ || Main.gameMenu || Vector2.DistanceSquared(Main.LocalPlayer.Center, center) > 2400f * 2400f) return;
        var cut = Dust.NewDustPerfect(center, ModContent.DustType<OperatorCutTrace>(), Vector2.Zero, 0, color, size);
        if (!cut.active || cut.type != ModContent.DustType<OperatorCutTrace>()) return;
        cut.noGravity = true;
        cut.noLight = true;
        cut.rotation = angle;
        cut.scale = size;
        cut.fadeIn = 0;
    }

    public override bool Update(Dust dust)
    {
        if (++dust.fadeIn >= 24) dust.active = false;
        return false;
    }

    // Vanilla uses subtractive green to get purple. Keep only coverage, so an
    // operator's warm or cold highlights work in the ordinary dust batch.
    private static Texture2D Coverage()
    {
        Main.instance.LoadProjectile(ProjectileID.LightsBane);
        var art = TextureAssets.Projectile[ProjectileID.LightsBane].Value;
        if (art == source && mask is { IsDisposed: false }) return mask;
        var px = new Color[art.Width * art.Height];
        art.GetData(px);
        for (int i = 0; i < px.Length; i++)
        {
            byte a = px[i].A;
            px[i] = new Color(a, a, a, a);
        }
        mask?.Dispose();
        mask = new Texture2D(art.GraphicsDevice, art.Width, art.Height);
        mask.SetData(px);
        source = art;
        return mask;
    }

    public override bool PreDraw(Dust dust)
    {
        Texture2D tex = Coverage();
        int h = tex.Height / 13;
        int frame = Math.Clamp((int)dust.fadeIn / 2, 0, 11);
        var rect = new Rectangle(0, frame * h, tex.Width, h);
        Vector2 origin = rect.Size() * .5f, center = dust.position - Main.screenPosition;
        float power = MathHelper.Clamp((24 - dust.fadeIn) / 13f, 0, 1);
        var tint = dust.color;
        tint.A = 0;
        Main.spriteBatch.Draw(tex, center, rect, tint * power, dust.rotation, origin,
            new Vector2(.50f, .75f) * dust.scale, SpriteEffects.None, 0);
        if (frame < 7)
        {
            var core = Color.Lerp(tint, Color.White, .62f);
            core.A = 0;
            Main.spriteBatch.Draw(tex, center, rect, core * (1 - frame / 7f), dust.rotation, origin,
                new Vector2(.40f, .31f) * dust.scale, SpriteEffects.None, 0);
        }
        return false;
    }

    public override void Unload()
    {
        var owned = mask;
        mask = source = null;
        if (owned != null) Main.QueueMainThreadAction(owned.Dispose);
    }
}
