global using StrikeLight = ArknightsMod.Common.VisualEffects.StrikeLight;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;
using Terraria.ModLoader;

namespace ArknightsMod.Common.VisualEffects;

// Procedural masks. RGB with zero alpha adds light in a premultiplied world batch.
// A normal-alpha coloured underlay keeps the rim readable against daylight.
internal static class StrikeLight
{
    private enum Shape { Glow, Blade, Disk, Ring, Facets, Crescent, Ink }
    private static readonly Texture2D[] masks = new Texture2D[7];
    internal static void Release()
    {
        for (int i=0; i<masks.Length; i++)
        {
            Texture2D tex = masks[i];
            masks[i] = null;
            if (tex != null) Main.QueueMainThreadAction(tex.Dispose);
        }
    }
    private static Texture2D Texture(Shape kind)
    {
        int slot = (int)kind;
        if (masks[slot] is { IsDisposed:false } ready && ready.GraphicsDevice == Main.instance.GraphicsDevice)
            return ready;
        int size = kind is Shape.Crescent or Shape.Ring ? 384 : 192;
        var pixels = new Color[size*size];
        for (int j=0; j<size; j++)
        for (int i=0; i<size; i++)
        {
            float x=(2*i+1f)/size-1, y=(2*j+1f)/size-1;
            float r=MathF.Sqrt(x*x+y*y), a=MathF.Atan2(y,x);
            float u=MathF.Abs(x), v=MathF.Abs(y);
            float f=0;
            switch (kind)
            {
                case Shape.Glow:
                    f=MathF.Pow(Math.Max(0,1-r),3.1f);
                    break;
                case Shape.Blade:
                    // Four sharp sides with a tiny penumbra. The tip is narrower than the base.
                    float h=MathF.Pow(1-u,1.6f);
                    f=Math.Clamp((h-v)*16,0,1)*(.97f-u*.32f)+.22f*MathF.Exp(-4*v-3*u);
                    break;
                case Shape.Disk:
                    f=Math.Clamp((.965f-r)*38,0,1)*(.52f+.48f*r*r);
                    break;
                case Shape.Ring:
                    float z=MathF.Abs(.945f-r);
                    f=(MathF.Exp(-z*150)+.3f*MathF.Exp(-z*24))*(.83f+.17f*MathF.Cos(5*a));
                    break;
                case Shape.Facets:
                    float phase=MathF.Floor((a+MathF.PI)*5.23f);
                    float grain=.55f+.45f*MathF.Sin(phase*89.7f);
                    f=grain*Math.Clamp((.94f-r)*65,0,1)*Math.Clamp((r-.18f-.35f*grain)*3,0,1)
                        *(.65f+.35f*MathF.Sin(a*57+r*8));
                    break;
                case Shape.Crescent:
                    float envelope=Math.Clamp(1-MathF.Abs(a)/1.42f,0,1);
                    float breadth=.013f+.34f*MathF.Sqrt(envelope);
                    f=Math.Clamp((.95f-r)*75,0,1)*MathF.Pow(Math.Clamp(1-(.95f-r)/breadth,0,1),1.55f)
                        *Math.Min(1,envelope*7);
                    break;
                case Shape.Ink:
                    f=Math.Clamp((.70f+.12f*MathF.Sin(5*a)+.08f*MathF.Cos(9*a)+.07f*MathF.Sin(17*a)-r)*40,0,1);
                    break;
            }
            pixels[j*size+i]=Color.White*Math.Clamp(f,0,1);
        }
        var tex=new Texture2D(Main.instance.GraphicsDevice,size,size);
        tex.SetData(pixels);
        return masks[slot]=tex;
    }

    private static void Stamp(Shape mask,Vector2 point,Vector2 size,float turn,Color color,float energy,bool pigment=false)
    {
        if (energy<.005f || size.X<=0 || size.Y<=0 || Main.dedServ) return;
        var tex=Texture(mask);
        if (!pigment) color.A=0;
        Main.EntitySpriteDraw(tex,point-Main.screenPosition,null,color*energy,turn,
            tex.Size()*.5f,size/tex.Size(),SpriteEffects.None);
    }
    internal static void Halo(Vector2 p,float diameter,Color hue,float power)
        => Stamp(Shape.Glow,p,new Vector2(diameter),0,hue,power);
    internal static void Lens(Vector2 p,float radius,Color hue,float power,float turn=0,float aspect=1)
    {
        Vector2 size=new Vector2(radius*2.1f,radius*2.1f*aspect);
        Stamp(Shape.Disk,p,size,turn,hue,power*.82f,true);
        Stamp(Shape.Facets,p,size,turn,hue,power*.68f);
        Stamp(Shape.Ring,p,size,turn,Color.Lerp(hue,Color.White,.52f),power);
    }
    internal static void Ring(Vector2 p,float radius,float angle,float aspect,Color hue,float power)
        => Stamp(Shape.Ring,p,new Vector2(radius*2.1f,radius*aspect*2.1f),angle,hue,power);
    internal static void Fleck(Vector2 p,Vector2 size,float angle,Color color,float power)
        => Stamp(Shape.Ink,p,size,angle,color,power,true);
    internal static void Ray(Vector2 p,float angle,float length,float thickness,Color hue,float power,bool solid=false)
        => Stamp(Shape.Blade,p,new Vector2(length,thickness),angle,hue,power,solid);
    internal static void Star(Vector2 p,float scale,float angle,Color hue,float power)
    {
        Halo(p,scale*2.55f,hue,power*.94f);
        for(int k=0;k<4;k++)
        {
            float a=angle+k*MathHelper.PiOver4;
            float length=scale*(k==0?1.72f:k==2?1.33f:k==1?.88f:1.05f);
            float width=scale*((k&1)==0?.19f:.115f);
            Ray(p,a,length*1.06f,width*1.55f,hue,power*.84f);
            Ray(p,a,length,width,Color.White,power);
        }
        Halo(p,scale*.47f,Color.White,power);
    }
    internal static void Slash(Vector2 pivot,float radius,float angle,Color shade,Color light,float power,float squash=1f)
    {
        Vector2 size=new Vector2(2.1f*radius,2.1f*radius*squash);
        Stamp(Shape.Crescent,pivot,size,angle,shade,power*.92f,true);
        Stamp(Shape.Crescent,pivot,size*.991f,angle,light,power*.76f);
        Stamp(Shape.Crescent,pivot,size*.905f,angle,shade,power*.46f);
        Stamp(Shape.Crescent,pivot,size*1.035f,angle,light,power*.23f);
    }
    // The dial is anchored to the caster. It opens towards the struck area.
    internal static void TimeFan(Vector2 pivot,Vector2 center,float t,float opacity)
    {
        float facing=(center-pivot).ToRotation(), fade=opacity*(1-t*t);
        float range=Math.Clamp(Vector2.Distance(pivot,center)+105,230,640);
        float r=range*(.30f+.70f*(1-MathF.Pow(1-t,4)));
        Color ice=new(74,227,255), deep=new(15,76,207);
        Slash(pivot,r,facing,deep,ice,fade);
        for (int i=-12;i<=12;i++)
        {
            float a=facing+i*.095f;
            Vector2 dir=a.ToRotationVector2();
            float end=i%3==0?.74f:.89f;
            ArtsPulse.Line(pivot+dir*r*end,pivot+dir*r*.992f,i%3==0?4:1.8f,Color.White,fade*.86f);
            if (i%3==0) Ray(pivot+dir*r*.94f,a,70,9,ice,fade);
        }
        for(int k=0;k<3;k++) ArtsPulse.Arc(pivot,facing,r*(.56f+.19f*k),2.32f,7,deep,ice,fade);
        for(int sign=-1;sign<=1;sign+=2)
        {
            Vector2 edge=(facing+sign*1.14f).ToRotationVector2();
            ArtsPulse.Line(pivot,pivot+edge*r,4,ice,fade);
        }
        float hand=facing-1.15f+2.3f*t;
        Ray(pivot+hand.ToRotationVector2()*r*.445f,hand,r*.96f,12,Color.White,fade*.94f);
        Star(pivot,62,hand,ice,fade);
    }
}
