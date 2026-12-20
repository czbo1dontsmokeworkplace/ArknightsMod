using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Items.Weapons.Specialist.PushPull1218;

public sealed class PPHook:ModProjectile
{
    private int Route=>(int)Projectile.ai[0]/16;
    private int Mode=>(int)Projectile.ai[0]%16;
    private int Target=>(int)Projectile.ai[1]-1;
    private Vector2 launch;
    private int attached=-1, stamp;
    private Vector2 localAttachment;
    private int age, hold;
    private bool returning;
    public override string Texture=>"Terraria/Images/Projectile_"+ProjectileID.Hook;
    public override void SetDefaults()
    {
        Projectile.width=Projectile.height=18;Projectile.timeLeft=105;Projectile.tileCollide=false;Projectile.ignoreWater=true;
    }
    public override bool ShouldUpdatePosition()=>false;
    public override bool? CanDamage()=>false;
    internal static void Spawn(Projectile src,Vector2 hand,Vector2 axis,int route,int mode,int target)
    {
        int i=Projectile.NewProjectile(src.GetSource_FromThis(),hand,axis*(route==5?21f:23f),
            ModContent.ProjectileType<PPHook>(),src.damage,0,src.owner,route*16+mode,target+1);
        if(Main.projectile.IndexInRange(i))Main.projectile[i].CritChance=src.CritChance;
    }
    private Vector2 Hand(Player p,Vector2 tip,bool pose=false)
    {
        Projectile primary=null;
        foreach (Projectile q in Main.ActiveProjectiles)
        {
            if(q.owner!=p.whoAmI)continue;
            if(q.ModProjectile is PPPose)return q.Center;
            if(q.ModProjectile is PPHook && primary==null)primary=q;
        }
        Vector2 v=((primary?.Center??tip)-p.MountedCenter).SafeNormalize(new Vector2(p.direction,0));
        float angle=v.ToRotation()-MathHelper.PiOver2;
        var stretch=Player.CompositeArmStretchAmount.ThreeQuarters;
        if(pose && primary==Projectile)p.SetCompositeArmFront(true,stretch,angle);
        return p.GetFrontHandPosition(stretch,angle);
    }
    public override void AI()
    {
        Player p=Main.player[Projectile.owner];
        if(!p.active||p.dead||p.HeldItem.ModItem is not PPWeapon item||item.Route!=Route)
        {Projectile.Kill();return;}
        if(++age==1)launch=Projectile.Center;
        var hand=Hand(p,Projectile.Center,true);
        if(returning)
        {
            if(attached>=0 && hold++<13)
            {
                NPC n=Main.npc[attached];
                if(PPCombat.Valid(n)&&n.GetGlobalNPC<PPDisplacement>().SpawnId==stamp)
                {
                    Vector2 point=n.Center+localAttachment;
                    if(Vector2.DistanceSquared(hand,n.Center)>46*46 && Collision.CanHitLine(hand,1,1,point,1,1))
                    {Projectile.Center=point;return;}
                }
                attached=-1;
            }
            Vector2 delta=hand-Projectile.Center;
            if(delta.LengthSquared()<25*25){Projectile.Kill();return;}
            Projectile.velocity=delta.SafeNormalize(Vector2.UnitX)*Math.Min(41,24+hold*.62f);
            Projectile.Center+=Projectile.velocity;
            return;
        }
        if(age>35 || Vector2.DistanceSquared(launch,Projectile.Center)>item.EnemyReach*item.EnemyReach)
        {returning=true;return;}
        Vector2 start=Projectile.Center,next=PPCombat.Clear(start,start+Projectile.velocity);
        Vector2 deltaOut=next-start;
        if(deltaOut.LengthSquared()<2 || !Collision.CanHitLine(hand,1,1,next,1,1))
        {
            returning=true;PPArt.Sparks(next,PPArt.ColorFor(Route),7,2.4f);return;
        }
        Projectile.Center=next;
        if(Projectile.owner!=Main.myPlayer)return;
        NPC chosen=null;float min=float.MaxValue;
        foreach(NPC n in Main.ActiveNPCs)
        {
            if(!PPCombat.Valid(n)||Target>=0 && n.whoAmI!=Target || !PPCombat.Visible(start,n))continue;
            float collision=0;
            if(!Collision.CheckAABBvLineCollision(n.position,n.Size,start,next,12,ref collision))continue;
            float d=Vector2.DistanceSquared(start,n.Center);
            if(d>=min)continue;min=d;chosen=n;
        }
        if(chosen!=null)
        {
            returning=true;attached=chosen.whoAmI;stamp=chosen.GetGlobalNPC<PPDisplacement>().SpawnId;
            localAttachment=Projectile.Center-chosen.Center;hold=0;
            Vector2 pull=PPCombat.PullTo(p,chosen);float force=Math.Min(pull.Length(),Mode==9?270:Mode>=4?245:174);
            float damage=Route==3?Mode==4?2f:Mode==7?1.8f:.9f:Mode==9?1.8f:Mode>=6?2.1f:.92f;
            PPCombat.Damage(Projectile,chosen,damage,force,pull,stun:Route==3&&Mode==4?180:0,trueStrike:Route==3&&Mode==4,arts:Route==3&&Mode==7);
            PPArt.Spawn(Projectile,Projectile.Center,Projectile.velocity,Route,1,Mode>=4?65:33);
            PPArt.Audio(Route==3?"p_imp_cowboy_h":Mode==9?"p_imp_seasword_d":"p_imp_seasword_h",
                chosen.Center,SoundID.Item35);
            Projectile.netUpdate=true;
        }
        else if(Vector2.DistanceSquared(start+Projectile.velocity,next)>3f)
        {
            returning=true;PPArt.Sparks(next,PPArt.ColorFor(Route),6,2.4f);Projectile.netUpdate=true;
        }
    }
    public override void SendExtraAI(BinaryWriter w)
    {
        w.Write(launch.X);w.Write(launch.Y);w.Write(localAttachment.X);w.Write(localAttachment.Y);
        w.Write(attached);w.Write(stamp);w.Write((byte)Math.Clamp(age,0,255));w.Write((byte)Math.Clamp(hold,0,255));w.Write(returning);
    }
    public override void ReceiveExtraAI(BinaryReader r)
    {
        launch=new Vector2(r.ReadSingle(),r.ReadSingle());localAttachment=new Vector2(r.ReadSingle(),r.ReadSingle());
        attached=r.ReadInt32();stamp=r.ReadInt32();age=r.ReadByte();hold=r.ReadByte();returning=r.ReadBoolean();
    }
    public override bool PreDraw(ref Color lightColor)
    {
        Player p=Main.player[Projectile.owner];
        Vector2 from=Hand(p,Projectile.Center),to=Projectile.Center;
        float len=Vector2.Distance(from,to);
        if(!float.IsFinite(len)||len>910f)return false;
        Color tint=PPArt.ColorFor(Route,Mode>=4),glow=tint;glow.A=0;
        Vector2 dir=(to-from).SafeNormalize(Vector2.UnitX), normal=new(-dir.Y,dir.X);
        if(Route==3)
        {
            int n=Math.Clamp((int)(len/13f),1,51);
            for(int i=0;i<n;i++)
            {
                Vector2 s=Vector2.Lerp(from,to,(float)i/n), e=Vector2.Lerp(from,to,(float)(i+1)/n);
                float side=(i%2==0?1:-1)*1.65f;
                PPArt.Line(s,Vector2.Lerp(s,e,.48f)+normal*side,Color.Lerp(tint,Color.Black,.45f),3f);
                PPArt.Line(Vector2.Lerp(s,e,.48f)+normal*side,e,tint*.88f,1.65f);
            }
        }
        else
        {
            Vector2 s=from;
            int n=Math.Clamp((int)(len/18f),1,37);
            for(int i=1;i<=n;i++)
            {
                float f=(float)i/n;
                Vector2 q=Vector2.Lerp(from,to,f)+normal*(MathF.Sin(Main.GlobalTimeWrappedHourly*13-i*.56f)*MathF.Sin(f*MathHelper.Pi)*(returning?4:9));
                PPArt.Line(s,q,glow*.29f,7);PPArt.Line(s,q,tint*.75f,2.2f);s=q;
            }
        }
        // Keep a distinct, readable hook even at full extension.
        float angle=dir.ToRotation();
        CombatLight.Beam(to-dir*23,to,7,tint,.68f);
        if(Route==3)
            CombatLight.Arc(to,angle,10,7,-2.3f,4.7f,4,tint,.95f,12);
        else
            for(int i=-1;i<=1;i+=2)CombatLight.Beam(to,to-dir*13+normal*i*5,3,tint,.93f);
        if(attached>=0)CombatLight.Glint(to,angle,24,tint,.88f);
        PPArt.Tex("sweep",Route,to,angle,Route==3?23:33,tint);
        return false;
    }
}

public sealed class PPZone:ModProjectile
{
    private struct Capture
    {
        public int Index,Stamp;
        public Capture(NPC n){Index=n.whoAmI;Stamp=n.GetGlobalNPC<PPDisplacement>().SpawnId;}
        public NPC Get()
        {
            NPC n=Main.npc[Index];
            return PPCombat.Valid(n)&&n.GetGlobalNPC<PPDisplacement>().SpawnId==Stamp?n:null;
        }
    }
    private readonly List<Capture> locked=new();
    private int age;
    private int Route=>(int)Projectile.ai[0]/16;
    private int Mode=>(int)Projectile.ai[0]%16;
    private Vector2 End=>new(Projectile.ai[1],Projectile.ai[2]);
    private int Flight=>Route==4?19:24;
    private int EndAt=>Route==4?50:Flight+480;
    private float Radius=>Route==4 ? (Mode==4?145:63) :156;
    public override string Texture=>"Terraria/Images/Projectile_"+ProjectileID.Hook;
    public override void SetDefaults()
    {
        Projectile.width=Projectile.height=15;Projectile.timeLeft=526;Projectile.tileCollide=false;Projectile.ignoreWater=true;
    }
    public override bool ShouldUpdatePosition()=>false;
    public override bool? CanDamage()=>false;
    internal static void Spawn(Projectile src,Vector2 start,Vector2 at,int route,int mode)
    {
        at=PPCombat.Clear(start,at);
        Vector2 velocity=(at-start)/(route==4?19:24);
        int i=Projectile.NewProjectile(src.GetSource_FromThis(),start,velocity,ModContent.ProjectileType<PPZone>(),
            src.damage,0,src.owner,route*16+mode,at.X,at.Y);
        if(Main.projectile.IndexInRange(i))Main.projectile[i].CritChance=src.CritChance;
    }
    public override void AI()
    {
        Player p=Main.player[Projectile.owner];
        if (!p.active||p.dead||p.HeldItem.ModItem is not PPWeapon weapon||weapon.Route!=Route){Projectile.Kill();return;}
        age++;
        if(age<=Flight)
        {
            Projectile.Center+=Projectile.velocity;
            if(age<Flight)return;
            Projectile.Center=End;
            PPArt.Audio(Route==4?(Mode==4?"p_imp_ropelauncher_s":"p_imp_ropelauncher_h"):"p_skill_seasummon",
                End,SoundID.Item60);
            if(Projectile.owner==Main.myPlayer)
            {
                var picked=PPCombat.Pick(End,End,Radius-6,Route==4?(Mode==4?12:1):1);
                foreach(NPC n in picked)locked.Add(new Capture(n));
                if(Route==5&&picked.Count>0)
                {
                    Vector2 rim=End-picked[0].Center;
                    PPCombat.Damage(Projectile,picked[0],.5f,Math.Min(rim.Length(),72),rim,stun:45);
                }
            }
        }
        int stage=age-Flight;
        if(Projectile.owner==Main.myPlayer)
        {
            if(Route==4&&stage==6)
                foreach(var ticket in locked)
                {
                    NPC n=ticket.Get();
                    if(n==null || !PPCombat.Visible(End,n) || !PPCombat.Visible(p.MountedCenter,n))continue;
                    Vector2 pull=PPCombat.PullTo(p,n);
                    PPCombat.Damage(Projectile,n,Mode==4?2f:Mode==7?1.7f:.84f,
                        Math.Min(pull.Length(),Mode==4?278:211),pull,slow:Mode==4?210:Mode==7?96:0,arts:Mode==4,slowRate:.42f);
                    PPArt.Spawn(Projectile,n.Center,pull.SafeNormalize(Vector2.UnitX),4,1,54);
                }
            if(Route==5)
            {
                if(stage>=0 && stage<480 && stage%20==0)
                    foreach(NPC n in PPCombat.Pick(End,End,Radius,12))
                        if(PPCombat.Mobile(n))
                        {
                            var g=n.GetGlobalNPC<PPDisplacement>();g.ApplySlow(21,.50f);
                            if(locked.Count>0&&locked[0].Index==n.whoAmI&&locked[0].Stamp==g.SpawnId)g.Stun=Math.Max(g.Stun,21);
                        }
                if(stage>=60 && stage<=460 && (stage-60)%90==0)
                {
                    foreach(NPC n in PPCombat.Pick(End,End,Radius,12))
                    {
                        Vector2 pull=End-n.Center;
                        PPCombat.Damage(Projectile,n,1.30f,Math.Min(pull.Length(),65),pull,slow:95,arts:true,slowRate:.50f);
                    }
                    PPArt.Spawn(Projectile,End,Vector2.UnitX,5,2,Radius);
                    PPArt.Audio("p_imp_seasword_s",End,SoundID.Item29,.76f);
                }
                if(stage==480)
                {
                    foreach(NPC n in PPCombat.Pick(End,End,Radius,12))
                    {
                        if(!PPCombat.Visible(p.MountedCenter,n))continue;
                        Vector2 pull=PPCombat.PullTo(p,n);
                        PPCombat.Damage(Projectile,n,.78f,Math.Min(pull.Length(),270),pull);
                        PPArt.Spawn(Projectile,n.Center,pull.SafeNormalize(Vector2.UnitX),5,1,51);
                    }
                    PPArt.Audio("p_imp_seasword_h",End,SoundID.Item35);
                    PPArt.Spawn(Projectile,End,(p.MountedCenter-End).SafeNormalize(Vector2.UnitX),5,2,Radius*1.15f);
                }
            }
        }
        if(age>=EndAt)Projectile.Kill();
        if(stage>=0)PPArt.Light(End,Route,.55f);
    }
    public override bool PreDraw(ref Color lightColor)
    {
        Color c=PPArt.ColorFor(Route,true),g=c;g.A=0;
        if(age<Flight)
        {
            PPArt.Tex("sweep",Route,Projectile.Center,Projectile.velocity.ToRotation(),26,c);
            PPArt.Line(Projectile.Center-Projectile.velocity*1.7f,Projectile.Center,g*.48f,3);
            return false;
        }
        int stage=age-Flight;float t=Main.GlobalTimeWrappedHourly;
        Vector2 center=Projectile.Center;
        if(Route==4)
        {
            float expand=MathHelper.SmoothStep(.17f,1,Math.Clamp(stage/8f,0,1));
            float close=MathHelper.SmoothStep(1,.22f,Math.Clamp((stage-12)/19f,0,1));
            float size=Radius*expand*close;
            if(stage>12)center=Vector2.Lerp(center,Main.player[Projectile.owner].MountedCenter,(1-close)*.78f);
            // The original net icon is only a small center glint; do not magnify its bright atlas plate.
            PPArt.Tex("burst",4,center,t*.24f,size*.24f,c,.38f);
            for(int i=0;i<3;i++)
               PPArt.Arc(center,.12f,size*(i+1)/3f,.62f,0,MathHelper.TwoPi,g*(i==2?.64f:.35f),i==2?2.8f:1.6f,22);
            // Draw the body as individual chord stitches, with no filled quad beneath the mesh.
            for(int i=-2;i<=2;i++)
            {
                float x=i*size/3.35f, span=MathF.Sqrt(Math.Max(0,size*size-x*x));
                PPArt.Line(center+new Vector2(-span,x*.62f),center+new Vector2(span,x*.62f),g*.34f,1.15f);
                PPArt.Line(center+new Vector2(x,-span*.62f),center+new Vector2(x,span*.62f),g*.27f,1.05f);
            }
            Vector2 Node(float a)=>center+new Vector2(MathF.Cos(a)*size,MathF.Sin(a)*size*.62f);
            for(int i=0;i<8;i++)
            {
                float a=t*.34f+i*MathHelper.PiOver4;Vector2 tip=Node(a);
                CombatLight.Glint(tip,a,13,c,.82f);
                PPArt.Line(center,tip,c*.42f,1.35f);
                PPArt.Line(tip,Node(a+MathHelper.PiOver4),g*.52f,2.05f);
            }
        }
        else
        {
            float grow=MathHelper.SmoothStep(.2f,1,Math.Clamp(stage/28f,0,1));
            float fade=MathHelper.SmoothStep(.35f,.9f,Math.Clamp((480-stage)/26f,0,1));
            // Spiral inward toward the capture point, not around the caster.
            for(int j=0;j<3;j++)
            {
                float turn=t*3.6f+j*MathHelper.TwoPi/3;
                Vector2 prev=center;
                for(int k=1;k<=22;k++)
                {
                    float u=k/22f, d=Radius*u*grow;
                    float b=turn-u*4.7f;
                    Vector2 pt=center+new Vector2(MathF.Cos(b)*d,MathF.Sin(b)*d*.46f-(1-u)*u*Radius*.58f);
                    CombatLight.Beam(prev,pt,7*u+1,c,fade*.57f);
                    prev=pt;
                }
            }
            for(int ring=0;ring<4;ring++)
            {
                float r=Radius*(.31f+ring*.215f)*grow;
                float phase=(ring%2==0?t:-t)*(1.5f+ring*.16f);
                PPArt.Arc(center,.13f,r,.54f,phase,MathHelper.TwoPi*.87f,g*fade*(ring==3?.62f:.43f),ring==3?4:2.3f,31);
                PPArt.Tex(ring%2==0?"sweep":"burst",5,center,phase,r*1.33f,g,fade*.18f);
            }
            for(int a=0;a<5;a++)
            {
               float angle=t*(1.82f+a*.07f)+a*.78f;
               Vector2 off=new(MathF.Cos(angle)*Radius*.86f,MathF.Sin(angle)*Radius*.47f);
               PPArt.Line(center+off*.66f,center+off,g*fade*.35f,4);
            }
        }
        return false;
    }
}
