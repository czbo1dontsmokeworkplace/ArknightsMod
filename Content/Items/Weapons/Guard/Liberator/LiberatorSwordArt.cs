using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Items.Weapons.Guard.Liberator;

internal static partial class LiberatorArt
{
    // In the facing-right pose the arm and the sword can point in different directions.
    // The guard stays on the front hand, including during the second, returning cut.
    private readonly record struct Pose(float Arm, float Edge)
    {
        internal Pose Toward(Pose end,float t) =>
            new(MathHelper.Lerp(Arm,end.Arm,t),MathHelper.Lerp(Edge,end.Edge,t));
        internal Pose World(Player p,float aim)
        {
            float sign=p.direction*p.gravDir;
            return new(aim+sign*Arm,aim+sign*Edge);
        }
    }
    private static float Ease(int a,int b,int tick) =>
        MathHelper.SmoothStep(0,1,Math.Clamp((tick-a)/(float)(b-a),0,1));

    private static Pose Guard(LiberatorKind k,int m) => (k,m) switch
    {
        (LiberatorKind.Tequila,_) => new(.54f,-.38f),
        (_,1) => new(1.16f,.24f),
        (_,2) => new(.09f,-1.55f),
        _ => new(.23f,-.61f)
    };

    private static Pose StancePose(Player p,LiberatorKind k,int mode,int elapsed)
    {
        Pose hip=new(1.22f,2.86f);
        Pose draw=new(.72f,.41f);
        Pose pose=mode==0 ? draw.Toward(hip,Ease(0,12,elapsed)) :
            hip.Toward(draw,Ease(0,5,elapsed)).Toward(Guard(k,mode),Ease(4,10,elapsed));
        return pose.World(p,p.direction<0?MathHelper.Pi:0);
    }

    internal static float ReadyArm(Player p,LiberatorKind k,int mode,int elapsed) =>
        k==LiberatorKind.Leizi ? (p.direction<0?MathHelper.Pi+.48f:-.48f) : StancePose(p,k,mode,elapsed).Arm;

    private static Pose SwingPose(Player p,LiberatorKind k,int m,int age,Vector2 aim)
    {
        int hit=LiberatorRules.Contact(k,m), end=LiberatorRules.Cadence(k,m);
        Pose guard=Guard(k,m);
        Pose pose;
        if(k==LiberatorKind.Tequila && m==1)
        {
            // Quick overhead cut, then draw the point back past the hip.
            pose=guard.Toward(new(-1.55f,-2.43f),Ease(1,hit-4,age))
                .Toward(new(1.40f,2.23f),Ease(hit-4,hit+4,age))
                .Toward(guard,Ease(hit+11,end,age));
        }
        else if(k==LiberatorKind.Tequila)
        {
            // Wind back below the waist, then extend through the target line.
            pose=guard.Toward(new(1.92f,2.65f),Ease(0,10,age))
                .Toward(new(.92f,1.32f),Ease(10,hit-4,age))
                .Toward(new(-.19f,-.41f),Ease(hit-4,hit+2,age))
                .Toward(new(-.67f,-1.27f),Ease(hit+2,hit+14,age))
                .Toward(guard,Ease(hit+15,end-5,age));
        }
        else if(m==1)
        {
            pose=guard.Toward(new(.42f,.58f),Ease(0,13,age))
                .Toward(new(-1.28f,-1.94f),Ease(13,hit-6,age))
                .Toward(new(1.09f,2.15f),Ease(hit-5,hit+5,age))
                .Toward(guard,Ease(hit+11,end-6,age));
        }
        else if(m==2)
        {
            const int back=LiberatorRules.ReturnHit;
            pose=guard.Toward(new(-.82f,-1.99f),Ease(0,hit-4,age))
                .Toward(new(1.39f,2.28f),Ease(hit-4,hit+4,age))
                .Toward(new(1.85f,2.89f),Ease(hit+4,back-5,age))
                .Toward(new(-.14f,-.51f),Ease(back-5,back+2,age))
                .Toward(guard,Ease(back+16,end-19,age));
        }
        else
        {
            // A visible pause at the apex precedes the broad third skill.
            pose=guard.Toward(new(-1.46f,-1.58f),Ease(5,17,age))
                .Toward(new(1.64f,2.25f),Ease(hit-5,hit+5,age))
                .Toward(new(1.10f,1.77f),Ease(hit+9,hit+20,age))
                .Toward(guard,Ease(hit+20,end-3,age));
        }
        // Return to the same guard even if the cursor was aimed vertically.
        float aimWeight=Ease(0,9,age)*(1-Ease(end-15,end,age));
        float front=p.direction<0?MathHelper.Pi:0;
        return pose.World(p,front+MathHelper.WrapAngle(aim.ToRotation()-front)*aimWeight);
    }

    private static readonly Color Sun=new(255,207,74), Honey=new(255,148,42), Ember=new(172,69,12);
    private static Vector2 Hand(Player p,Pose pose) =>
        p.GetFrontHandPosition(Player.CompositeArmStretchAmount.Full,pose.Arm*p.gravDir-MathHelper.PiOver2);

    private static void Sword(Player p,LiberatorKind k,Vector2 hand,float edge,bool closed,Color light,float shine)
    {
        bool knight=k==LiberatorKind.Mlynar;
        Texture2D tex=T(knight ? (closed?"MlynarSheath":"MlynarBlade") : (closed?"TequilaSheath":"TequilaBlade"));
        Vector2 grip=knight ? (closed?new(35,8):new(48,17)) : (closed?new(8,103):new(10,136));
        float axis=knight?2.12f:-MathHelper.PiOver2;
        float scale=knight?.78f:.46f;
        bool flip=p.direction*p.gravDir<0;
        if(flip)grip.Y=tex.Height-grip.Y;
        Main.EntitySpriteDraw(tex,hand-Main.screenPosition,null,Color.Lerp(light,Color.White,.55f),
            edge-(flip?-axis:axis),grip,scale,flip?SpriteEffects.FlipVertically:SpriteEffects.None);
        if(closed)return;
        Vector2 tip=hand+edge.ToRotationVector2()*(knight?68:60);
        CombatLight.Beam(Vector2.Lerp(hand,tip,.19f),tip,9,Sun,shine*.68f);
        CombatLight.Beam(Vector2.Lerp(hand,tip,.25f),tip,2.4f,White,shine);
        CombatLight.Glint(tip,edge+.22f,12+14*shine,Sun,shine);
    }

    private static void DrawStance(Player p,LiberatorKind k,int m,int elapsed,Color light)
    {
        Pose pose=StancePose(p,k,m,elapsed);
        bool closed=m==0?elapsed>=9:elapsed<2;
        Vector2 hand=m==0 && elapsed>=12?p.MountedCenter+new Vector2(5*p.direction,7*p.gravDir):Hand(p,pose);
        float flash=m==0?0:1-Ease(3,16,elapsed);
        Sword(p,k,hand,pose.Edge,closed,light,m==0?0:.28f+.7f*flash);
        if(m==0)return;
        if(flash>0)
        {
            Vector2 at=hand+pose.Edge.ToRotationVector2()*15;
            CombatLight.Glint(at,pose.Edge,66,Sun,flash);
            Sparks(at,pose.Edge,elapsed,flash,k==LiberatorKind.Tequila?6:9,41);
        }
        Aura(p,k,m);
    }

    private static void Aura(Player p,LiberatorKind k,int m)
    {
        bool wide=k==LiberatorKind.Mlynar && m==3;
        float clock=Main.GameUpdateCount%120/120f;
        Vector2 foot=p.MountedCenter+new Vector2(0,18*p.gravDir);
        int count=wide?11:m==2?6:3;
        CombatLight.Spot(foot,wide?93:54,15,0,Honey,wide?.62f:.36f);
        for(int i=0;i<count;i++)
        {
            float u=(2*clock+i*.619f)%1;
            float a=i*2.4f+u*1.6f;
            float x=MathF.Cos(a)*(wide?37:22)*(1-.34f*u);
            Vector2 pos=foot+new Vector2(x,(-u*(wide?67:44)+5*MathF.Sin(a))*p.gravDir);
            float power=MathF.Sin(u*MathHelper.Pi);
            if(wide && i%3==0)
                Leaf(pos,a,5,power);
            else
                CombatLight.Spot(pos,3.5f,8,a*.08f,Sun,power*.88f);
        }
        Lighting.AddLight(p.Center,Sun.ToVector3()*(wide?.32f:.16f));
    }

    private static void DrawSwordSwing(Player p,LiberatorKind k,int m,int age,Vector2 aim,Color light)
    {
        Pose pose=SwingPose(p,k,m,age,aim);
        Vector2 hand=Hand(p,pose);
        int time=age-LiberatorRules.Contact(k,m);
        bool pair=k==LiberatorKind.Mlynar && m==2;
        int reverse=age-LiberatorRules.ReturnHit;
        float intensity=1-Ease(0,12,pair?Math.Min(Math.Abs(time),Math.Abs(reverse)):Math.Abs(time));
        Aura(p,k,m);
        if(k==LiberatorKind.Mlynar && m==3 && time is >=-17 and <=0)
        {
            float charge=Ease(-17,-4,time);
            Vector2 tip=hand+pose.Edge.ToRotationVector2()*68;
            CombatLight.Glint(tip,.08f,51,Sun,charge);
            CombatLight.Spot(tip,69,48,0,Honey,.45f*charge);
        }
        if(k==LiberatorKind.Tequila) TequilaCut(p,aim,m,time);
        else
        {
            KnightCut(p,aim,m,time,false);
            if(pair) KnightCut(p,aim,m,reverse,true);
        }
        Sword(p,k,hand,pose.Edge,false,light,.26f+.74f*intensity);
    }

    // Follow the cut with a tapered ribbon. Width and tilt are independent of reach.
    // The leading edge passes through the aim line on the contact frame.
    private static void Ribbon(Vector2 root,float angle,float radius,float height,float side,int t,Color color,float power)
    {
        float head=Ease(-5,5,t);
        float tail=Ease(0,14,t);
        if(head<=tail)return;
        Vector2 x=angle.ToRotationVector2(), y=new(-x.Y*side,x.X*side);
        Vector2 Point(float u)
        {
            float a=(u-.5f)*2.96f;
            return root+x*(radius*MathF.Cos(a))+y*(height*MathF.Sin(a));
        }
        Vector2 prev=Point(tail);
        const int steps=20;
        for(int i=1;i<=steps;i++)
        {
            float u=i/(float)steps;
            Vector2 next=Point(MathHelper.Lerp(tail,head,u));
            float w=MathF.Sin(MathHelper.Pi*(u-.025f));
            CombatLight.Beam(prev,next,24*w,color,power*.57f);
            CombatLight.Beam(prev,next,4.8f*w,White,power);
            prev=next;
        }
    }

    // Project the textured, curved part of the stroke into the swing plane.
    private static void Flare(Vector2 at,float angle,float width,float height,Color tint,float power)
    {
        var t=ModContent.Request<Texture2D>("ArknightsMod/Content/Textures/slash_02",AssetRequestMode.ImmediateLoad).Value;
        Main.EntitySpriteDraw(t,at-Main.screenPosition,null,tint*power,angle-MathHelper.PiOver2,
            new Vector2(t.Width*.5f,t.Height*.70f),new Vector2(height/t.Width,width/t.Height),SpriteEffects.None);
    }

    private static void TequilaCut(Player p,Vector2 aim,int m,int t)
    {
        if(t< -5 || t>=18)return;
        bool sweep=m==2;
        float side=p.direction*p.gravDir, angle=aim.ToRotation();
        float power=Ease(-5,0,t)*(1-Ease(2,17,t));
        Vector2 root=p.MountedCenter;
        float reach=LiberatorRules.Reach(LiberatorKind.Tequila,m);
        float r=reach*(.45f+.55f*Ease(-3,5,t));
        Ribbon(root,angle,73,sweep?51:68,sweep?-side:side,t,Honey,power);
        Vector2 at=root+aim*(r*.53f);
        if(sweep)
        {
            // Low-to-high, broad horizontal flare with a cooler trailing edge.
            float tilt=angle+side*MathHelper.Lerp(.24f,-.21f,Ease(-3,7,t));
            var center=root+tilt.ToRotationVector2()*(r*.52f);
            Img("Tequila_takila_slash_02_Feather",center-new Vector2(0,17*side).RotatedBy(tilt),
                new(r*1.02f,62),tilt,Glow(White,power*.27f),side<0?SpriteEffects.FlipVertically:SpriteEffects.None);
            Flare(center,tilt+side*1.55f,78,r*1.59f,Honey,power*.94f);
            CombatLight.Spot(center,r*1.62f,8,tilt,White,power*.92f);
            CombatLight.Spot(center,r*1.53f,30,tilt,Honey,power*.46f);
        }
        else
        {
            Img("Tequila_takila_slash_01",root+aim*23,new(153,153),angle,Glow(White,power));
            CombatLight.Spot(at,r*1.35f,12,angle+side*.48f,Sun,power*.88f);
        }
        if(t>=0)Sparks(at,angle,t,power,sweep?9:5,sweep?79:44);
    }

    private static void KnightCut(Player p,Vector2 aim,int m,int t,bool back)
    {
        if(t< -5 || t>=24)return;
        float angle=aim.ToRotation(), side=p.direction*p.gravDir*(back?-1:1);
        Vector2 root=p.MountedCenter;
        float power=Ease(-5,0,t)*(1-Ease(2,m==3?23:14,t));
        if(power<=0)return;
        // S1 closes in front of the hand. S2 leaves two crossing cuts.
        float tilt=angle+side*(m==2?.36f:.08f);
        float reach=LiberatorRules.Reach(LiberatorKind.Mlynar,m);
        Ribbon(root,tilt,m==1?78:94,m==3?101:75,side,t,Gold,power);
        if(m!=3)
        {
            Vector2 center=root+aim*(reach*.53f);
            Flare(center,tilt-side*1.55f,61,reach*1.20f,Gold,power*.86f);
            CombatLight.Spot(center,reach*1.35f,21,tilt,Gold,power*.56f);
            CombatLight.Spot(center,reach*1.42f,6,tilt,White,power);
            if(t>=0)Sparks(center,tilt,t,power,m==1?4:7,reach*.34f);
            return;
        }
        // The third skill breaks across the field on the hit, not a slow projectile.
        float spread=Ease(-4,5,t);
        float radius=reach*(.19f+spread*.81f);
        Vector2 normal=new(-aim.Y,aim.X);
        Vector2 wave=root+aim*(radius*.49f);
        // Use a curved front with an amber shadow and short streaks of light behind it.
        // A flat sprite of the UV-space sword-wave texture would look like an arrow.
        float breakUp=Ease(2,21,t);
        Flare(root+aim*(radius*.82f),angle,radius*(.98f-breakUp*.4f),radius*1.78f,Ember,.82f*power);
        Flare(root+aim*(radius*.91f),angle,radius*.47f,radius*1.67f,Sun,.78f*power);
        CombatLight.Spot(wave,radius*1.36f,72,angle,Honey,power*.30f);
        for(int i=0;i<15;i++)
        {
            float curve=MathF.Sin(i*2.47f);
            float offset=.33f+(.27f+.27f*MathF.Cos(i*4.1f));
            Vector2 ray=aim.RotatedBy(curve*(.35f+.27f*spread));
            Vector2 point=root+ray*(radius*offset);
            CombatLight.Spot(point,radius*(.19f+.37f*offset),i%3==0?6:15,ray.ToRotation(),
                i%3==0?White:Gold,power*(.27f+.29f*offset));
        }
        // Sweep the luminous front across the full width and let it fragment into leaves.
        Vector2 prev=default;
        for(int i=0;i<=30;i++)
        {
            float u=i/15f-1;
            float taper=1-u*u;
            Vector2 edge=root+aim*(radius*(.45f+.55f*taper))+normal*(u*radius*.56f);
            if(i>0)
            {
                CombatLight.Beam(prev,edge,25*(.15f+taper),Honey,power*.59f);
                CombatLight.Beam(prev,edge,4.8f*(.25f+taper),White,power*.91f);
            }
            if(i%3==1)
            {
                Vector2 drift=edge-aim*(14+(i*19%57)-.7f*t);
                Leaf(drift,angle+i*1.9f+t*.12f,6+i%4,power);
                CombatLight.Spot(drift,42,3,angle+u*.49f,Sun,power);
            }
            prev=edge;
        }
        if(t>=0)Sparks(wave,angle,t,power,14,133);
        Lighting.AddLight(wave,Sun.ToVector3()*(.58f*power));
    }

    private static void Leaf(Vector2 pos,float angle,float size,float power)
    {
        var leaf=T("Mlynar_mlynar_xx03");
        Main.EntitySpriteDraw(leaf,pos-Main.screenPosition,new Rectangle(4,82,50,25),
            new Color(115,68,13)*power,angle,new Vector2(25,12),size/50f,SpriteEffects.None);
        CombatLight.Spot(pos,size*1.6f,size*.51f,angle+.25f,Sun,power);
    }

    private static void Sparks(Vector2 pos,float angle,int age,float power,int count,float distance)
    {
        float travel=1-MathF.Exp(-.15f*(age+1));
        for(int i=0;i<count;i++)
        {
            float dir=angle+MathF.Sin(i*7.27f+1.4f)*.89f;
            float speed=.45f+.55f*((i*17%13)/12f);
            Vector2 at=pos+dir.ToRotationVector2()*(distance*speed*travel);
            CombatLight.Spot(at,(6+speed*20)*(1-.6f*travel),2.6f,dir,Sun,power);
            if(i%3==0)CombatLight.Glint(at,dir+.18f,11,White,power);
        }
    }

    private static void SwordHit(LiberatorKind k,int m,Vector2 pos,int age)
    {
        bool knight=k==LiberatorKind.Mlynar, wide=knight && m==3;
        float fade=1-Ease(0,13,age);
        float cut=knight?-.89f:m==1?.52f:-.24f;
        Color color=knight?Sun:Honey;
        float size=(wide?55:m==2?53:44)*(1+.38f*Ease(0,8,age));
        CombatLight.Spot(pos,size*.82f,size*.70f,cut,Honey,fade*.52f);
        CombatLight.Glint(pos,cut,size,color,fade);
        CombatLight.Spot(pos,size*.40f,size*.40f,0,White,fade*.8f);
        for(int i=0;i<(wide?10:6);i++)
        {
            float angle=cut+i*2.4f;
            Vector2 d=angle.ToRotationVector2();
            Vector2 at=pos+d*(size*(.31f+.05f*(i%5))*(1-MathF.Exp(-age*.22f)));
            if(wide && i%2==0) Leaf(at,angle+age*.14f,9,fade);
            else CombatLight.Spot(at,17,3.5f,angle,i%2==0?White:color,fade);
        }
    }
}
