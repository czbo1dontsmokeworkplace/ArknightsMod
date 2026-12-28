using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Items.Weapons.Guard.Brawlers1218;

public sealed class FistBeat1218 : ModProjectile
{
    public override string Texture=>"Terraria/Images/Projectile_0";
    private int Actor=>(int)Projectile.ai[0];
    private FistMode Mode=>(FistMode)(int)Projectile.ai[1];
    private int Key=>(int)Projectile.ai[2];
    private int Serial=>Key/4;
    private int Age=>(int)Projectile.localAI[0];
    private FistSequence Score=>FistScore.Get(Actor,Mode,Math.Clamp(Key%4,1,3));
    private Vector2 Axis=>Projectile.velocity.SafeNormalize(Vector2.UnitX);
    public override void SetDefaults()
    {
        Projectile.width=Projectile.height=2;Projectile.friendly=false;Projectile.hostile=false;
        Projectile.tileCollide=false;Projectile.ignoreWater=true;Projectile.timeLeft=50;
    }
    public override bool? CanDamage()=>false;
    public override bool ShouldUpdatePosition()=>false;
    private int Side(int slot)=>((Serial+slot)&1)==0?1:-1;
    internal static Vector2 Shoulder(Player p)=>p.MountedCenter+new Vector2(0f,-8f*p.gravDir);
    private Vector2 VectorFor(int slot)=>Axis.RotatedBy((Score.Arc*.5f)*Side(slot));
    private int ActiveSlot(FistSequence s)
    {
        int slot=0;
        for(int i=1;i<3;i++)if(s.At(i)>=0 && Age >= (s.At(i-1)+s.At(i))/2)slot=i;
        return slot;
    }
    public override void AI()
    {
        Player p=Main.player[Projectile.owner];
        if(!p.active || !p.GetModPlayer<FistPlayer1218>().IsBeat(Actor)){Projectile.Kill();return;}
        Projectile.Center=Shoulder(p);
        FistSequence s=Score;
        int tick=(int)++Projectile.localAI[0];
        if(tick>s.Ticks){Projectile.Kill();return;}
        int slot=ActiveSlot(s);
        float lean=VectorFor(slot).ToRotation();
        float prep=MathF.Sin(MathHelper.Clamp(1f-Math.Abs(tick-s.At(slot))/3.2f,0f,1f)*MathHelper.PiOver2);
        p.SetCompositeArmFront(true,prep>.5f?Player.CompositeArmStretchAmount.Full:Player.CompositeArmStretchAmount.ThreeQuarters,
            (lean + Side(slot)*(.75f-.73f*prep))*p.gravDir - MathHelper.PiOver2);
        p.SetCompositeArmBack(true,prep>.5f?Player.CompositeArmStretchAmount.Quarter:Player.CompositeArmStretchAmount.ThreeQuarters,
            (lean-Side(slot)*1.05f)*p.gravDir - MathHelper.PiOver2);
        if(tick==1)
            FistFx1218.WindUp(Projectile.Center,Actor,Mode);
        if(Mode==FistMode.MountainStance && tick==3)FistFx1218.Audio("p_imp_tigerpunch_s_1",Projectile.Center,.48f, SoundID.Item1);
        for(int i=0;i<3;i++)
        {
            if(tick!=s.At(i))continue;
            if(Projectile.owner==Main.myPlayer)
            {
                Vector2 v=VectorFor(i);
                Projectile.NewProjectile(Projectile.GetSource_FromThis(),Projectile.Center,v,
                    ModContent.ProjectileType<FistContact1218>(),Math.Max(1,(int)MathF.Round(Projectile.damage*FistScore.Scale(Mode,i))),
                    0,Projectile.owner,Actor,(int)Mode,Key*4+i);
            }
            if(Mode==FistMode.MountainCrash)
                FistFx1218.Audio(i==0?"p_imp_tigerpunch_d_1":"p_imp_tigerpunch_d_2",Projectile.Center,.63f,SoundID.Item14);
            else if(Mode==FistMode.MountainStance)
                FistFx1218.Audio("p_imp_tigerpunch_s_2",Projectile.Center,.61f,SoundID.Item1);
        }
    }
    public override bool PreDraw(ref Color lightColor)
    {
        var s=Score;
        var p=Main.player[Projectile.owner];
        if(p.HeldItem.ModItem is not Fists1218 glove || glove.Actor!=Actor)return false;
        int slot=ActiveSlot(s);
        float prep=MathF.Sin(MathHelper.Clamp(1f-Math.Abs(Age-s.At(slot))/3.2f,0f,1f)*MathHelper.PiOver2);
        float angle=VectorFor(slot).ToRotation()+Side(slot)*(.75f-.73f*prep);
        var stretch=prep>.5f?Player.CompositeArmStretchAmount.Full:Player.CompositeArmStretchAmount.ThreeQuarters;
        var hand=p.GetFrontHandPosition(stretch,angle*p.gravDir-MathHelper.PiOver2);
        var tex=TextureAssets.Item[p.HeldItem.type].Value;
        float length=Actor switch {0=>16,1=>22,2=>21,_=>18};
        bool flip=Axis.X*p.gravDir<0;
        Main.EntitySpriteDraw(tex,hand-Main.screenPosition,null,Color.Lerp(lightColor,Color.White,.59f),
            angle,tex.Size()*new Vector2(.29f,.50f),length/tex.Width,flip?SpriteEffects.FlipVertically:SpriteEffects.None);
        for(int i=0;i<3;i++)
        {
            int beat=s.At(i);
            if(beat<0||Age<beat-3||Age>beat+5)continue;
            float intensity=1f-Math.Abs(Age-beat)/6f;
            FistFx1218.DrawStroke(Actor,Mode,i,Projectile.Center,VectorFor(i),s.Reach,intensity,Age-beat,Side(i));
        }
        return false;
    }
}

public sealed class FistContact1218 : ModProjectile
{
    public override string Texture=>"Terraria/Images/Projectile_0";
    private int Actor=>(int)Projectile.ai[0];
    private FistMode Mode=>(FistMode)(int)Projectile.ai[1];
    private int Key=>(int)Projectile.ai[2];
    private int PendingLife, played;
    private int Slot=>Key%4;
    private int MoveKey=>Key/4;
    private int Serial=>MoveKey/4;
    private FistSequence Score=>FistScore.Get(Actor,Mode,Math.Clamp(MoveKey%4,1,3));
    private Player P=>Main.player[Projectile.owner];
    private Vector2 Axis=>Projectile.velocity.SafeNormalize(Vector2.UnitX);
    public override bool ShouldUpdatePosition()=>false;
    public override void SetDefaults()
    {
        Projectile.width=Projectile.height=16;Projectile.friendly=true;
        Projectile.DamageType=DamageClass.Melee;Projectile.penetrate=1;
        Projectile.tileCollide=false;Projectile.ignoreWater=true;Projectile.timeLeft=3;
        Projectile.usesLocalNPCImmunity=true;Projectile.localNPCHitCooldown=-1;
        Projectile.ArmorPenetration=0;Projectile.knockBack=0;
    }
    public override void OnSpawn(IEntitySource source)=>Projectile.penetrate=Score.Cap;
    public override bool? CanCutTiles()=>false;
    public override void AI()
    {
        if(!P.active||!P.GetModPlayer<FistPlayer1218>().IsBeat(Actor)){Projectile.Kill();return;}
        Projectile.Center=FistBeat1218.Shoulder(P);
    }
    public override bool? CanHitNPC(NPC target)
    {
        if(target.friendly||target.dontTakeDamage)return false;
        if(Mode==FistMode.YueClean && Slot==1 && Projectile.owner==Main.myPlayer &&
            !P.GetModPlayer<FistPlayer1218>().HasSweep(Serial,target.whoAmI))return false;
        return null;
    }
    public override bool? Colliding(Rectangle projHitbox,Rectangle target)
    {
        Vector2 c=FistBeat1218.Shoulder(P), end=c+Axis*Score.Reach;
        Vector2 nearest=Vector2.Clamp(c,target.TopLeft(),target.BottomRight());
        if(Vector2.DistanceSquared(c,nearest)>45f*45f||
            !Collision.CanHitLine(c-new Vector2(1),2,2,target.TopLeft(),target.Width,target.Height))return false;
        float at=0;
        return Collision.CheckAABBvLineCollision(target.TopLeft(),target.Size(),c+Axis*4f,end,15f,ref at)||
            (Score.Arc>.25f&&(Collision.CheckAABBvLineCollision(target.TopLeft(),target.Size(),c+Axis*4f,
                c+Axis.RotatedBy(Score.Arc)*Score.Reach,14f,ref at) ||
                Collision.CheckAABBvLineCollision(target.TopLeft(),target.Size(),c+Axis*4f,
                c+Axis.RotatedBy(-Score.Arc)*Score.Reach,14f,ref at)));
    }
    public override void ModifyHitNPC(NPC target,ref NPC.HitModifiers modifiers)
    {
        PendingLife=Math.Max(0,target.life);
        modifiers.Knockback *= 0f;
    }
    public override void OnHitNPC(NPC target,NPC.HitInfo hit,int damageDone)
    {
        Vector2 c=FistBeat1218.Shoulder(P);
        Vector2 near=Vector2.Clamp(c+Axis*Score.Reach,target.Hitbox.TopLeft(),target.Hitbox.BottomRight());
        if(played++==0)FistFx1218.PunchSound(Actor,Mode,near,Slot);
        if(Projectile.owner==Main.myPlayer)
            Projectile.NewProjectile(Projectile.GetSource_FromThis(),near,Axis,
                ModContent.ProjectileType<FistImpact1218>(),0,0,Projectile.owner,Actor,(int)Mode,Slot);
        var fighter=P.GetModPlayer<FistPlayer1218>();
        if(Mode==FistMode.YueClean && Slot==0 && damageDone>0)
            fighter.MarkSweep(Serial,target.whoAmI);
        fighter.Land(Actor,Mode,Serial,target,Math.Min(PendingLife,damageDone));
    }
    public override bool PreDraw(ref Color lightColor)=>false;
}

public sealed class FistImpact1218 : ModProjectile
{
    public override string Texture=>"Terraria/Images/Projectile_0";
    public override void SetDefaults()
    {
        Projectile.width=Projectile.height=2;Projectile.tileCollide=false;Projectile.timeLeft=17;Projectile.ignoreWater=true;
    }
    public override bool ShouldUpdatePosition()=>false;
    public override bool? CanDamage()=>false;
    public override bool PreDraw(ref Color lightColor)
    {
        FistFx1218.DrawImpact((int)Projectile.ai[0],(FistMode)(int)Projectile.ai[1],(int)Projectile.ai[2],
            Projectile.Center,Projectile.velocity,Math.Clamp((17-Projectile.timeLeft)/17f,0,1));
        return false;
    }
}

internal static class FistFx1218
{
    private const string Sounds="ArknightsMod/Sounds/Weapons1218/";
    internal static void Audio(string sound,Vector2 c,float v,SoundStyle fallback)
    {
        if(Main.dedServ)return;
        if(sound!=null&&ModContent.HasAsset(Sounds+sound))
            SoundEngine.PlaySound(new SoundStyle(Sounds+sound){Volume=v,MaxInstances=3},c);
        else SoundEngine.PlaySound(fallback with {Volume=v*.62f,MaxInstances=3},c);
    }
    internal static void PunchSound(int a,FistMode m,Vector2 p,int i)
    {
        if(m==FistMode.MountainCrash||m==FistMode.MountainStance)return; // Native OnPlayAudio hand cue already fired.
        string clip=a switch { 0=>"p_atk_punch_n",1=>m==FistMode.TigerSoul?"p_imp_spiritbreak":
            m==FistMode.TigerDouble?"p_atk_punch_h":"p_atk_punch_n",2=>m==FistMode.MountainHook?
            "p_imp_tigerpunch_h":"p_imp_tigerpunch_n",_=>m==FistMode.YueStack?"p_imp_cypunch_d":
            m==FistMode.YueClean?i==0?"p_imp_cypunch_h1":"p_imp_cypunch_h":
            m==FistMode.YueAuto||m==FistMode.YueRite?"p_atk_cypunch_s":"p_imp_cypunch_n"};
        Audio(clip,p,a==0?.53f:.68f,SoundID.Item1);
    }
    internal static void WindUp(Vector2 p,int a,FistMode m)
    {
        if(a==FistScore.Tiger&&m==FistMode.TigerSoul)
            Audio("p_atk_spiritbreak",p,.44f,SoundID.Item1);
        if(a==FistScore.Yue)
            Audio(m==FistMode.YueStack?"p_atk_cypunch_d":m==FistMode.YueClean?"p_atk_cypunch_h":
                m==FistMode.YueRite?"p_atk_cypunch_s1":m==FistMode.YueAuto?"p_atk_cypunch_sboost":"p_atk_cypunch_n",p,.46f,SoundID.Item1);
    }
    internal static void Cast(Player p,int a,FistMode m,bool end,bool silent=false)
    {
        if(Main.dedServ)return;
        if(!silent) Audio(m==FistMode.YueAuto?"p_atk_cypunch_sboost":"b_char_atkboost",p.Center,.76f,SoundID.Item43);
        if(p.whoAmI==Main.myPlayer)
            Projectile.NewProjectile(p.GetSource_Misc("Brawler1218 stance"),p.Center,new Vector2(p.direction,0),
                ModContent.ProjectileType<FistAura1218>(),0,0,p.whoAmI,a,(int)m,end?1:0);
    }
    internal static void Stance(Player p,int a,int skill,bool awakened)
    {
        if(Main.dedServ)return;
        Color c=a==1?new(168,91,226):a==2?new(187,184,141):new(232,173,96);
        Lighting.AddLight(p.Center,c.ToVector3()*.26f);
        if(Main.GameUpdateCount%18==0)
        {
            var d=Dust.NewDustPerfect(p.Center+new Vector2(9+2*skill,-7)*p.direction,
                DustID.TintableDustLighted,new Vector2(-.16f,-.51f),150,c,.66f);
            d.noGravity=true;
        }
    }
    private static Color Hue(int a,FistMode m)=>a switch
    {
        0=>new(253,198,76),1=>m==FistMode.TigerSoul?new(218,126,244):new(255,143,55),
        2=>new(247,211,165),_=>new(224,203,155)
    };
    private static void Draw(string key,Vector2 p,float a,float w,float h,Color c,
        SpriteEffects flip=SpriteEffects.None,float phase=0,int variant=0)
    {
        if(c.A==0 || !float.IsFinite(w) || !float.IsFinite(h) || !float.IsFinite(a) ||
            !float.IsFinite(p.X) || !float.IsFinite(p.Y) || w<1 || h<1)return;
        w=Math.Min(w,62f); h=Math.Min(h,48f); // Cosmetic world pixels, never derived from NPC or distance.
        Texture2D t=FistDrawMaterials.Get(key);
        int grid=key switch { "TigerFlame"=>6, "BeeRapid" or "YueHit" or "YueDisk"=>2, _=>1 };
        int count=grid*grid;
        int frame=(Math.Clamp((int)(phase*count),0,count-1)+variant%count+count)%count;
        int cw=t.Width/grid,ch=t.Height/grid;
        Rectangle region=new((frame%grid)*cw,(frame/grid)*ch,cw,ch);
        Main.EntitySpriteDraw(t,p-Main.screenPosition,region,c,a,new Vector2(cw,ch)*.5f,
            new Vector2(w/cw,h/ch),flip,0);
    }
    internal static void DrawStroke(int a,FistMode m,int hit,Vector2 c,Vector2 axis,float reach,float f,int frame,int hand)
    {
        Vector2 normal=new(-axis.Y,axis.X);
        Vector2 tip=c+axis*(reach*.78f)+normal*hand*3f;
        var hue=Hue(a,m);
        string key=a switch {
            0=>m==FistMode.BeeRush?"BeeRapid":"BeeTrail",
            1=>m==FistMode.TigerSoul?"TigerTrail":m==FistMode.TigerDouble?"TigerMark":"TigerHit",
            2=>m==FistMode.MountainCrash?"MountainCrash":m is FistMode.MountainHook or FistMode.MountainStance?"MountainHook":"MountainTrail",
            _=>m==FistMode.YueClean?"YueFlow":m is FistMode.YueAuto or FistMode.YueRite?"YueInk":m==FistMode.YueStack?"YueStamp":"YueHit" };
        float swing=axis.ToRotation(),phase=Math.Clamp((frame+3)/8f,0,1);
        Vector2 wrist=c+axis*11+normal*hand*3;
        if(a==0)
        {
            for(int j=-1;j<=1;j++)
            {
                Vector2 start=wrist+normal*(j*5+hand*2);
                CombatLight.Beam(start,start+axis*(15+8*phase),j==0?3.8f:1.6f,hue,f*.8f);
            }
        }
        else if(a==1)
        {
            // Three claw cuts enter the target from the same side as the striking hand.
            for(int j=-1;j<=1;j++)
                CombatLight.Arc(wrist+axis*12+normal*(hand*7+j*4),swing,20,12,-hand*2.9f,hand*(.65f+phase*2.9f),3,hue,f*.94f,9);
        }
        else if(a==2)
        {
            float power=m==FistMode.MountainCrash?1f:.67f;
            CombatLight.Arc(c,swing,reach*.92f,reach*.70f,-hand*1.22f,hand*(1+1.4f*phase),13,hue,f*power*.63f);
            CombatLight.Arc(c,swing,reach*.95f,reach*.73f,-hand*1.22f,hand*(1+1.4f*phase),3,Color.White,f*power);
        }
        else
        {
            float size=m==FistMode.Normal?14:21;
            for(int j=0;j<2;j++)
                CombatLight.Arc(tip,swing,size*(.32f+.15f*j),size,phase*2+j*MathHelper.Pi,2.72f,3,hue,f*.74f,10);
            CombatLight.Beam(wrist,tip+axis*9,4,Color.White,.64f*f);
        }
        float width=a==0?23:a==1?28:a==2?33:29;
        float faceHeight=m switch { FistMode.TigerDouble=>23,FistMode.MountainHook or FistMode.MountainStance=>24,
            FistMode.MountainCrash or FistMode.YueClean=>22,_=>14 };
        float strength=m is FistMode.YueClean or FistMode.YueAuto or FistMode.YueRite?.62f:.85f;
        Draw(key,tip,axis.ToRotation(),width*(1+.12f*frame),faceHeight,
             Color.Lerp(Color.White,hue,.45f)*(strength*f*.72f),hand<0?SpriteEffects.FlipVertically:SpriteEffects.None,
             Math.Clamp((frame+3)/8f,0f,1f),key=="YueHit"?hit:0);
        if(m==FistMode.BeeRush)Draw("BeeTrail",tip-axis*8,axis.ToRotation(),24,8,hue*f*.58f);
        else if(m==FistMode.TigerDouble)Draw("TigerHeavy",tip,axis.ToRotation()+hand*.52f,23,24,Color.White*f*.63f);
        else if(m is FistMode.YueAuto or FistMode.YueRite)Draw("YueDisk",tip-axis*5,axis.ToRotation()+frame*.08f,25,19,hue*f*.57f,phase:0,variant:hit);
    }
    internal static void DrawImpact(int a,FistMode m,int slot,Vector2 c,Vector2 axis,float t)
    {
        float f=(1-t)*(1-t);
        Color col=Hue(a,m);
        string key=a switch { 0=>m==FistMode.BeeRush?"BeeRapid":"BeeHit",
            1=>m==FistMode.TigerSoul?"TigerSoul":m==FistMode.TigerDouble?"TigerHeavy":"TigerHit",
            2=>"MountainHit",_=>"YueHit" };
        float impactAngle=axis.ToRotation();
        if(a==0)
        {
            // Alternating quick jabs leave a narrow pair of wake streaks.
            Vector2 y=new(-axis.Y,axis.X);
            for(int k=-1;k<=1;k+=2)
            {
                Vector2 tail=c+axis*(4+24*t)+y*k*(4+7*t);
                CombatLight.Beam(tail,tail+axis*(m==FistMode.BeeRush?23:12),2.5f,col,f*.91f);
            }
        }
        else if(a==1)
        {
            // Claw grooves travel across the contact point instead of blooming outwards.
            float sign=(slot&1)==1?-1:1;
            Vector2 blade=axis.RotatedBy(sign*.91f);
            Vector2 cross=new(-blade.Y,blade.X);
            for(int k=-1;k<=1;k++)
            {
                Vector2 at=c+cross*k*6+blade*((t-.25f)*21);
                CombatLight.Spot(at,52-20*t,4.7f,blade.ToRotation(),col,f);
                CombatLight.Beam(at-blade*15,at+blade*15,1.6f,Color.White,f*.69f);
            }
        }
        else if(a==2)
        {
            float reach=20+32*t;
            CombatLight.Arc(c-axis*10,impactAngle,reach,reach*1.22f,-1.35f,2.7f,6,col,f);
            if(m==FistMode.MountainHook || m==FistMode.MountainCrash)
                CombatLight.Arc(c-axis*12,impactAngle,reach+8,reach*1.4f,-1.1f,2.2f,3,Color.White,f);
        }
        if(a==3 && m!=FistMode.Normal)
        {
            float radius=18+29*t;
            if(m is FistMode.YueRite or FistMode.YueAuto)
            {
                for(int k=0;k<2;k++)
                    CombatLight.Arc(c,impactAngle+.42f*t+k*MathHelper.Pi,radius*1.48f,radius*.78f,-1.8f,2.76f,5,new Color(255,161,51),f);
            }
            for(int j=0;j<4;j++)
            {
                float a0=impactAngle+j*MathHelper.PiOver2+.5f*t;
                CombatLight.Arc(c,a0,radius,radius,-.62f,1.19f,3.6f,col,.83f*f,7);
                CombatLight.Beam(c+a0.ToRotationVector2()*(radius-5),c+a0.ToRotationVector2()*(radius+3),2.7f,col,f);
            }
        }
        if(a==2&&m==FistMode.MountainCrash)
            CombatLight.Arc(c+Vector2.UnitY*15,0,16+42*t,5+11*t,0,MathHelper.TwoPi,5,col,.75f*f);
        CombatLight.Glint(c,impactAngle+(slot%2==0?.55f:-.55f),a==0?15:22,col,f*.54f);
        int count=a==2?5:a==3?4:3;
        float q=a==2?29:a==3?25:19;
        Draw(key,c,axis.ToRotation(),q+12*t,q*.77f+10*t,Color.Lerp(col,Color.White,.15f)*(f*.40f),phase:t,variant:key=="YueHit"?slot:0);
        if(a==2)Draw("MountainDust",c+new Vector2(0,6),0,23+18*t,13+7*t,col*f*.48f);
        if(a==3&&m!=FistMode.Normal)Draw("YueDisk",c+axis*4,slot*.4f-t,15+12*t,13+13*t,col*f*.60f,phase:0,variant:slot);
        for(int i=0;i<count;i++)
        {
            float spread=-1.14f+2.28f*i/Math.Max(1,count-1);
            Vector2 ray=axis.RotatedBy(spread + slot*.06f);
            Vector2 at=c+ray*((6+2*i)*t+3)*(1+t*2.3f);
            Draw(key,at,ray.ToRotation(),7+(4-i*.75f)*f,5,col*f*.42f,phase:t,variant:i);
        }
    }
    internal static void DrawAura(int a,FistMode m,Vector2 c,float t,bool end)
    {
        float f=(1-t)*(1-t);
        string key=a switch {0=>"BeeStart",1=>"TigerFlame",2=>m==FistMode.MountainStance?"MountainGuard":"MountainCrash",_=>"YueAwake"};
        Color hue=Hue(a,m);
        Draw(key,c+new Vector2(0,(end?8:-7)*t),t*.23f,25+30*t,28+9*t,Color.Lerp(hue,Color.White,.52f)*f,phase:t);
        for(int k=0;k<4;k++)
            Draw(key,c+new Vector2(MathF.Cos(k*1.57f)*t*28,MathF.Sin(k*1.57f)*t*17),
                t*1.45f+k,10+5*t,7,hue*f*.54f,phase:t,variant:k);
    }
}
public sealed class FistAura1218:ModProjectile
{
    public override string Texture=>"Terraria/Images/Projectile_0";
    public override void SetDefaults(){Projectile.width=Projectile.height=2;Projectile.tileCollide=false;Projectile.timeLeft=25;}
    public override bool ShouldUpdatePosition()=>false;
    public override bool? CanDamage()=>false;
    public override bool PreDraw(ref Color lightColor)
    {
        var p=Main.player[Projectile.owner];
        if(p.active)FistFx1218.DrawAura((int)Projectile.ai[0],(FistMode)(int)Projectile.ai[1],p.Center,
            (25-Projectile.timeLeft)/25f,Projectile.ai[2]>0);
        return false;
    }
}


// Use the actual source assets unmodified on disk. The small sample masks below are required
// when reusing texture fields that the original Unity shader clipped before compositing:
// direct AlphaBlend on a whole square showed corners/rectangles around the short melee swing.
internal sealed class FistDrawMaterials : ModSystem
{
    private const string Root="ArknightsMod/Assets/Weapons1218/Brawlers/";
    private static readonly Dictionary<string,Texture2D> DrawCache=new(StringComparer.Ordinal);
    private static readonly List<Texture2D> Owned=new();
    internal static Texture2D Get(string key)
    {
        if(DrawCache.TryGetValue(key,out var loaded))return loaded;
        Texture2D original=ModContent.Request<Texture2D>(Root+key,AssetRequestMode.ImmediateLoad).Value;
        if(key is not ("YueFlow" or "YueInk" or "TigerTrail" or "TigerMark" or
                       "MountainCrash" or "MountainTrail" or "MountainHook"))
            return DrawCache[key]=original;

        int w=original.Width,h=original.Height;
        Color[] pixels=new Color[w*h];original.GetData(pixels);
        bool ink=key is "YueFlow" or "YueInk";
        for(int y=0;y<h;y++)for(int x=0;x<w;x++)
        {
            int i=y*w+x;
            Color c=pixels[i];
            float tx=x/(float)Math.Max(1,w-1),ty=y/(float)Math.Max(1,h-1);
            float border=Math.Min(Math.Min(tx,1-tx),Math.Min(ty,1-ty));
            float alpha=Smooth(border/(ink?.11f:key=="TigerTrail"?.085f:.0375f));
            if(ink)
            {
                float u=2*tx-1,v=2*ty-1;
                float elliptical=MathF.Sqrt(u*u+v*v);
                alpha*=Smooth((1f-elliptical)/.31f);
                if(key=="YueFlow")alpha*=Smooth((c.A-32)/52f);
            }
            pixels[i]=c*alpha; // Light and alpha fade together, retaining premultiplied edges and source chroma.
        }
        var corrected=new Texture2D(Main.instance.GraphicsDevice,w,h);
        corrected.SetData(pixels);Owned.Add(corrected);
        return DrawCache[key]=corrected;
    }
    private static float Smooth(float f)
    {
        f=Math.Clamp(f,0,1);return f*f*(3-2*f);
    }
    public override void Unload()
    {
        var textures=Owned.ToArray();Owned.Clear();DrawCache.Clear();
        if(textures.Length>0)Main.QueueMainThreadAction(()=>{
            foreach(var t in textures)t.Dispose();
        });
    }
}
