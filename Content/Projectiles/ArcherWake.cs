using System;
using System.IO;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace ArknightsMod.Content.Projectiles;

public sealed class ArcherWake : GlobalProjectile
{
    internal const byte PineconeTracer = 4;
    internal const byte ExecutorTracer = 5;
    public override bool InstancePerEntity=>true;
    private byte style;
    internal bool IsEmerald => style==1;
    private Vector2 origin;
    internal void Mark(Projectile q,byte value){style=value;origin=q.Center;q.netUpdate=true;}
    public override void SendExtraAI(Projectile p,BitWriter bits,BinaryWriter writer){
        bits.WriteBit(style!=0);
        if(style==0)return;
        writer.Write(style);writer.Write(origin.X);writer.Write(origin.Y);
    }
    public override void ReceiveExtraAI(Projectile p,BitReader bits,BinaryReader reader){
        if(!bits.ReadBit()){style=0;return;}
        style=reader.ReadByte();origin=new(reader.ReadSingle(),reader.ReadSingle());
    }
    public override void PostDraw(Projectile projectile,Color lightColor){
        if (style == PineconeTracer)
        {
            Scatterguns.ScatterVisuals.PineconeTrail(projectile, origin);
            return;
        }
        if(style==ExecutorTracer)
        {
            var v=projectile.velocity;
            if(v.LengthSquared()<1)return;
            var axis=v.SafeNormalize(Vector2.UnitX);
            Vector2 tip=projectile.Center, start=tip-axis*Math.Min(Vector2.Distance(origin,tip),76);
            Color edge=new(141,18,29);
            Color light=new(255,98,25);
            Main.EntitySpriteDraw(Terraria.GameContent.TextureAssets.MagicPixel.Value, start - Main.screenPosition,
                new Rectangle(0,0,1,1), edge * .8f, axis.ToRotation(), new Vector2(0,.5f),
                new Vector2(Vector2.Distance(start, tip), 4.2f), Microsoft.Xna.Framework.Graphics.SpriteEffects.None);
            OperatorStroke.Prism(start,tip,edge,3,.85f);
            OperatorStroke.Line(tip,Vector2.Lerp(start,tip,.4f),light,1.7f,.83f);
            OperatorStroke.Line(tip-axis*10,tip,Color.Orange,7,.45f);
            var off=axis.RotatedBy(MathHelper.PiOver2)*4;
            OperatorStroke.Line(start+off,Vector2.Lerp(start,tip,.54f)+off*1.5f,Color.White,1,.48f);
        }
        else if(style!=0) Draw(projectile,origin,style);
    }
    internal static void Draw(Projectile q,Vector2 from,int mode){
        Vector2 axis=q.velocity.SafeNormalize(Vector2.UnitX), side=axis.RotatedBy(MathHelper.PiOver2);
        float distance=Vector2.Distance(q.Center,from);
        if(mode==1){
            // A long tapered jade wake with two white air filaments joining at the tip.
            float length=Math.Min(178,distance);
            float phase=(float)(Main.GameUpdateCount%120)*MathHelper.TwoPi/30;
            Vector2 point=q.Center-axis*4, a=point, b=point, prevCenter=point;
            for(int j=1;j<=22;j++){
                float u=j/22f;
                float fall=(1-u)*(1-u);
                float arc=MathF.Sin(u*MathHelper.Pi);
                Vector2 center=point-axis*(u*length);
                Vector2 nextA=center+side*(arc*(5+3*MathF.Sin(phase+u*8)));
                Vector2 nextB=center-side*(arc*(4+3*MathF.Cos(phase+u*8)));
                OperatorStroke.Line(prevCenter,center,new Color(0,240,109),12*fall+2,.20f*fall);
                OperatorStroke.Line(prevCenter,center,new Color(0,255,84),5*fall+1,.80f*(1-u));
                OperatorStroke.Line(prevCenter,center,new Color(117,255,176),1.6f,fall);
                OperatorStroke.Line(a,nextA,Color.White,1.2f,(1-u)*.81f);
                OperatorStroke.Line(b,nextB,new Color(208,255,236),1.1f,(1-u)*.64f);
                a=nextA;b=nextB;prevCenter=center;
            }
            return;
        }
        float reach=Math.Min(distance,166);
        float w=mode==2?1.6f:4.2f;
        var edge=new Color(255,90,12);
        var core=new Color(255,232,65);
        var prev=q.Center;
        for(int i=1;i<=14;i++){
            float u=i/14f; Vector2 at=q.Center-axis*reach*u;
            Color c=Color.Lerp(core,edge,u);
            OperatorStroke.Line(prev,at,c,w*3,(1-u)*.2f);
            OperatorStroke.Line(prev,at,c,w*(1-.62f*u),1-u*u);
            prev=at;
        }
        if(mode==3 && distance<180)OperatorStroke.Ring(from,6+distance*.18f,core,1-distance/180);
    }
    public override void OnHitNPC(Projectile projectile,NPC target,NPC.HitInfo hit,int damageDone){
        if(style==1)EmeraldVolley.Break(projectile,target);
        if(style>=2 && style!=PineconeTracer) OperatorStroke.Flash(target.Center,Color.Orange,24);
    }
}

public sealed class EmeraldVolley : ModProjectile
{
    private Vector2 start;
    public override string Texture=>"ArknightsMod/Content/Projectiles/Sniper/BowAmmoPorts/Art/MeteorVolley";
    public override void SetDefaults(){
        Projectile.width=Projectile.height=14;Projectile.friendly=true;
        Projectile.DamageType=DamageClass.Ranged;Projectile.tileCollide=false;
        Projectile.ignoreWater=true;Projectile.timeLeft=66;Projectile.penetrate=1;
        Projectile.usesLocalNPCImmunity=true;Projectile.localNPCHitCooldown=-1;
    }
    public override void AI(){
        if(Projectile.localAI[0]++==0)start=Projectile.Center;
        int index=(int)Projectile.ai[0];
        if(Main.npc.IndexInRange(index)&&Main.npc[index].CanBeChasedBy())
            Projectile.velocity=(Main.npc[index].Center-Projectile.Center).SafeNormalize(Projectile.velocity.SafeNormalize(Vector2.UnitX))*17;
        Projectile.rotation=Projectile.velocity.ToRotation()+MathHelper.PiOver2;
    }
    public override bool? CanHitNPC(NPC target){
        int index=(int)Projectile.ai[0];
        return Main.npc.IndexInRange(index)&&Main.npc[index].CanBeChasedBy()&&target.whoAmI!=index?false:null;
    }
    public override bool PreDraw(ref Color lightColor){ArcherWake.Draw(Projectile,start,1);return true;}
    public override void OnHitNPC(NPC target,NPC.HitInfo hit,int damageDone)=>Break(Projectile,target);
    internal static void Break(Projectile p,NPC target){
        target.AddBuff(BuffID.BrokenArmor,300);
        OperatorStroke.Flash(target.Hitbox.ClosestPointInRect(p.Center),new Color(42,255,144),16);
        if(p.owner==Main.myPlayer)Projectile.NewProjectile(p.GetSource_FromThis(),target.Top,Vector2.Zero,
            ModContent.ProjectileType<BrokenPlate>(),0,0,p.owner,target.whoAmI);
    }
}

public sealed class BrokenPlate : ModProjectile
{
    public override string Texture=>"Terraria/Images/MagicPixel";
    public override void SetDefaults(){Projectile.width=Projectile.height=2;Projectile.timeLeft=32;Projectile.tileCollide=false;}
    public override bool PreDraw(ref Color lightColor){
        var n=Main.npc[(int)Projectile.ai[0]];
        var c=(n.active?n.Top:Projectile.Center)-Vector2.UnitY*(18+(32-Projectile.timeLeft)*.4f);
        float a=Math.Min(1f,Projectile.timeLeft/10f);
        void L(float x,float y,float xx,float yy)=>OperatorStroke.Line(c+new Vector2(x,y),c+new Vector2(xx,yy),Color.SpringGreen,2.5f,a);
        L(-10,-8,10,-8);L(-10,-8,-9,4);L(-9,4,0,11);L(10,-8,9,4);L(9,4,0,11);
        L(3,-9,-3,0);L(-3,0,3,0);L(3,0,-3,10);return false;
    }
}
