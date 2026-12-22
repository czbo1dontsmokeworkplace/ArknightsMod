using System;
using Microsoft.Xna.Framework;
using Terraria;
using static ArknightsMod.Content.Items.Weapons.Endfield.EndfieldFx;
using static ArknightsMod.Content.Items.Weapons.Endfield.Operators.OperatorArt;

namespace ArknightsMod.Content.Items.Weapons.Endfield.Operators;

public sealed partial class HuntArrow
{
    private static readonly Color Lilac = new(174, 77, 255), Orchid = new(251, 130, 232),
        FrostTip = new(195, 241, 255), Midnight = new(36, 17, 73);

    private static Vector2 Limb(Vector2 axis, float t, float size, float draw) =>
        axis * (size * (13 - (32+9*draw)*MathF.Sin(t*t*Pi*.71f))) + Perp(axis) * (t*size*67);

    private static void Arrow(Vector2 head, Vector2 d, float scale, float fade)
    {
        Vector2 n=Perp(d)*scale;
        Vector2 tail=head-d*56*scale;
        Edge(tail,head,4.6f*scale,Midnight,fade);
        Edge(tail,head,1.8f*scale,FrostTip,fade);
        Spike(head-d*23*scale,head,12*scale,Midnight,fade);
        Spike(head-d*18*scale,head,6*scale,Orchid,fade);
        for(int k=-1;k<=1;k+=2)
        {
            Spike(head-d*12*scale,head-d*24*scale+n*9*k,4*scale,FrostTip,fade);
            Spike(tail+d*14*scale,tail+n*6*k,7*scale,Lilac,fade);
        }
    }
    // The solid arrows and their luminous trails share the same path and
    // arrival time. Only the secondary arrows vary, never the aimed shot.
    private float BowPull
    {
        get
        {
            int release = Age - DrawTime;
            return release <= 0 ? EaseOut(Age/(float)DrawTime)
                : MathF.Cos(release*1.46f) * Sat(1-release/3f);
        }
    }
    private float RainTime(int i) => Sat((Age - i%3*1.4f - Sample(20+i)) / 11f);
    private Vector2 VolleyDir(int i) => Polar(Pi*.62f + Signed(30)*.13f + Signed(31+i)*.048f);
    private Vector2 Volley(int i, float t)
    {
        float offset = (i-4)*27 + Signed(50+i)*9;
        Vector2 at = Point + new Vector2(offset,15-MathF.Abs(offset)*.22f+Signed(60+i)*11);
        return at-VolleyDir(i)*((335+Signed(70+i)*42)*(1-t*(.6f+.4f*t)));
    }
    private float Tilt => -.12f + Signed(80)*.14f;
    private float ThornTime(int i) => Sat((Age - i%3*2 - Sample(81+i)*1.7f)/14f);
    private Vector2 ThornDir(int i) => Polar(Pi/2+Signed(100+i)*.23f);
    private Vector2 Thorn(int i,float time)
    {
        float angle=i*Tau/12+Sample(115)*Tau;
        return Point + Oval(angle,145,.4f,Tilt) - ThornDir(i)*((1-time*time)*(280+Signed(120+i)*30));
    }
    partial void DrawHunt()
    {
        if (Action==Move.Chain)
        {
            float exit=Sat((Frames-Age)/24f);
            for(int i=0;i<12;i++)
            {
                Vector2 tip=Thorn(i,ThornTime(i));
                Vector2 shaft=ThornDir(i)*65;
                Streak(tip-shaft*1.6f,tip,Lilac,18,exit);
                Flash(tip,new(52,20),Orchid,exit);
                if (Age>=20)
                {
                    Beam(tip,Thorn((i+5)%12,1),Lilac,3,.6f*exit);
                    Glow(tip-shaft*.8f,new(27),FrostTip,.48f*exit);
                }
            }
            float wave=(Age%22)/22f;
            Orbit(Point,145,.4f,Tilt,Age*.06f,6.24f,Lilac,14,exit);
            Orbit(Point,137*(1-wave),.4f,Tilt,-Age*.08f,6.22f,Orchid,5,exit*(1-wave));
            return;
        }
        if (Action==Move.Rain)
        {
            bool last=Step==4;
            for (int i=last?0:2;i<=(last?8:6);i++)
            {
                float t=RainTime(i);
                Vector2 tip=Volley(i,t);
                Streak(Volley(i,t-.43f),tip,last?Orchid:Lilac,last?22:12,Sat((22-Age)/8f));
                if (t>=1) Flash(tip,new Vector2(last?74:45),FrostTip,Sat((28-Age)/13f));
            }
            if (Age>12) Flecks(Point,(Age-12)/23f,last?190:123,Seed,Lilac,23);
            return;
        }

        bool ult=Action==Move.Ultimate;
        float size=ult?1.56f:Aerial?1.05f:.84f;
        Vector2 bow=Hand+Axis*38;
        float tDraw=BowPull;
        if (Age<=DrawTime+4 && Action!=Move.Echo)
        {
            float show=Sat((DrawTime+4-Age)/4f);
            Span<Vector2> line=stackalloc Vector2[27];
            for (int side=-1;side<=1;side+=2)
            {
                for (int j=0;j<27;j++) line[j]=bow+Limb(Axis,j/26f*side,size,tDraw);
                Silk(line,23*size,Lilac,.87f*show,side*.23f);
                Flash(line[26],new Vector2(41)*size,Orchid,show);
                for(int j=1;j<6;j++)
                {
                    Vector2 p=line[4*j];
                    Vector2 v=Axis.RotatedBy(-side*(.3f+.09f*j+Signed(160+side*j)*.072f))*(17+j*4)*size;
                    Ice(p,p-v,(3+j)*size,Lilac,show,.15f*j);
                }
            }
            Glow(bow,new Vector2(105)*size,Lilac,show);
            if(ult)
            {
                for (int i=0;i<3;i++)
                    Orbit(bow+Axis*(16+i*56),118*tDraw*(1-i*.18f),.37f, Axis.ToRotation()+Pi/2,Age*.17f+i*2,
                        5.4f,i==2?Orchid:Lilac,16,show);
            }
        }
        if (Aerial && Action==Move.Air)
        {
            Orbit(Origin+new Vector2(0,26),57,.27f,0,Age*.17f,5.75f,Lilac,8,Sat(1-Age/18f));
        }
        if(Age>=DrawTime && Age<=Arrival+10)
        {
            Span<Vector2> path=stackalloc Vector2[18];
            for(int i=0;i<18;i++) path[i]=Flight(Age-i*.5f);
            float exit=Sat((Arrival+10-Age)/10f);
            Silk(path,ult?63:Enhanced?27:15,Lilac,exit,Step*.3f+Sample(173)*Tau);
            Vector2 at=Flight(Age);
            Flash(at,new Vector2(ult?133:54,ult?73:28),FrostTip,exit,Axis.ToRotation());
            if(ult || Enhanced) Beam(path[17],at,Orchid,ult?46:11,exit*.8f);
        }
        if (Age>=Arrival)
        {
            float t=(Age-Arrival)/(ult?36f:14f);
            float r=ult?215:Enhanced?95:62;
            Flecks(Point,t,r,Seed,Lilac,ult?52:14);
            if (!ult && !Enhanced) return;
            Plasma(Point,new Vector2(r*2),t,Lilac,1-t);
            Flash(Point,new Vector2(r*1.8f,r),FrostTip,Sat(1-2*t),-.18f);
            for(int i=-5;i<=5;i++)
            {
                Vector2 d=Polar(-Pi/2+i*.276f+Signed(190+i)*.085f,r*(.57f+.52f*Sample(173*i+Step))*EaseOut(t*5));
                Ice(Point,Point+d,ult?31:11,i%2==0?Lilac:FrostTip,(1-t)*.84f,Sample(210+i));
            }
        }
    }

    public override bool PreDraw(ref Color lightColor)
    {
        if(Action==Move.Chain)
        {
            for(int i=0;i<12;i++)
                Arrow(Thorn(i,ThornTime(i)),ThornDir(i),1.15f,Sat((Frames-Age)/20f));
            return false;
        }
        if(Action==Move.Rain)
        {
            for(int i=Step==4?0:2;i<=(Step==4?8:6);i++)
                Arrow(Volley(i,RainTime(i)),VolleyDir(i),Step==4?1.58f:1,Sat((26-Age)/10f));
            return false;
        }
        float size=Action==Move.Ultimate?1.56f:Aerial?1.05f:.84f;
        float draw=BowPull;
        Vector2 bow=Hand+Axis*38;
        Vector2 nock=bow-Axis*(size*(33+23*draw));
        if (Age<DrawTime+4 && Action!=Move.Echo)
        {
            float fade=Sat((DrawTime+4-Age)/4f);
            for(int side=-1;side<=1;side+=2)
            {
                Vector2 prev=bow+Limb(Axis,0,size,draw);
                for(int j=1;j<=11;j++)
                {
                    Vector2 next=bow+Limb(Axis,side*j/11f,size,draw);
                    Edge(prev,next,(9-.6f*j)*size,Midnight,fade);
                    Edge(prev,next,1.5f*size,Orchid,fade);
                    prev=next;
                }
                Edge(prev,nock,1.25f,FrostTip,fade);
            }
            ItemIcon<SufferingsEnd>(bow,42*size,Axis.ToRotation(),fade,new Vector2(.5f));
        }
        if(Age<=Arrival+2)
        {
            Vector2 head=Age<DrawTime?nock+Axis*77*size:Flight(Age);
            Vector2 dir=Age<DrawTime?Axis:(Flight(Age)-Flight(Age-1)).SafeNormalize(Axis);
            Arrow(head,dir,size*1.42f,Sat((Arrival+3-Age)/4f));
        }
        return false;
    }
}
