using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ModLoader;
using static ArknightsMod.Content.Items.Weapons.Endfield.EndfieldFx;
using static ArknightsMod.Content.Items.Weapons.Endfield.Operators.OperatorArt;

namespace ArknightsMod.Content.Items.Weapons.Endfield.Operators;

// One pair per wielder, independent of the number of overlapping spells.
public sealed class GravityUnits : PlayerDrawLayer
{
    public override Position GetDefaultPosition() => new AfterParent(PlayerDrawLayers.HeldItem);

    private static float Phase(Player p) => Main.GlobalTimeWrappedHourly * 2.62f + p.whoAmI * .67f;
    private static float Cast(Player p) => p.itemAnimationMax <= 0 ? 0 :
        MathF.Sin(Pi * Sat(p.itemAnimation / (float)p.itemAnimationMax));

    internal static Vector2 Offset(Player p, int side)
    {
        float phase = Phase(p), cast = Cast(p);
        // Lift both units at the crossing so the lower one clears the wielder's head.
        float wave = MathF.Sin(phase);
        float lift = 38 * wave * wave;
        float x = MathF.Cos(phase) * (45 + cast * 10);
        float y = wave * 23 - 8 * MathF.Cos(phase);
        return new Vector2(x * side + p.direction * 11 * cast,
            (-32 - lift + side*y - 6*cast + 3*MathF.Sin(phase*2)) * p.gravDir);
    }

    protected override void Draw(ref PlayerDrawSet drawInfo)
    {
        Player p = drawInfo.drawPlayer;
        if (p.dead || p.invis || drawInfo.shadow != 0 || p.HeldItem.ModItem is not DeliveryGuaranteed) return;
        Texture2D unit = TextureAssets.Item[p.HeldItem.type].Value;
        float phase = Phase(p);
        Vector2 center = p.MountedCenter + drawInfo.Position - p.position - Main.screenPosition;
        for (int side = -1; side <= 1; side += 2)
        {
            Vector2 offset = Offset(p,side);
            float depth = side*MathF.Sin(phase);
            float lean = (.24f*side*MathF.Cos(phase) + .15f*Cast(p))*p.direction*p.gravDir;
            SpriteEffects flip = p.direction < 0 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
            if (p.gravDir < 0) flip |= SpriteEffects.FlipVertically;
            Color tint = Color.Lerp(drawInfo.colorArmorBody, Color.White, .72f + depth*.16f);
            drawInfo.DrawDataCache.Add(new DrawData(unit, center + offset, null, tint, lean, unit.Size()*.5f,
                .79f + .08f*depth, flip, 0));
        }
    }
}

public sealed partial class GravityLens
{
    private static readonly Color Rose = new(255, 63, 114), Violet = new(151, 81, 246),
        Milk = new(255, 220, 188), Eclipse = new(32, 13, 50);

    private Vector2 Unit(int side) => Hand + GravityUnits.Offset(Owner,side);
    private float Lean => -.29f + .21f * Signed(101);
    private float Phase => Tau * Sample(102);
    private Vector2 Pull(float phase, float t, float r) =>
        Oval(phase + Phase + 5.5f * t*t, r*(1-.93f*t), .63f, Lean);

    private void Accretion(float a, float size, float fade)
    {
        Span<Vector2> line = stackalloc Vector2[28];
        for (int i=0;i<8;i++)
        {
            float phase = i * Tau/8 + a*.056f;
            for (int j=0;j<28;j++)
                line[j] = Point + Pull(phase,1-j/27f,size * (.83f+.17f*MathF.Cos(phase*3)));
            Silk(line,i%3==0?16:7, i%2==0?Rose:Violet,fade*.83f, i*.71f);
        }
        for(int i=0;i<27;i++)
        {
            float t=(a*.024f+Sample(17*i))%1;
            Vector2 p=Point+Pull(i*2.41f,t,size);
            Glow(p,new Vector2(13f+9*t),Milk,fade*t);
        }
    }

    partial void DrawGravity()
    {
        float time=Age-Contact, exit=Sat((Life-Age)/17f);
        if (Action != Move.Normal && Age < 18)
        {
            float t = EaseOut(Age/12f), fade = Sat((18-Age)/8f);
            for (int i=-1;i<=1;i+=2)
            {
                Vector2 unit = Unit(i);
                Vector2 dest = Point + Perp(Axis)*i*(1-t)*72;
                Streak(unit,Vector2.Lerp(unit,dest,t),i<0?Rose:Violet,9,fade);
                Flash(unit,new Vector2(56),Milk,fade);
            }
        }
        switch (Action)
        {
            case Move.Normal:
                if (time <= 2)
                {
                    float t=EaseOut(Age/(float)Contact);
                    Span<Vector2> path = stackalloc Vector2[22];
                    for(int i=-1;i<=1;i+=2)
                    {
                        Vector2 unit = Unit(i);
                        Flash(unit,new Vector2(42),i<0?Rose:Violet,Sat(1-time*.5f));
                        float reach=(34+Step*12)*(1+.25f*Signed(42+i));
                        float bend=Signed(74+i)*.2f;
                        for (int j=0;j<22;j++)
                        {
                            float u=(1-j/21f)*t;
                            float arc=MathF.Sin(u*Pi)*i*reach*(1+bend*(2*u-1));
                            path[j]=Vector2.Lerp(unit,Point,u)+Perp(Axis)*arc;
                        }
                        Silk(path,(Heavy?19:12)*(1+.11f*Signed(55+i)),i<0?Rose:Violet,.93f,Phase+i*.45f);
                        Flash(path[0],new(37),Milk);
                    }
                }
                if(time<0) break;
                for(int i=0;i<(Heavy?4:2);i++)
                    Orbit(Point,(Heavy?101:65)*MathF.Sqrt(Sat(time/18)),.37f,i*1.62f+Step*.62f+Phase,
                        time*.25f+i,5.8f,i%2==0?Rose:Violet,Heavy?14:8,exit);
                Glow(Point,new(126),Rose,exit);
                Flash(Point,new(168,55),Milk,exit,Step*.79f+Lean);
                Flecks(Point,time/21,Heavy?122:75,Seed,Rose,15);
                break;
            case Move.Skill:
                if(time<=9) Accretion(Age,238*EaseOut(Age/17f),Sat(1-time/9));
                if(time<0)
                {
                    Glow(Point,new(224),Violet,.8f);
                    for(int i=0;i<3;i++)
                        Orbit(Point, 42+19*i+MathF.Sin(Age*.23f+Phase)*6, .35f, Lean+i*.19f,
                            Phase+Age*.22f+i*2,5.83f,i==0?Milk:Rose,i==0?12:7,Sat(Age/12f));
                    break;
                }
                Plasma(Point,new(375),time/25f,Rose,exit);
                Flash(Point,new(385,114),Milk,exit,-.15f);
                Flecks(Point,time/25f,219,Seed,Violet,41,.72f);
                break;
            case Move.Chain:
                for(int i=0;i<4;i++)
                {
                    float q=Sat((Age-i*3)/19f);
                    Vector2 p=Point+new Vector2(0,45-196*q*q);
                    Orbit(p,125-q*53,.31f,Lean+.38f,Phase+Age*.14f+i*1.7f,5.8f,i%2==0?Milk:Rose,9,exit);
                }
                Beam(Point+Vector2.UnitY*47,Point-Vector2.UnitY*143, Violet, 69,exit*Sat(Age/12f));
                break;
            case Move.Ultimate:
                float field = EaseOut(Age/20f)*exit;
                float radius=225*field;
                Mist(Point, new Vector2(535,330)*field,.44f+MathF.Sin(Age*.08f)*.07f,Eclipse,.63f);
                for(int i=0;i<4;i++)
                {
                    float rotation=i*Pi/4 + time*.005f+Phase;
                    Orbit(Point,radius,.36f,rotation,Age*.054f+i,5.8f,i%2==0?Violet:Rose,9,field*.71f);
                    Orbit(Point,radius*.97f,1,0,i*Pi/2-time*.012f,1.43f,Milk,6,field*.74f);
                }
                for(int i=0;i<22;i++)
                {
                    float t=(Age/77f+Sample(i*77))%1;
                    float x=Signed(i*151+5)*.92f;
                    float h=MathF.Sqrt(1-x*x);
                    Vector2 p=Point+new Vector2(x,h*(1-2*t))*radius;
                    Streak(p+Vector2.UnitY*28,p,Rose,5,MathF.Sin(Pi*t)*field);
                }
                float wave=Math.Max(0,time)%27/27;
                Orbit(Point,radius*wave,.42f,0,time*.02f,6.22f,Rose,14,(1-wave)*field);
                if (time>=0 && time<=23)
                {
                    Plasma(Point,new(461),time/23,Rose,1-time/23);
                    Flash(Point,new(330,118),Milk,1-time/23);
                }
                break;
        }
    }

    public override bool PreDraw(ref Color lightColor)
    {
        float exit=Sat((Life-Age)/13f);
        if(Action==Move.Skill && Age<Contact)
        {
            float strength=EaseOut(Age/14f)*EaseOut((Contact-Age)/6f);
            Dot(Point,new Vector2(76,62)*strength, Rose,.93f,Lean);
            Dot(Point,new Vector2(69,55)*strength, Eclipse,1,Lean);
            Dot(Point,new Vector2(53,44)*strength,new Color(10,5,17),1,Lean);
            for(int i=0;i<17;i++)
            {
                float t=(Age*.022f+Sample(97*i))%1;
                Vector2 p=Point+Pull(i*2.41f,t,228);
                Vector2 d=Polar(i+Age*.12f,(3+Sample(i*3+4)*7)*(1-t));
                Spike(p-d,p+d,d.Length()*1.7f,Charcoal,strength);
                Edge(p-d,p+d,1,i%2==1?Milk:Rose,strength);
            }
            // The near half of the accretion disk passes in front of the occluding core.
            for (int i=0;i<26;i++)
                Edge(Point+Oval(i*Pi/26,56*strength,.22f,Lean),Point+Oval((i+1)*Pi/26,56*strength,.22f,Lean),
                    2,Milk,strength);
        }
        if(Action==Move.Ultimate)
        {
            float strength=EaseOut(Age/20f)*exit;
            for(int k=0;k<12;k++)
            {
                float a=k*Tau/12+Age*.012f+Phase;
                Vector2 p=Point+Polar(a,219*strength), d=Polar(a);
                Spike(p+d*10,p-d*17,10,Eclipse,strength);
                Spike(p+d*7,p-d*7,6,Milk,strength);
            }
            for(int k=0;k<18;k++)
            {
                float t=(Sample(k*67)+Age/106f)%1;
                Vector2 p=Point + new Vector2((Sample(k*151+3)-.5f)*347,(.5f-t)*218);
                Vector2 d=Polar(t*Pi+2*k,9+Sample(k*116+7)*8);
                Spike(p-d,p+d,11,Eclipse,strength*MathF.Sin(Pi*t));
                Edge(p-d,p+d,1.6f,Rose,strength*MathF.Sin(Pi*t));
            }
        }
        return false;
    }
}
