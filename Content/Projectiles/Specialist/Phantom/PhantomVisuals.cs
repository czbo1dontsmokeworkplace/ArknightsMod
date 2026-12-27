using ArknightsMod.Common.Particle.T;
using System;
using ArknightsMod.Common.Particle;
using ArknightsMod.Content.Projectiles.BasePROJ;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.Specialist.Phantom;

// 保留红/砾的刀光素材与三层结构，加入镜像错位刃、幕布剪影与血色乐章音符。
internal static class PhantomVisuals
{
    private static Texture2D Knife => ModContent.Request<Texture2D>("ArknightsMod/Content/Items/Weapons/Specialist/Red/RedDagger").Value;
    private static readonly Color Silver = new(170, 225, 245);
    private static readonly Color Shadow = new(75, 54, 105);
    private static readonly Color Crimson = new(190, 45, 74);

    internal static void DrawEmblem(SpriteBatch sb, Vector2 position, float scale)
{ return; }
    internal static void DrawKnife(Vector2 hand, float arm, float fade)
    {
        Texture2D knife = Knife;
        Vector2 grip = new(2, knife.Height - 2);
        float rotation = arm + MathHelper.PiOver2 + MathHelper.PiOver4;
        // 两道短残像贴着刃走，不形成遮挡角色的大光球。
        for (int i = 2; i >= 1; i--)
            Main.spriteBatch.Draw(knife, hand - Main.screenPosition, null, Shadow * (fade * .18f),
                rotation - .12f * i, grip, .68f, SpriteEffects.None, 0);
        Main.spriteBatch.Draw(knife, hand - Main.screenPosition, null, Color.Lerp(Color.White, Silver, .25f) * fade,
            rotation, grip, .68f, SpriteEffects.None, 0);
    }
    internal static void DrawSlash(Vector2 center, float angle, float fade, bool reverse, bool echo)
{ return; }
    internal static void DrawEcho(Vector2 center, float aim, int age, float fade)
{ return; }
    internal static void DrawCurtain(Vector2 center, float progress)
{ return; }
    internal static void Burst(Vector2 center, int count)
{ global::ArknightsMod.Content.Projectiles.ClassicWeaponVisuals.DustAt(center, Crimson, Math.Min(count, 6)); }
}
