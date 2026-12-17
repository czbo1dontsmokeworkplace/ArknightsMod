using System;
using Terraria;
using Microsoft.Xna.Framework;

namespace ArknightsMod.Content.OperatorSupport;

internal sealed partial class AdvancedEffects
{
    private float Flare => recoil/16f;
    private float Surge => Math.Max(Flare,Math.Max(pulse/36f,launch/32f));
    private float Breath => .5f+.5f*Sin(Clock*2.21f);

    // The path is local to the facing actor. Use a tapered, moving highlight
    // and let the ends fade instead of stamping the entire mask on its back.
    private void Filament(Vector2 center,float rx,float ry,float angle,float arc,float tilt,Color tone,float amount)
    {
        if(amount<.018f)return;
        Vector2 Point(float u)
        {
            float a=angle+arc*u;
            var d=new Vector2(rx*MathF.Cos(a),ry*Sin(a)).RotatedBy(tilt);
            return center+d*new Vector2(side,gravity);
        }
        var prev=Point(0);
        for(int i=1;i<=19;i++)
        {
            float u=i/19f;
            var next=Point(u);
            float bell=Sin(3.14159f*(u-.026f));
            Line(prev,next,.45f+1.2f*bell,tone,amount*bell);
            if(i==15) Paint(Stamp.Star,next,6,9,tilt,Accent,amount*.81f);
            prev=next;
        }
    }

    private void Drift(Vector2 origin,Stamp glyph,int count,float width,float rise,float length,float wind,
        Color tone,float amount,bool pigment=false)
    {
        if(amount<.015f)return;
        for(int i=0;i<count;i++)
        {
            float hash=Sin(i*43.61f+id)*.5f+.5f;
            float u=(Clock*(.32f+.4f*hash)+.618034f*i)%1;
            float alpha=Sin(u*MathF.PI);
            float x=width*(hash-.5f)+wind*u+Sin(u*4+i*7)*6;
            var at=origin+new Vector2(x*side,-gravity*rise*u);
            float d=length*(.41f+.59f*hash)*(.62f+.38f*alpha);
            Paint(glyph,at,d*.7f,d,side*(u*1.45f+hash*2-1.4f),tone,amount*alpha,pigment);
        }
    }

    private void Edge(Vector2 center,float radius,float sweep,float s,Color color)
    {
        float a=-1.55f+s*sweep;
        Filament(center,radius,radius*.83f,a,-1.22f,-.08f,color,.92f*(1-s));
        Filament(center,radius*.92f,radius*.76f,a-.07f,-.9f,-.1f,Accent,.61f*(1-s));
        var end=center+new Vector2(side*radius*MathF.Cos(a),gravity*radius*.83f*Sin(a));
        Paint(Stamp.Spark,end,24,15,a,Accent,.91f*(1-s));
    }

    private void Spray(Vector2 at,Vector2 direction,float s,int count,float reach,Color color)
    {
        float fade=(1-s)*(1-s);
        for(int i=0;i<count;i++)
        {
            Vector2 v=direction.RotatedBy(Sin(i*17.2f+id)*.58f);
            float d=reach*(.58f+.42f*Sin(2.32f*i+10f))*Out(s);
            var point=at+v*d+Vector2.UnitY*(s*s*17*gravity);
            Line(point-v*(4+13*fade),point,1.2f,color,.84f*fade);
            if(i%3==0)Paint(Stamp.Star,point,8,6,v.ToRotation(),Accent,.8f*fade);
        }
    }
}
