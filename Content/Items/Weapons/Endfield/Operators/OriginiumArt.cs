using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ModLoader;
using static ArknightsMod.Content.Items.Weapons.Endfield.EndfieldFx;
using static ArknightsMod.Content.Items.Weapons.Endfield.Operators.OperatorArt;

namespace ArknightsMod.Content.Items.Weapons.Endfield.Operators;

public sealed partial class OriginiumSequence
{
    private static readonly Color Ore = new(27, 24, 31), Slate = new(91, 79, 71),
        Gold = new(254, 185, 28), LightGold = new(255, 238, 141);

    // Split the moving pillar into a black prism, an offset face and an illuminated edge.
    internal static void Crystal(Vector2 foot, Vector2 v, float width, float fade)
    {
        if (v.LengthSquared() < 5 || fade <= 0) return;
        Vector2 n = Perp(v.SafeNormalize(Vector2.UnitY)) * width;
        Vector2 mid = foot + v * .32f;
        Spike(mid,foot,width*2,Ore,fade);
        Spike(mid,foot+v,width*2,Ore,fade);
        Spike(mid-n*.33f, foot + v*.96f,width*1.15f, Slate, fade);
        Spike(mid-n*.33f,foot,width*1.1f,Slate,fade);
        Edge(mid-n*.94f,foot+v,1.7f,LightGold,fade);
        Edge(mid+n*.15f,foot+v,2,Gold,fade);
        Edge(mid+n*.15f,foot,1.5f,Gold,fade);
        Edge(mid-n*.9f,mid+n*.95f,1,Gold,fade*.7f);
        Dot(mid+n*.12f, new(4,4), Snow,fade);
    }

    private Vector2 Ray(int i)
    {
        float a = Action == Move.Skill ? .16f : .57f;
        return Axis.RotatedBy(i / 3f * a);
    }
    private float Delay => Action == Move.Skill ? Math.Max(4,Frames/3) : 24;

    // Fast extrusion, a short recoil at full height, then a separate accelerating collapse.
    private static float Erupt(float age, float rise)
    {
        float t = Sat(age / rise);
        float left = 1 - t;
        return (1 - left*left*left*left) * (1 + .14f * MathF.Sin(t*Pi));
    }

    partial void DrawPrism()
    {
        if (Action == Move.Normal)
        {
            float fade = Sat((Frames-Age)/6f);
            CutTrail(this,.82f,Heavy?44:24,Gold,fade*.89f);
            CutTrail(this,1,6,LightGold,fade);
            Vector2 blade=Tip(DrawFrame);
            Flash(Hand+blade,new(49,32),Gold,fade*.85f,blade.ToRotation());
            if (Heavy || Step == 3)
                Flecks(Hand+Axis*93, (DrawFrame-Frames*.31f)/(Frames*.67f),120,Seed,Gold,16,.53f);
            return;
        }
        if (Action == Move.Chain || Action == Move.Echo)
        {
            float t = Age / (float)Frames;
            if (Action == Move.Chain)
            {
                Beam(Origin,Point,Gold,29,Sat(1-2*t));
                for (int k=0;k<4;k++)
                {
                    Vector2 a = Polar(Pi*.25f+k*Pi*.5f,1-Sat(t*2)*.75f);
                    Beam(Point+a*172,Point+a*51,LightGold,21,1-t);
                }
            }
            else
            {
                Flecks(Point,t,154,Seed,Gold,32);
                Flash(Point,new(215,94),LightGold,1-t,.4f+Signed(12)*.32f);
            }
            Glow(Point,new(156),Gold,1-t);
            return;
        }
        bool ult = Action == Move.Ultimate;
        float time=Age-Delay, fadeOut=1-MathF.Pow(1-Sat((Frames-Age)/8f),3);
        if (time < 0)
        {
            float p = EaseOut(Age/Delay);
            for (int k=-3;k<=3;k++)
                Beam(Origin,Origin+Ray(k)*(ult?384:193)*p,Gold,4,p*.8f);
            Glow(Hand+Axis*39,new Vector2(122)*p,LightGold,p);
            return;
        }
        float r = 31 + (ult?369:182) * EaseOut(time/(ult?16f:6f));
        for (int i=-3; i<=3; i++)
        {
            Vector2 b=Origin+Ray(i)*r;
            Beam(Origin,b,i==0?LightGold:Gold,i==0?44:15,fadeOut);
            Flash(b,new Vector2(106,62),Gold,fadeOut*.85f);
            if (i%2==0) Flecks(b,time/(Frames-Delay),105,Seed+i,Gold,10);
        }
        if (ult)
        {
            Mist(Origin+Axis*r*.51f,new Vector2(r*1.4f,r*.99f),Sat(time/40),Slate,.88f,Axis.ToRotation());
            Flash(Origin+Axis*42,new(365,184),LightGold,Sat(1-time/17));
        }
    }

    public override bool PreDraw(ref Color lightColor)
    {
        if (Action == Move.Normal)
        {
            Vector2 v=Tip(DrawFrame);
            ItemIcon<GrandVision>(Hand+v.SafeNormalize(Axis)*11,v.Length()*.83f,
                v.ToRotation()-.75f*Pi, Sat((Frames-Age)/4f), new(.85f,.15f));
            for (int i=0;i<6;i++)
            {
                float progress=Progress(DrawFrame-i*.7f);
                if (progress is <= 0 or >= 1) continue;
                Vector2 p=Hand+Tip(DrawFrame-i*.7f)*(.73f+i*.04f);
                Edge(p,p+Axis*8,4,Gold,1-i*.11f);
            }
            return false;
        }
        if (Action is Move.Chain or Move.Echo)
        {
            float t=Age/(float)Frames;
            for (int i=0;i<8;i++)
            {
                Vector2 d=Polar(i*Pi/4+.28f+Signed(40+i)*.21f);
                float r=Action == Move.Chain ? 107*(1-EaseOut(t*2.2f))+24 : EaseOut(t)*(112+Signed(53+i)*32);
                Crystal(Point+d*r,d.RotatedBy(Signed(67+i)*t*3)*(11+Sample(i*31)*31),6,1-t);
            }
            return false;
        }
        bool ult=Action==Move.Ultimate;
        float clock=Age-Delay;
        if (clock<0)
        {
            float p=Erupt(Age,Delay*.78f);
            for(int k=-1;k<=1;k++)
                Crystal(Hand + new Vector2(Face*k*23,0), (Axis*.4f-Vector2.UnitY)*(k==0?113:70)*p,12,p);
        }
        else
        {
            int columns=ult?5:1, rows=ult?6:4;
            for(int k=-columns;k<=columns;k++)
            for(int j=1;j<=rows;j++)
            {
                int seed=Seed*27+k*233+j*123;
                float row=(j-1f)/(rows-1);
                float delay=(ult?13f:3.5f)*row*(.6f+.4f*row) + Rand(seed+3)*1.3f;
                float age=clock-delay+.65f;
                float left=Frames-Age-(1-row)*(ult?9:4)-Rand(seed+5)*2.4f;
                if (age<=0 || left<=0) continue;
                float collapse=Sat(1-left/(3.6f+Rand(seed+6)*2.2f));
                float height=Erupt(age,3.1f+Rand(seed+7)*1.8f)*(1-collapse*collapse*collapse);
                Vector2 ray=Axis.RotatedBy((ult?.61f:.25f)*k/columns);
                Vector2 p=Origin+ray*(j*(ult?56:46)+Rand(seed)*22)+Vector2.UnitY*30;
                Vector2 spike=(Axis*(.34f+Rand(seed+2)*.41f) - Vector2.UnitY*(.56f+Rand(seed+1)*.5f))
                    *((ult?113:73)*height);
                Crystal(p,spike,(ult?15:11)*(.82f+.36f*Rand(seed+4))*(1-collapse*collapse),
                    1-collapse*collapse);
                if (age<3 && (j+k)%2==0)
                    Edge(p,p+spike*1.17f,3,LightGold,1-age/3);
            }
        }
        return false;
    }
}

public sealed partial class OperatorStatus
{
    public override void PostDraw(NPC npc, SpriteBatch batch, Vector2 screenPos, Color drawColor)
    {
        if (!npc.HasBuff<PrismLock>()) return;
        float wave = .5f + .5f * MathF.Sin(Main.GlobalTimeWrappedHourly * 6);
        float w = Math.Min(46, npc.width*.5f+6), h = Math.Min(78,npc.height+13);
        for (int i=-1;i<=1;i++)
            OriginiumSequence.Crystal(npc.Bottom + new Vector2(i*w*.59f,1),
                new Vector2(i*14,-h*(i==0?1:.74f)),w*.45f,.72f+.16f*wave);
    }
}
