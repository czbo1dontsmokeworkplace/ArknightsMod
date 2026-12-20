using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.ModLoader;

namespace ArknightsMod.Content;

// All arguments use world pixels. Draw within the current projectile batch.
// A zero-alpha RGB contribution adds light without obscuring silhouettes.
internal static class CombatLight
{
    private static Texture2D bloom;
    private static Texture2D Texture => bloom ??= ModContent.Request<Texture2D>(
        "ArknightsMod/Content/Textures/ShpcEnergy/BloomCircle",AssetRequestMode.ImmediateLoad).Value;
    internal static void Clear() => bloom=null;
    internal static Color Tint(Color c,float power) => new Color(c.R,c.G,c.B,(byte)0)*Math.Clamp(power,0,1);
    internal static void Spot(Vector2 point,float width,float height,float angle,Color c,float power)
    {
        if(Main.dedServ || !(width>0 && height>0 && power>.005f) ||
           !float.IsFinite(point.X+point.Y+angle+width+height))return;
        Texture2D t=Texture;
        Main.EntitySpriteDraw(t,point-Main.screenPosition,null,Tint(c,power),angle,t.Size()*.5f,
            new Vector2(width,height)/t.Size(),SpriteEffects.None);
    }
    internal static void Beam(Vector2 a,Vector2 b,float width,Color c,float power)
    {
        Vector2 v=b-a;
        float len=v.Length();
        if(Main.dedServ || !(len>.05f && len<1600 && width>0 && power>.005f))return;
        var t=Texture;
        Main.EntitySpriteDraw(t,a-Main.screenPosition,new Rectangle(t.Width/2,0,1,t.Height),
            Tint(c,power),v.ToRotation(),new Vector2(0,t.Height*.5f),new Vector2(len+.42f,width/t.Height),SpriteEffects.None);
    }
    // Taper both endpoints. Local x is the major axis; span can be signed.
    internal static void Arc(Vector2 c,float angle,float rx,float ry,float start,float span,
        float width,Color color,float power,int steps=16)
    {
        if(power<.01f || rx<1f || ry<1f)return;
        Vector2 x=angle.ToRotationVector2(),y=new(-x.Y,x.X);
        Vector2 Point(float a)=>c+x*(MathF.Cos(a)*rx)+y*(MathF.Sin(a)*ry);
        Vector2 prev=Point(start);
        for(int j=1;j<=steps;j++)
        {
            Vector2 at=Point(start+span*j/steps);
            float u=MathF.Sin(MathHelper.Pi*(j-.5f)/steps);
            Beam(prev,at,width*(.18f+.82f*u),color,power*(.45f+.55f*u));
            prev=at;
        }
    }
    internal static void Glint(Vector2 c,float angle,float size,Color color,float f)
    {
        Spot(c,size,size,angle,color,f*.56f);
        Spot(c,size*1.5f,size*.11f,angle,Color.White,f);
        Spot(c,size*.12f,size*.71f,angle,color,f);
    }
}
public sealed class CombatLightCache : ModSystem
{
    public override void Unload()=>CombatLight.Clear();
}
