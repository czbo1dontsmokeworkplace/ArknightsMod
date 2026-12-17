global using ArtsPulse = ArknightsMod.Common.VisualEffects.ArtsPulse;
using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ModLoader;

namespace ArknightsMod.Common.VisualEffects;

// Local masks only. Premultiplied light layers keep the caller's sprite batch intact.
internal static class ArtsPulse
{
    internal static readonly Color Azure = new(47, 157, 255), Ice = new(115, 245, 255),
        Mint = new(35, 246, 183), Gold = new(255, 211, 58), Flame = new(255, 74, 15);
    private const string Folder = "ArknightsMod/Content/Textures/OperatorVfx/";
    internal static void Mask(string name, Vector2 center, Vector2 size, float angle, Color tint, float energy)
    {
        if (energy <= .001f) return;
        if (name == "RuptureRing")
        {
            StrikeLight.Ring(center, size.X * .46f, angle, size.Y / Math.Max(1, size.X), tint, energy);
            return;
        }
        Texture2D tex = ModContent.Request<Texture2D>(Folder + name).Value;
        tint.A = 0;
        Main.EntitySpriteDraw(tex, center - Main.screenPosition, null, tint * energy, angle,
            tex.Size() * .5f, size / tex.Size(), SpriteEffects.None);
    }
    internal static void Line(Vector2 a, Vector2 b, float width, Color tint, float energy, bool solid = false)
    {
        if (!solid) tint.A = 0;
        Vector2 delta = b - a;
        Main.EntitySpriteDraw(TextureAssets.MagicPixel.Value, a - Main.screenPosition, new Rectangle(0,0,1,1),
            tint * energy, delta.ToRotation(), new Vector2(0,.5f), new Vector2(delta.Length(),width),SpriteEffects.None);
    }
    // Narrow, swept crescents with separate hot edge and translucent wake.
    internal static void Arc(Vector2 c, float direction, float radius, float span, float width, Color body,
        Color edge, float opacity, float flatten = 1f)
    {
        if (opacity <= 0) return;
        Vector2 forward = direction.ToRotationVector2(), side = new(-forward.Y,forward.X);
        Vector2 Point(float angle) => c + radius * (forward * (MathF.Cos(angle) * flatten + 1 - flatten) + side * MathF.Sin(angle));
        Vector2 prev = Point(-span * .5f);
        for (int i=1; i<=24; i++)
        {
            float t=(i-.5f)/24, taper=MathF.Sin(t*MathHelper.Pi);
            Vector2 next=Point(span*(i/24f-.5f));
            Line(prev,next,width*taper,body,opacity*taper*.48f);
            Line(prev,next,Math.Max(1,width*.18f*taper),edge,opacity*taper);
            prev=next;
        }
    }
    internal static void Ripple(Vector2 c,float radius,float t,Color core,Color rim,float opacity=1)
    {
        t = Math.Clamp(t,0,1);
        float fade=(1-t)*opacity, r=radius*(1-MathF.Pow(1-t,3));
        Mask("RuptureRing",c,new Vector2(2*r),t*.2f,rim,fade);
        Mask("OrbitSmear",c,new Vector2(1.7f*r),-t*1.4f,core,fade*.6f);
        Mask("StarCore",c,new Vector2(radius*1.55f,radius*.86f)*(1-t*.6f),0,core,fade*1.4f);
        Mask("LinearSpark",c,new Vector2(radius*2.3f,25*(1-t)),0,Color.White,fade*fade);
        for(int i=0;i<12;i++)
        {
            float a=i*2.39996f;
            Vector2 dir=a.ToRotationVector2(), pos=c+dir*r*(.65f+.33f*(i%4)/3);
            Mask("StarCore",pos,new Vector2(8+4*(i%3)),a,rim,fade);
            Line(pos-dir*radius*.12f*fade,pos,1.6f,core,fade);
        }
    }
}
