using System;
using Microsoft.Xna.Framework;
using Terraria;
using static ArknightsMod.Content.Items.Weapons.Endfield.EndfieldFx;
using static ArknightsMod.Content.Items.Weapons.Endfield.Operators.OperatorArt;

namespace ArknightsMod.Content.Items.Weapons.Endfield.Operators;

public sealed partial class RiverCut
{
    private static readonly Color River = new(34, 223, 212), Blue = new(26, 135, 192),
        Sun = new(255, 209, 84), Ink = new(12, 43, 55);
    private Vector2 ChainEnd => Point + Axis * 95 - Vector2.UnitY * 45;

    private Vector2 Blade(int side, int i, float u, float r)
    {
        Vector2 axis = Polar(CutAngle(i));
        float bow = MathF.Sin(u*Pi) * ((i&1)==0 ? 1 : -1) *
            (i==6 ? 10 : 30+Signed(51+i)*13);
        Vector2 d = axis * ((2*u-1)*r) + Perp(axis)*bow;
        return new Vector2(d.X*side,d.Y);
    }

    partial void DrawRiver()
    {
        int seed = Seed;
        if (Swinging)
        {
            float fade = Sat((Frames-Age)*4f/Frames);
            float size = Heavy || Action == Move.Skill ? 1.36f : 1;
            Vector2 tip = Tip(DrawFrame);
            Vector2 edge = Hand + tip;
            CutTrail(this,.88f,40 * size,Blue,fade*.68f);
            CutTrail(this,1,11 * size,River,fade);
            CutTrail(this,.69f,4,Sun,fade*.76f,1.2f);
            if (DrawSweep > .1f)
            {
                Flash(edge,new Vector2(31,40)*size,Snow,fade*.75f,tip.ToRotation());
                Flecks(Hand + Axis*84, Sat((DrawFrame/ (float)Frames-.23f)*1.42f), 71, seed, Sun, 7, .67f);
            }
            if (Action != Move.Skill) return;
            float t = Age/(float)Frames;
            Vector2 basePoint = Hand + Axis*76 + Vector2.UnitY*25;
            for (int i=0; i<3; i++)
            {
                float q = EaseOut(t*1.48f-.09f*i);
                Span<Vector2> line = stackalloc Vector2[26];
                for (int j=0;j<26;j++)
                {
                    float p = q * (1-j/25f);
                    line[j] = basePoint + new Vector2(Face * MathF.Sin(p*8+i*2.1f+Signed(20)*.65f)*(54-32*p),-p*178);
                }
                Silk(line,i==1?24:10,i==2?Sun:River,fade,q);
            }
            return;
        }

        if (Action == Move.Chain)
        {
            Vector2 end = ChainEnd;
            float q = EaseOut(Age/10f), fade = Sat((Frames-Age)/15f);
            for (int i=0;i<6;i++)
            {
                Vector2 mid = Vector2.Lerp(Origin,end,.54f) + new Vector2(i*6, i*21-63 + Signed(25+i)*17);
                Span<Vector2> line = stackalloc Vector2[18];
                for(int j=0;j<18;j++)
                {
                    float t = q * (1-j/17f);
                    line[j] = Vector2.Lerp(Vector2.Lerp(Origin,mid,t),Vector2.Lerp(mid,end,t),t);
                }
                Silk(line, i==2?27:6, i==4?Sun:River,fade,i*.21f);
            }
            Flash(Vector2.Lerp(Origin,end,q),new(96,41),Snow,fade);
            return;
        }
        float life = Sat((61-Age)/10f);
        for (int i=0;i<3;i++)
            Orbit(Point, 114+i*12, .7f, -.5f, i*2.1f+Age*.039f, 2.6f,
                i==1?Sun:Blue, 5, life*.71f);
        Span<Vector2> path = stackalloc Vector2[26];
        for (int i=0;i<7;i++)
        {
            int tick=Age-6-7*i;
            if (tick is < -5 or > 26) continue;
            float t=EaseOut((tick+3)/8f), fade=Sat(1-tick/26f);
            float r=i==6?222:162+Signed(61+i)*16;
            for (int j=0;j<26;j++) path[j]=Point+Blade(Face,i,t*(1-j/25f),r);
            Silk(path,i==6?49:24,i==6?Sun:River,fade, i*.11f);
            Flash(path[0],new Vector2(90,64),Snow,fade*life);
            if (tick>=0) Flecks(Point,tick/18f,r,seed+31*i,i%2==0?River:Sun,i==6?41:11);
        }
        if(Age>=48) {
            float t=(Age-48)/13f;
            Plasma(Point,new Vector2(385,235),Sat(t),River,life*.77f);
            Beam(Point-new Vector2(0,225),Point+new Vector2(0,117),Sun,57,life);
            Flash(Point,new Vector2(323,100),Snow,life);
        }
    }

    private static void Sword(Vector2 from, Vector2 tip, float opacity, bool ghost = false)
    {
        ItemIcon<RapidAscent>(from,tip.Length()*.88f,tip.ToRotation()-Pi*.75f,opacity,new(.86f,.14f),
            ghost ? new Color(135,253,248,0) : Color.White);
    }

    public override bool PreDraw(ref Color lightColor)
    {
        if (Swinging)
        {
            Vector2 v=Tip(DrawFrame);
            for(int i=3;i>=1;i--) Sword(Hand, Tip(DrawFrame-i*.58f),.16f/i,true);
            Sword(Hand+v.SafeNormalize(Axis)*9, v, Sat((Frames-Age)/3f));
        }
        else if(Action==Move.Chain)
        {
            // Sword() already compensates for the diagonal blade in the item texture.
            // The handle follows the same chord as the hit, even after the tip stops.
            Vector2 travel = ChainEnd - Origin;
            Vector2 direction = travel.SafeNormalize(Axis);
            float length = Math.Min(88, travel.Length() * .64f);
            for (int i=3; i>=0; i--)
            {
                float frame = Age - i*1.2f;
                if (frame < 0 || i > 0 && frame >= 10) continue;
                Vector2 hilt = Origin + (travel - direction*length) * EaseOut(frame/10f);
                Sword(hilt, direction*length, Sat((Frames-Age)/10f)*(i==0 ? .86f : .21f/i), true);
            }
        }
        else
        {
            for(int i=0;i<7;i++)
            {
                int time=Age-6-i*7;
                if (time is < -3 or > 22) continue;
                float f=Sat(1-time/22f)*Sat((Frames-Age)/6f);
                Vector2 a=Point+Blade(Face,i,.15f,153), b=Point+Blade(Face,i,.85f,153);
                Spike(a,b,i==6?18:8,Ink,.84f*f);
                Spike(b,a,i==6?8:3,i==6?Sun:Snow,f);
            }
        }
        return false;
    }
}
