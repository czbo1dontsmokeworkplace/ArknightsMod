using System;
using ArknightsMod.Players;
using ArknightsMod.Content.Items.Weapons;
using ArknightsMod.Content.Items.Material;
using ArknightsMod.Content.Tiles.Infrastructure;
using ArknightsMod.Content.OperatorSupport;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Weapons1219;


internal static class FieldDraw
{
    internal static Color Hue(int f)=>f switch
    {
        0=>new(255,199,58),1=>new(255,100,82),2=>new(255,143,42),3=>new(255,223,119),
        4=>new(84,212,255),5=>new(255,92,184),_=>new(255,118,94)
    };
    internal static bool Hostile(NPC n)=>n.active && !n.friendly && !n.dontTakeDamage &&
        (n.CanBeChasedBy() || n.type==NPCID.TargetDummy);
    internal static bool Touches(NPC n,Vector2 at,float r)=>Vector2.DistanceSquared(Vector2.Clamp(at,n.TopLeft,n.BottomRight),at)<=r*r;
    internal static int Ticks(float seconds)=>Math.Max(1,(int)MathF.Round(seconds*60*WeaponPlayer.ActiveDurationMultiplier));
    internal static void Burst(Vector2 at,int family,float size,int power)
    {
        if(Main.dedServ)return;
        var col=Hue(family);
        for(int i=0;i<5*power;i++)
        {
            Vector2 axis=(i*MathHelper.TwoPi/(5*power)+.32f).ToRotationVector2();
            var d=Dust.NewDustPerfect(at+axis*3,DustID.TintableDustLighted,axis*(size*.065f),60,
                i%3==0?Color.White:col,1.06f);
            d.noGravity=true;
        }
    }
}

public abstract class FieldDebuff : ModBuff
{
    public override string Texture=>"Terraria/Images/Buff_"+BuffID.Slow;
    public override void SetStaticDefaults(){Main.debuff[Type]=true;Main.buffNoSave[Type]=true;}
}
public sealed class Snared : FieldDebuff {}
public sealed class AirDrag : FieldDebuff {}
public sealed class GravityLift : FieldDebuff {}
public sealed class GroundBound : FieldDebuff {}
public sealed class FieldStun : FieldDebuff {}
public sealed class FieldFracture : FieldDebuff
{
    public override string Texture=>"Terraria/Images/Buff_"+BuffID.BrokenArmor;
}
public sealed class FieldControl : GlobalNPC
{
    public override bool InstancePerEntity=>true;
    internal float Fracture,Drag=.8f;
    private ulong impactUntil;
    private int impactFamily;
    private float impactAngle;
    internal void Flash(int family,float angle)
    {
        impactUntil=Main.GameUpdateCount+11;
        impactFamily=family;
        impactAngle=angle;
    }
    public override void PostDraw(NPC n,SpriteBatch batch,Vector2 screenPosition,Color drawColor)
    {
        if(n.friendly)return;
        if(n.HasBuff<Snared>())
        {
            var at=n.Bottom-Vector2.UnitY*8;
            float rx=Math.Clamp(n.width*.65f,13,39);
            CombatLight.Arc(at,.17f,rx,7,0,MathHelper.TwoPi,6,Color.Gold,.9f);
            CombatLight.Arc(at,-.17f,rx,7,0,MathHelper.TwoPi,4,Color.White,.7f);
        }
        if(n.HasBuff<FieldStun>())
        {
            float phase=Main.GameUpdateCount*.11f;
            for(int i=0;i<3;i++)
            {
                var axis=(phase+i*2.0944f).ToRotationVector2();
                CombatLight.Glint(n.Top-Vector2.UnitY*10+axis*new Vector2(17,4),phase,12,Color.Gold,.92f);
            }
        }
        if(n.HasBuff<FieldFracture>())
            CombatLight.Arc(n.Center,0,15,19,1.7f,2.68f,7,Color.OrangeRed,.85f);
        if(n.HasBuff<GravityLift>() || n.HasBuff<GroundBound>())
        {
            float t=Main.GameUpdateCount*.08f;
            var pos=n.HasBuff<GravityLift>()?n.Bottom:n.Top;
            CombatLight.Arc(pos,0,29,8,t,5,6,FieldDraw.Hue(6),.8f);
            CombatLight.Arc(pos,0,22,6,-t,4,4,Color.White,.77f);
        }
        if(impactUntil<=Main.GameUpdateCount)return;
        float power=(impactUntil-Main.GameUpdateCount)/11f;
        Color c=FieldDraw.Hue(impactFamily);
        Vector2 center=n.Center;
        CombatLight.Glint(center,impactAngle+.42f,43*power,c,power);
        if(impactFamily==5)
        {
            for(int i=0;i<6;i++)
            {
                var axis=(impactAngle+i*1.0472f).ToRotationVector2();
                CombatLight.Spot(center+axis*(8+24*(1-power)),17*power,11*power,axis.ToRotation(),i%2==0?c:Color.Aqua,power);
            }
        }
        else if(impactFamily==4)
        {
            for(int i=-1;i<=1;i++)
            {
                var axis=(impactAngle+i*.56f).ToRotationVector2();
                CombatLight.Beam(center,center+axis*(63-24*power),6*power,c,power);
            }
        }
        else if(impactFamily==6)
        {
            CombatLight.Arc(center,impactAngle+.4f,12+power*31,16,0,MathHelper.TwoPi,8,c,power);
            CombatLight.Arc(center,impactAngle-.4f,12+power*31,16,0,MathHelper.TwoPi,4,Color.White,power);
        }
    }
    public override void ResetEffects(NPC npc)
    {
        if(!npc.HasBuff<FieldFracture>())Fracture=0;
        if(!npc.HasBuff<AirDrag>())Drag=.8f;
    }
    public override void ModifyIncomingHit(NPC npc,ref NPC.HitModifiers modifiers)
    {
        if(npc.HasBuff<FieldFracture>())modifiers.Defense*=1-Fracture;
    }
    public override bool PreAI(NPC n)
    {
        if(n.boss || n.realLife>=0 || !n.HasBuff<FieldStun>())return true;
        n.velocity=Vector2.Zero;
        return false;
    }
    public override void PostAI(NPC n)
    {
        if(n.boss || n.realLife>=0 || n.friendly)return;
        if(n.HasBuff<AirDrag>())n.velocity*=1-Drag;
        if(n.HasBuff<GravityLift>())n.velocity.Y=Math.Clamp(n.velocity.Y-.65f,-1.5f,-.25f);
        if(n.HasBuff<GroundBound>())n.velocity.Y=Collision.SolidCollision(n.BottomLeft,n.width,3)?0:4;
        if(n.HasBuff<Snared>())n.velocity=Vector2.Zero;
    }
}

// A pulse delivers damage exactly once. Secondary hits are separate pulses so that
// aftershocks can proc independently and mines expiring out of hand cannot detonate.
public sealed class FieldPulse : ModProjectile
{
    public override string Texture=>"Terraria/Images/Projectile_"+ProjectileID.WoodenArrowFriendly;
    int F=>(int)Projectile.ai[0];
    int Mode=>(int)Projectile.ai[1];
    int Rank=>(int)Projectile.ai[2]%100;
    int Target=>(int)Projectile.ai[2]/100-1;
    int Age=>18-Projectile.timeLeft;
    internal static float Radius(int f,int mode)=>f switch {0=>mode==2?114:76,1=>35,2=>mode==1?96:136,3=>mode==1?38:mode==2?104:144,_=>28};
    internal static void Spawn(Projectile source,Vector2 at,int f,int skill,int rank,int damage,int target=-1)
    {
        if(source.owner!=Main.myPlayer)return;
        Projectile.NewProjectile(source.GetSource_FromThis(),at,Vector2.Zero,ModContent.ProjectileType<FieldPulse>(),
            damage,0,source.owner,f,skill,rank+(target+1)*100);
    }
    public override void SetDefaults()
    {
        Projectile.width=Projectile.height=8;Projectile.timeLeft=18;
        Projectile.ignoreWater=true;Projectile.tileCollide=false;Projectile.penetrate=-1;
        Projectile.usesLocalNPCImmunity=true;Projectile.localNPCHitCooldown=-1;
    }
    public override void OnSpawn(IEntitySource source)
    {
        Projectile.friendly=true;
        Projectile.DamageType=F==0?DamageClass.Ranged:DamageClass.Summon;
        FieldDraw.Burst(Projectile.Center,F,Radius(F,Mode)*.72f,2);
        if(!Main.dedServ)SoundEngine.PlaySound((F==2?SoundID.Item14:F==1?SoundID.Item37:SoundID.Item93)
            with {Volume=.44f},Projectile.Center);
    }
    public override bool? CanDamage()=>Age==0?null:false;
    public override bool? CanHitNPC(NPC n)=> Target>=0 && n.whoAmI!=Target ? false:null;
    public override bool? Colliding(Rectangle proj,Rectangle box)
    {
        float radius=Radius(F,Mode);
        return Vector2.DistanceSquared(Vector2.Clamp(Projectile.Center,box.TopLeft(),box.BottomRight()),Projectile.Center)<=radius*radius;
    }
    public override void AI()
    {
        if(Age==8 && ((F==0 && Mode==0) || (F==2 && Mode==2)))
            Spawn(Projectile,Projectile.Center,F,-1,Rank,F==0?Math.Max(1,Projectile.damage/2):Projectile.damage);
        if(!Main.dedServ)Lighting.AddLight(Projectile.Center,FieldDraw.Hue(F).ToVector3()*(Projectile.timeLeft/24f));
    }
    public override void OnHitNPC(NPC n,NPC.HitInfo hit,int damageDone)
    {
        n.GetGlobalNPC<FieldControl>().Flash(F,-.44f);
        float Value(string key)=>Ranks.Stat(F,Mode==-1?2:Mode,Rank,key);
        int Time(string key)=>FieldDraw.Ticks(Value(key));
        if(F==0 && Main.rand.NextFloat()<.4f)
            n.AddBuff(ModContent.BuffType<AirDrag>(),Mode==2?Time("sluggish"):FieldDraw.Ticks(2f));
        if(F==1 && Mode==1)n.AddBuff(ModContent.BuffType<Snared>(),Time("constraint"));
        if(F==1 && Mode==2 && !n.boss && n.realLife<0 && n.knockBackResist>0)
        {
            int dir=Math.Sign(n.Center.X-Main.player[Projectile.owner].Center.X);
            n.velocity=new Vector2(dir*(Rank>=10?17:Rank>=7?13:9),-6)*n.knockBackResist;
            n.netUpdate=true;
        }
        if(F==2 && Mode==1)n.AddBuff(ModContent.BuffType<FieldStun>(),Time("stun"));
        if(F==2 && Mode!=1 || F==3 && Mode==1)
        {
            var status=n.GetGlobalNPC<FieldControl>();
            status.Fracture=Math.Max(status.Fracture,-Value("def"));
            n.AddBuff(ModContent.BuffType<FieldFracture>(),Time("duration"));
        }
        if(F==3 && Mode==2)
        {
            int hits=0;
            foreach(var other in Main.ActiveNPCs)
                if(FieldDraw.Hostile(other)&&FieldDraw.Touches(other,Projectile.Center,Radius(F,Mode)))hits++;
            n.AddBuff(ModContent.BuffType<Snared>(),Time(hits==1?"duration_2":"duration"));
        }
        if(F==3 && Mode==3)n.AddBuff(ModContent.BuffType<AirDrag>(),Time("sluggish"));
    }
    public override bool PreDraw(ref Color lightColor)
    {
        var at=Projectile.Center;
        Color c=FieldDraw.Hue(F);
        float t=Age/18f,power=1-t;
        float r=Radius(F,Mode)*(1-MathF.Pow(power,4)*.88f);
        CombatLight.Spot(at,r*2.1f,r*1.3f,0,c,.64f*power);
        CombatLight.Glint(at,-.22f,80*power,c,power);
        if(F==1)
        {
            for(int side=-1;side<=1;side+=2)
                CombatLight.Arc(at,side*(.28f+t*1.2f),r,r*.64f,0,MathHelper.Pi,9,c,power);
        }
        else if(F==3 && Mode==3)
        {
            for(int i=0;i<4;i++)
            {
                var dir=(MathHelper.PiOver2*i).ToRotationVector2();
                CombatLight.Beam(at,at+dir*r,24,c,power);
                CombatLight.Beam(at,at+dir*r,5,Color.White,power);
                CombatLight.Glint(at+dir*r,t,27,c,power);
            }
        }
        else
        {
            CombatLight.Arc(at,0,r,r*.51f,-t,MathHelper.TwoPi,12,c,power,28);
            CombatLight.Arc(at,0,r*.84f,r*.41f,t,MathHelper.TwoPi,4,Color.White,power,24);
            if(F==0 || F==2)CombatLight.Spot(at-Vector2.UnitY*r*.3f,r*.28f,r*1.7f,0,c,power);
        }
        return false;
    }
}
