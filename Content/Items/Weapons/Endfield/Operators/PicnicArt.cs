using System;
using Microsoft.Xna.Framework;
using Terraria;
using static ArknightsMod.Content.Items.Weapons.Endfield.EndfieldFx;
using static ArknightsMod.Content.Items.Weapons.Endfield.Operators.OperatorArt;

namespace ArknightsMod.Content.Items.Weapons.Endfield.Operators;

public sealed partial class PicnicStrike
{
    private static readonly Color Honey = new(255,173,22), Jam = new(251,59,36),
        Lemon = new(255,242,125), Lime = new(154,235,67), Steel = new(68,71,85);

    private static void Tool(Vector2 center, float angle, int type, float size, float fade)
    {
        if (type == 2)
        {
            ItemIcon<SweetDeal>(center, 74*size, angle+Pi/4, fade, new(.5f));
            return;
        }
        Vector2 x=Polar(angle,size), y=Perp(x);
        Vector2 P(float a,float b)=>center+x*a+y*b;
        void Bar(float a,float b,float c,float d,float w,Color tint)=>
            Edge(P(a,b),P(c,d),size*w,tint,fade);
        Bar(-65,0,0,0,9,Charcoal);
        Bar(-61,-1,-12,-1,3,Honey);
        Bar(-62,-1,-49,-1,5,Jam);
        Bar(-44,0,-39,0,6,Steel);
        for (int i=-60; i<-46; i+=4) Bar(i,-3,i+2,3,1.5f,Charcoal);
        if (type==0)
        {
            Spike(P(-24,0),P(6,-28),32,Charcoal,fade);
            Spike(P(-21,0),P(3,-25),24,Honey,fade);
            Spike(P(-16,-2),P(2,-23),13,Jam,fade);
            Bar(-20,-9,-10,-22,5,Steel);
            Bar(-21,-10,-11,-23,2,Snow);
            Bar(-8,-24,7,-6,5,Snow);
            Bar(-14,0,-4,0,14,Steel);
            Dot(P(-9,0),new Vector2(6*size),Lemon,fade);
        }
        else if (type==1)
        {
            Spike(P(-19,0),P(27,0),34,Charcoal,fade);
            Spike(P(-16,0),P(23,0),28,Lemon,fade);
            for(int j=0;j<4;j++) Bar(-17+j*8,11-j*2,-8+j*8,-12+j*2,4,Steel);
            Bar(-24,-13,-24,13,8,Jam);
        }
    }

    private void Scatter(Vector2 at, float t, float r, bool fire)
    {
        if (t<0 || t>1) return;
        float f=1-t;
        Glow(at,new Vector2(r*1.7f,r),fire?Jam:Honey,.77f*f);
        Plasma(at,new Vector2(2*r,r*1.64f),t,fire?Jam:Lime,f*.94f);
        for(int k=0;k<2;k++)
        {
            float radius=(.25f+.75f*(1-f*f))*r*(k==0?1:.72f);
            Orbit(at+new Vector2(0,12+k*7),radius,.23f,0,k*Pi,6.24f,k==0?Honey:Lemon,18*f,f);
        }
        Flash(at,new Vector2(r*1.6f,r*.98f),Lemon,Sat(1-t*3));
        Flecks(at,t,r,Seed,fire?Jam:Honey,35,.74f);
        for (int i=-5;i<=5;i++)
        {
            Vector2 d=Polar(-Pi*.5f+i*.228f+Signed(54+i)*.09f, r*(.52f+.4f*Sample(32+i)));
            Streak(at+d*(1-f*f)*.58f,at+d*(1-f*f),(i&1)==1?Jam:Honey,19*f,f);
        }
    }

    partial void DrawPicnic()
    {
        Vector2 at=Projectile.Center;
        switch (Action)
        {
            case Move.Normal:
                float exit=Sat((Frames-Age)/6f);
                CutTrail(this,.91f,Heavy?42:23,Honey,exit*.81f);
                CutTrail(this,.74f,7,Jam,exit,.8f);
                CutTrail(this,1.06f,6,Lemon,exit,1.7f);
                Glow(Hand+Tip(DrawFrame),new(73),Honey,.69f*exit);
                if (Heavy) Scatter(Hand+Axis*88,(DrawFrame-Frames*.39f)/(Frames*.60f),104,false);
                break;
            case Move.Tool:
            case Move.Snack:
                Glow(at,new(52),Action==Move.Tool?Honey:Lime,.78f);
                Flash(at-new Vector2(0,13),new Vector2(17,27),Lemon,.57f+.42f*MathF.Sin(Age*.132f));
                break;
            case Move.Chain:
                if (Age<=11) Streak(Origin,at,Honey,17);
                Scatter(Point,(Age-11)/19f,114,false);
                break;
            case Move.Skill:
            case Move.Ultimate:
                bool ult=Action==Move.Ultimate;
                int impact=ult?67:Smash;
                if (Age<impact)
                {
                    Span<Vector2> trail=stackalloc Vector2[19];
                    for(int i=0;i<19;i++) trail[i]=WeaponAt(Math.Max(0,DrawFrame-i*.5f));
                    Silk(trail,ult?61:37,Honey,.8f,.4f);
                    Glow(at,new(ult?126:91),Jam,.7f);
                    for(int k=0;k<3;k++)
                        Orbit(at,ult?62:39,.5f,Age*.1f,k*Tau/3+Age*.28f,1.91f,Lemon,6,.87f);
                }
                else Scatter(at,(Age-impact)/(float)(Frames-impact),ult?224:130+Step*16,ult||Step==3);
                break;
        }
    }

    public override bool PreDraw(ref Color lightColor)
    {
        float fade=Sat((Frames-Age)/5f);
        Vector2 at=Projectile.Center;
        if (Action==Move.Snack)
        {
            Dot(at,new(26,18),Charcoal,fade);
            Dot(at,new(23,15),Honey,fade);
            Edge(at+new Vector2(-10,1),at+new Vector2(10,1),4,Jam,fade);
            Edge(at+new Vector2(-9,3),at+new Vector2(9,3),2,Lime,fade);
            for(int i=0;i<3;i++) Dot(at+new Vector2(-5+i*4,-3-i%2),new(2,2),Snow,fade);
        }
        else if (Action==Move.Tool) Tool(at,Age<25?Age*.43f:-1.17f+Signed(68)*.34f,Step,.49f,fade);
        else if (Action==Move.Normal)
        {
            var tip=Tip(DrawFrame);
            ItemIcon<SweetDeal>(Hand+tip.SafeNormalize(Axis)*6,tip.Length()*.79f,tip.ToRotation()+Pi/4,fade,new(.12f,.88f));
        }
        else if (Action==Move.Chain)
        {
            Tool(at,Age*(.56f+Signed(36)*.065f)*Face,Step,.77f,Sat(1-(Age-11)/5f));
        }
        else
        {
            bool ult=Action==Move.Ultimate;
            int impact=ult?67:Smash;
            if (Age<impact+3)
            {
                bool thrown=ult && Age>=52;
                float angle=thrown ? Axis.ToRotation()-Face*(1.55f+(Age-52)*.31f) : (at-Hand).ToRotation();
                float length=thrown ? 127 : Math.Max(72, (at-Hand).Length()*.86f);
                ItemIcon<SweetDeal>(thrown?at:Hand,length,angle+Pi/4,Sat((impact+3-Age)/4f),
                    thrown?new(.5f):new(.12f,.88f));
            }
            if (Age>=impact)
            {
                float t=(Age-impact)/(float)(Frames-impact);
                for(int i=0;i<22;i++)
                {
                    Vector2 d=Polar(-Pi*Sample(i*37), (ult?226:176)*(.38f+Sample(1+i*77)*.74f));
                    Vector2 chip=at+d*EaseOut(t)+Vector2.UnitY*(t*t*102);
                    Spike(chip,chip+Polar(i+Age*.3f,9+9*Sample(i*47)),8,i%2==0?Lemon:Charcoal,1-t);
                }
            }
        }
        return false;
    }
}
