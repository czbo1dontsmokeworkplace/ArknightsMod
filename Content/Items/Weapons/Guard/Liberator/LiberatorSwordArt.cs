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

    private static Vector2 Hand(Player p,Pose pose) =>
        p.GetFrontHandPosition(Player.CompositeArmStretchAmount.Full,pose.Arm*p.gravDir-MathHelper.PiOver2);

    private static void Sword(Player p,LiberatorKind k,Vector2 hand,float edge,bool closed,Color light)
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

    }
    private static void DrawStance(Player p,LiberatorKind k,int m,int elapsed,Color light)
    {
        Pose pose=StancePose(p,k,m,elapsed);
        bool closed=m==0?elapsed>=9:elapsed<2;
        Vector2 hand=m==0 && elapsed>=12?p.MountedCenter+new Vector2(5*p.direction,7*p.gravDir):Hand(p,pose);
        Sword(p,k,hand,pose.Edge,closed,light);
    }
    private static void DrawSwordSwing(Player p,LiberatorKind k,int m,int age,Vector2 aim,Color light)
    {
        Pose pose=SwingPose(p,k,m,age,aim);
        Vector2 hand=Hand(p,pose);
        Sword(p,k,hand,pose.Edge,false,light);
    }
}
