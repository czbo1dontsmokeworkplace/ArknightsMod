using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.GameContent;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Weapons1218.Arcana;

public abstract class ArcanaProjectile : ModProjectile
{
    public override string Texture=>"Terraria/Images/Projectile_0";
    internal Player Owner=>Main.player[Projectile.owner];
    internal bool LocalOwner=>Projectile.owner==Main.myPlayer;
    internal Rite Route=>(Rite)(int)Projectile.ai[0];
    internal int Mode=>(int)Projectile.ai[1];
    internal int Age=>(int)Projectile.localAI[0];
    internal static int Dmg(float v)=>Math.Max(1,(int)v);
    internal static float Fade(int left,int ticks)=>MathHelper.Clamp(left/(float)ticks,0,1);
}

public sealed class ArcanaWindup : ArcanaProjectile
{
    // Contact beats use the original Spine attack-event ordering, not a projectile at mouse position.
    private int Beat=>Route switch{Rite.Curse=>28,Rite.Cold=>Mode==3?18:28,Rite.Thread=>Mode==2?27:38,_=>12};
    public override void SetDefaults()
    {Projectile.width=16;Projectile.height=16;Projectile.timeLeft=57;Projectile.tileCollide=false;Projectile.ignoreWater=true;}
    public override bool? CanDamage()=>false;
    public override bool ShouldUpdatePosition()=>false;
    // A fast follow-up can start before the old cast's recovery has finished.
    // Keep both spell events but let only the newest cast pose the hand.
    private bool OwnsHand()
    {
        foreach(var q in Main.ActiveProjectiles)
            if(q.owner==Projectile.owner && q.type==Type && q.whoAmI!=Projectile.whoAmI &&
               (q.localAI[0]<Age || q.localAI[0]==Age && q.whoAmI>Projectile.whoAmI))return false;
        return true;
    }
    public override void AI()
    {
        Projectile.localAI[0]++;
        if(!Owner.active||Owner.dead||Owner.HeldItem.ModItem is not ArcanaWeapon weapon||weapon.Route!=Route)
        {Projectile.Kill();return;}
        Vector2 axis=Projectile.velocity.SafeNormalize(Vector2.UnitX*Owner.direction);
        float rotation=Gesture(axis);
        if(OwnsHand())
        {
            Owner.ChangeDir(axis.X<0?-1:1);
            Owner.SetCompositeArmFront(true,Player.CompositeArmStretchAmount.Full,rotation*Owner.gravDir-MathHelper.PiOver2);
        }
        Vector2 hand=Owner.GetFrontHandPosition(Player.CompositeArmStretchAmount.Full,rotation*Owner.gravDir-MathHelper.PiOver2);
        Projectile.Center=hand+rotation.ToRotationVector2()*(Route==Rite.Dart?24:Route==Rite.Cold?34:Route==Rite.Thread?29:12);
        if(Age==Beat)
        {
            ArcanaFx.Sound(Route switch{Rite.Curse=>"p_atk_charm2_n",Rite.Cold=>"p_atk_iceprick_s",
                Rite.Thread=>"p_atk_ctlngvnl_d",_=>"p_atk_dartpistol_n"},Projectile.Center);
            if(Route==Rite.Cold && Mode==3)
            {
                var first=ArcanaFx.Find(Projectile.Center,540,true,preferWarm:true);
                var second=ArcanaFx.Find(Projectile.Center,540,true,first?.whoAmI??-1,true);
                if(first!=null)Fire((first.Center-Projectile.Center).SafeNormalize(axis),first.whoAmI);
                else Fire(axis,-1);
                if(second!=null)Fire((second.Center-Projectile.Center).SafeNormalize(axis),second.whoAmI);
            }
            else Fire(axis,-1);
        }
        if(Route==Rite.Cold&&Mode==1&&Age==Beat+4)Fire(axis,-1);
        if(Age>=Beat+6)Projectile.Kill();
    }
    private float Gesture(Vector2 axis)
    {
        int dir=axis.X<0?-1:1;
        float wind=MathHelper.SmoothStep(0,1,Math.Clamp(Age/(float)Beat,0,1));
        float snap=MathF.Sin(Math.Clamp((Age-Beat)/6f,0,1)*MathHelper.Pi);
        float lift=Route switch {Rite.Dart=>.12f,Rite.Thread=>.64f,Rite.Cold=>1.13f,_=>.52f};
        return axis.ToRotation()-dir*Owner.gravDir*((1-wind)*lift+snap*.21f);
    }
    private void Fire(Vector2 axis,int target)
    {
        if(!LocalOwner)return;
        float speed=Route switch{Rite.Curse=>13,Rite.Cold=>17,Rite.Thread=>14,_=>22};
        ArcanaFx.Spawn(Owner,Projectile.GetSource_FromThis(),ModContent.ProjectileType<ArcanaBolt>(),
            Projectile.Center,axis*speed,Dmg(Projectile.damage*(Mode==1&&Route==Rite.Cold?.68f:1)),
            Projectile.knockBack,(int)Route,Mode,target+1);
    }
    public override bool PreDraw(ref Color lightColor)
    {
        float f=Math.Clamp(Age/(float)Beat,0,1);
        if(Owner.HeldItem.ModItem is not ArcanaWeapon weapon||weapon.Route!=Route||!OwnsHand())return false;
        Vector2 direction=Projectile.velocity.SafeNormalize(Vector2.UnitX);
        float a=Gesture(direction);
        Vector2 hand=Owner.GetFrontHandPosition(Player.CompositeArmStretchAmount.Full,a*Owner.gravDir-MathHelper.PiOver2);
        var tex=TextureAssets.Item[Owner.HeldItem.type].Value;
        bool flip=direction.X*Owner.gravDir<0;
        bool staff=Route is Rite.Cold or Rite.Thread;
        Vector2 pivot=staff?new(.17f,.83f):Route==Rite.Dart?new(.23f,.47f):new(.42f,.54f);
        if(flip)pivot.Y=1-pivot.Y;
        Main.EntitySpriteDraw(tex,hand-Main.screenPosition,null,Color.White,
            a+(staff?(flip?-1:1)*MathHelper.PiOver4:0),tex.Size()*pivot,(staff?31f:33f)/tex.Width,
            flip?SpriteEffects.FlipVertically:SpriteEffects.None);
        Vector2 focus=Projectile.Center;
        ArcanaLayers.Spell(Route,focus,a,Age,.25f+.6f*f,
            13+f*19,Mode>0,false);
        return false;
    }
}

public sealed class ArcanaBolt : ArcanaProjectile
{
    private int sourceNpc=-1;
    public override void SetStaticDefaults()
    {ProjectileID.Sets.TrailCacheLength[Type]=10;ProjectileID.Sets.TrailingMode[Type]=0;}
    public override void SetDefaults()
    {
        Projectile.width=14;Projectile.height=14;Projectile.timeLeft=78;Projectile.ignoreWater=true;
        Projectile.friendly=true;Projectile.DamageType=DamageClass.Magic;Projectile.penetrate=1;
        Projectile.usesLocalNPCImmunity=true;Projectile.localNPCHitCooldown=-1;
    }
    public override void OnSpawn(IEntitySource source)
    {
        Projectile.DamageType=Route==Rite.Dart?DamageClass.Summon:Mode>=4?DamageClass.Summon:DamageClass.Magic;
    }
    public override void AI()
    {
        Projectile.localAI[0]++;
        Projectile.rotation=Projectile.velocity.ToRotation();
        if(Projectile.ai[2]>0)
        {
            int i=(int)Projectile.ai[2]-1;
            if(i<Main.maxNPCs && ArcanaFx.Valid(Main.npc[i]))
            {
                float speed=Projectile.velocity.Length();
                Projectile.velocity=Vector2.Lerp(Projectile.velocity,(Main.npc[i].Center-Projectile.Center)
                    .SafeNormalize(Projectile.velocity)*speed,.085f);
            }
        }
        var c=ArcanaFx.Hue(Route);
        Lighting.AddLight(Projectile.Center,c.ToVector3()*.38f);
    }
    public override void OnHitNPC(NPC n,NPC.HitInfo hit,int damageDone)
    {
        sourceNpc=n.whoAmI;
        var s=n.GetGlobalNPC<ArcanaNPC>();
        if(Route==Rite.Curse)s.Curse=Math.Max(s.Curse,Mode==1?145:62);
        if(Route==Rite.Cold)s.AddCold(n,1);
        if(Route==Rite.Dart)
        {
            s.TagOwner=Projectile.owner;s.TagTime=150;n.netUpdate=true;
            if(LocalOwner)Owner.MinionAttackTargetNPC=n.whoAmI;
        }
        if(Route==Rite.Dart && Age%4==0 && !n.boss)
        {
            if(Age%8==0)n.AddBuff(BuffID.Slow,110);
            else n.AddBuff(BuffID.Poisoned,150);
        }
    }
    public override void OnKill(int timeLeft)
    {
        if(Route==Rite.Thread && Mode<4 && sourceNpc>=0 && LocalOwner)
        {
            NPC n=Main.npc[sourceNpc];
            if(!n.active||n.life<=0)
            {
                int count=0;Projectile oldest=null;
                foreach(var q in Main.ActiveProjectiles)
                {
                    if(q.owner!=Projectile.owner||q.ModProjectile is not ArcanaEffigy||q.ai[0]!=(int)Rite.Thread)continue;
                    count++;if(oldest==null||q.timeLeft<oldest.timeLeft)oldest=q;
                }
                Vector2 at=ArcanaFx.Ground(Projectile.Center);
                int id=ArcanaFx.Spawn(Owner,Projectile.GetSource_FromThis(),ModContent.ProjectileType<ArcanaEffigy>(),at,
                    Vector2.Zero,Dmg(Projectile.damage*.62f),1,(int)Rite.Thread,0,1500);
                if(id>=0&&count>=3)oldest?.Kill();
            }
        }
        ArcanaFx.Sound(Route switch{Rite.Cold=>"p_imp_iceprick_s",Rite.Thread=>Mode==5?"p_imp_ctlngvnl_d":"p_imp_ctlngvnl",
            Rite.Dart=>"p_imp_dartpistol_n",_=>"p_atk_charm2_n"},Projectile.Center,.48f);
        if(LocalOwner)ArcanaFx.Spawn(Owner,Projectile.GetSource_FromThis(),ModContent.ProjectileType<ArcanaPulse>(),
            Projectile.Center,Projectile.velocity.SafeNormalize(Vector2.UnitX),0,0,(int)Route,0,26);
    }
    public override bool PreDraw(ref Color lightColor)
    {
        for(int i=Projectile.oldPos.Length-1;i>=1;i--)
        {
            if(Projectile.oldPos[i]==Vector2.Zero)continue;
            Vector2 pos=Projectile.oldPos[i]+Projectile.Size*.5f;
            float f=1-i/(float)Projectile.oldPos.Length;
            ArcanaLayers.Trail(Route,pos,Projectile.rotation,f*.74f,Mode>0);
        }
        ArcanaLayers.Spell(Route,Projectile.Center,Projectile.rotation,Age,1,Route==Rite.Dart?18:24,Mode>0,false);
        return false;
    }
}

public sealed class ArcanaPulse : ArcanaProjectile
{
    public override void SetDefaults()
    {
        Projectile.width=Projectile.height=30;Projectile.tileCollide=false;Projectile.ignoreWater=true;
        Projectile.penetrate=-1;Projectile.friendly=true;Projectile.timeLeft=30;
        Projectile.usesLocalNPCImmunity=true;Projectile.localNPCHitCooldown=-1;
    }
    public override void OnSpawn(IEntitySource source)
    {
        Projectile.timeLeft=Math.Clamp((int)Projectile.ai[2],12,72);
        Projectile.DamageType=Route==Rite.Neural?DamageClass.Melee:Route==Rite.Dart?DamageClass.Summon:DamageClass.Magic;
    }
    public override bool ShouldUpdatePosition()=>false;
    public override void AI()=>Projectile.localAI[0]++;
    public override bool? CanDamage()=>Projectile.damage>0&&Age<8?null:false;
    public override bool? Colliding(Rectangle a,Rectangle b)
    {
        float range=Mode>=2?76:44;
        return Vector2.DistanceSquared(Projectile.Center,Vector2.Clamp(Projectile.Center,b.TopLeft(),b.BottomRight()))<=range*range;
    }
    public override void ModifyHitNPC(NPC n,ref NPC.HitModifiers m)
    {
        if(Route==Rite.Neural && Mode>=2 && n.GetGlobalNPC<ArcanaNPC>().NeuralWindow>0)
            m.Defense*=0f;
    }
    public override void OnHitNPC(NPC n,NPC.HitInfo hit,int damageDone)
    {
        if(Route==Rite.Cold&&Mode==1)n.GetGlobalNPC<ArcanaNPC>().AddCold(n,1);
    }
    public override bool PreDraw(ref Color lightColor)
    {
        float p=Math.Clamp(Age/(float)Math.Max(1,(int)Projectile.ai[2]),0,1);
        ArcanaLayers.Spell(Route,Projectile.Center,Projectile.velocity.ToRotation(),Age,
            (1-p)*(1-p),10+(Mode>=2?80:48)*MathF.Sqrt(p),Mode>0,true);
        return false;
    }
}

public sealed class ArcanaEffigy : ArcanaProjectile
{
    private int attackWait;
    private int blocking;
    public override void SetDefaults()
    {Projectile.width=34;Projectile.height=46;Projectile.tileCollide=false;Projectile.ignoreWater=true;Projectile.timeLeft=1500;}
    public override bool ShouldUpdatePosition()=>false;
    public override bool? CanDamage()=>false;
    public override void OnSpawn(IEntitySource source)=>Projectile.timeLeft=Math.Clamp((int)Projectile.ai[2],40,5400);
    public override void AI()
    {
        Projectile.localAI[0]++;
        if(!Owner.active||Owner.dead){Projectile.Kill();return;}
        if(Route==Rite.Curse)
        {
            if(Age==1)ArcanaFx.Sound("p_skill_cursedoll",Projectile.Center);
            if(Age%6==1)
                foreach(NPC n in Main.ActiveNPCs)
                    if(ArcanaFx.Valid(n)&&Vector2.DistanceSquared(n.Center,Projectile.Center)<=176*176)
                        n.GetGlobalNPC<ArcanaNPC>().Curse=24;
            return;
        }
        bool ranged=HasRitual(2), reinforced=HasRitual(1);
        if((int)Projectile.localAI[1]==1&&!ranged)
        {
            Projectile.Center=ArcanaFx.Ground(Owner.MountedCenter+new Vector2(36+Projectile.identity%3*28,0));
            if(LocalOwner)Projectile.netUpdate=true;
        }
        Projectile.localAI[1]=ranged?1:0;
        if(ArcanaFx.Server&&!ranged)
        {
            blocking=0;
            foreach(var n in Main.ActiveNPCs)
            {
                Vector2 delta=n.Center-Projectile.Center;
                if(!ArcanaFx.Valid(n)||n.boss||n.realLife>=0||n.knockBackResist<=0||
                    Math.Abs(delta.Y)>42||Math.Abs(delta.X)>38||n.velocity.X*delta.X>=0)continue;
                n.velocity.X*=.16f;blocking++;
                if(blocking>=(reinforced?3:1))break;
            }
        }
        if(attackWait>0)attackWait--;
        if(attackWait>0)return;
        NPC target=ArcanaFx.Find(Projectile.Center,ranged?510:50,true);
        if(target==null)return;
        attackWait=ranged?38:59;
        Vector2 axis=(target.Center-Projectile.Center).SafeNormalize(Vector2.UnitX);
        Projectile.spriteDirection=axis.X<0?-1:1;
        if(LocalOwner)
            ArcanaFx.Spawn(Owner,Projectile.GetSource_FromThis(),ModContent.ProjectileType<ArcanaBolt>(),
                Projectile.Center+axis*14,axis*(ranged?16:10),Dmg(Projectile.damage*(reinforced?1.30f:1)),1,
                (int)Rite.Thread,ranged?5:4,target.whoAmI+1);
        ArcanaFx.Sound("p_atk_ctlngvnl_d",Projectile.Center,.34f);
    }
    private bool HasRitual(int mode)
    {
        foreach(var q in Main.ActiveProjectiles)
            if(q.owner==Projectile.owner&&q.ModProjectile is ArcanaRitual&&q.ai[0]==(int)Rite.Thread&&q.ai[1]==mode)return true;
        return false;
    }
    public override bool PreDraw(ref Color lightColor)
    {
        bool curse=Route==Rite.Curse;
        float f=Math.Clamp(Age/13f,0,1)*Fade(Projectile.timeLeft,19),t=Main.GlobalTimeWrappedHourly;
        ArcanaLayers.Field(Route,Projectile.Center,curse?176:(!HasRitual(2)?50:76),t,f,HasRitual(2)?2:1);
        string asset=curse?"curseDoll"+(Age<10?"1":Projectile.timeLeft<13?"2":"0"):
            "puppet"+(attackWait>40?"1":Age<13?"2":"0");
        var flip=Projectile.spriteDirection<0?SpriteEffects.FlipHorizontally:SpriteEffects.None;
        ArcanaFx.Draw(asset,Projectile.Center+new Vector2(0,-7+MathF.Sin(t*3)*2),
            curse?new Vector2(40,46):new Vector2(56,58),Color.White*f,0,flip);
        if(!curse && Vector2.DistanceSquared(Projectile.Center,Owner.Center)<580*580)
        {
            Vector2 control=Vector2.Lerp(Projectile.Center,Owner.MountedCenter,.55f)-new Vector2(0,28);
            ArcanaFx.Line(Owner.MountedCenter,control,ArcanaFx.Hue(Route)*(.27f*f),1);
            ArcanaFx.Line(control,Projectile.Center,ArcanaFx.Hue(Route)*(.42f*f),1.25f);
        }
        return false;
    }
}

public sealed class ArcanaCut : ArcanaProjectile
{
    private int Length=>Math.Clamp(Mode,16,62);
    private float Angle=>Projectile.velocity.ToRotation()+MathHelper.Lerp(-1.4f,1.4f,
        MathHelper.SmoothStep(0,1,Math.Clamp(Age/(float)Length,0,1)))*Owner.direction*(Projectile.ai[2]>0?-1:1);
    public override void SetDefaults()
    {
        Projectile.width=Projectile.height=40;Projectile.friendly=true;Projectile.tileCollide=false;
        Projectile.timeLeft=70;Projectile.DamageType=DamageClass.Melee;Projectile.penetrate=-1;
        Projectile.usesLocalNPCImmunity=true;Projectile.localNPCHitCooldown=-1;
    }
    public override bool ShouldUpdatePosition()=>false;
    public override bool? CanDamage()=>Age>=Length*.31f && Age<=Length*.71f?null:false;
    public override void AI()
    {
        Projectile.localAI[0]++;
        if(!Owner.active||Owner.dead||Age>=Length||Owner.HeldItem.ModItem is not GracebNeuralAxe)
        {Projectile.Kill();return;}
        Projectile.Center=Owner.MountedCenter;
        Vector2 axis=Projectile.velocity.SafeNormalize(Vector2.UnitX);
        if(Math.Abs(axis.X)>.05f)Owner.ChangeDir(axis.X<0?-1:1);
        // The echo draws an arc only. It must not move the hand holding the real axe.
        if(Projectile.ai[2]<=0)
            Owner.SetCompositeArmFront(true,Player.CompositeArmStretchAmount.Full,Angle*Owner.gravDir-MathHelper.PiOver2);
        if(Age==Math.Max(1,(int)(Length*.32f)))ArcanaFx.Sound("p_atk_hylctrmx_n",Projectile.Center);
        if(LocalOwner && Projectile.ai[0]==1 && Age==(int)(Length*.60f))
            ArcanaFx.Spawn(Owner,Projectile.GetSource_FromThis(),Type,Projectile.Center,axis,
                Dmg(Projectile.damage*.67f),Projectile.knockBack,0,Math.Max(16,Length*.55f),1);
    }
    public override bool? Colliding(Rectangle a,Rectangle b)
    {
        float hit=0;
        return Collision.CheckAABBvLineCollision(b.TopLeft(),b.Size(),Projectile.Center,
            Projectile.Center+Angle.ToRotationVector2()*93,23,ref hit);
    }
    public override void OnHitNPC(NPC n,NPC.HitInfo hit,int damageDone)
    {
        var state=n.GetGlobalNPC<ArcanaNPC>();
        state.NeuralDecay=315;
        int mark=Projectile.ai[0]>0||Projectile.ai[2]>0?26:19;
        if(state.NeuralWindow==0)state.Neural=Math.Min(n.boss?100:80,state.Neural+mark);
        ArcanaFx.Sound("p_imp_hylctrmx_h",n.Center,.48f);
        if(LocalOwner)ArcanaFx.Spawn(Owner,Projectile.GetSource_FromThis(),ModContent.ProjectileType<ArcanaPulse>(),
            n.Center,Projectile.velocity,0,0,(int)Rite.Neural,0,22);
    }
    public override bool PreDraw(ref Color c)
    {
        float a=Angle,f=MathF.Sin(MathHelper.Pi*Math.Clamp(Age/(float)Length,0,1));
        
        var tex=TextureAssets.Item[Owner.HeldItem.type].Value;
        Vector2 hand=Owner.GetFrontHandPosition(Player.CompositeArmStretchAmount.Full,a*Owner.gravDir-MathHelper.PiOver2);
        bool flip=Owner.direction*Owner.gravDir<0;
        float sign=Owner.direction*(Projectile.ai[2]>0?-1:1);
        var hue=ArcanaFx.Hue(Rite.Neural);
        CombatLight.Arc(Projectile.Center,a,81,81,-sign*1.75f,sign*1.78f,18,hue,.61f*f);
        CombatLight.Arc(Projectile.Center,a,83,83,-sign*1.46f,sign*1.51f,4,Color.White,.83f*f);
        if(Projectile.ai[0]>0||Projectile.ai[2]>0)
            CombatLight.Arc(Projectile.Center,a,69,69,-sign*1.94f,sign*1.82f,4,hue,.94f*f);
        if(Projectile.ai[2]<=0)
            Main.EntitySpriteDraw(tex,hand-Main.screenPosition,null,Color.White,a,
                tex.Size()*new Vector2(.16f,flip?.48f:.52f),79f/tex.Width,flip?SpriteEffects.FlipVertically:SpriteEffects.None);
        return false;
    }
}

public sealed class ArcanaRitual : ArcanaProjectile
{
    private readonly List<int> chosen=new();
    private readonly HashSet<int> ruptures=new();
    private int Length=>Route==Rite.Cold&&Mode<3?45:Math.Clamp((int)Projectile.ai[2],15,5400);
    public override void SetDefaults()
    {Projectile.width=22;Projectile.height=22;Projectile.timeLeft=60;Projectile.tileCollide=false;Projectile.ignoreWater=true;}
    public override void OnSpawn(IEntitySource source)=>Projectile.timeLeft=Length;
    public override bool? CanDamage()=>false;
    public override bool ShouldUpdatePosition()=>false;
    public override void AI()
    {
        Projectile.localAI[0]++;
        if(!Owner.active||Owner.dead){Projectile.Kill();return;}
        if(Route is Rite.Neural or Rite.Thread)Projectile.Center=Owner.MountedCenter;
        if(Route==Rite.Thread && Age==1)ArcanaFx.Sound("p_atk_ctlngvnl_d",Projectile.Center,.58f);
        if(Route==Rite.Neural)
        {
            if(Age==9)
            {
                foreach(var n in Main.ActiveNPCs)
                    if(ArcanaFx.Valid(n)&&Vector2.DistanceSquared(n.Center,Projectile.Center)<=168*168 &&
                       Collision.CanHitLine(Projectile.Center,1,1,n.Center,1,1))chosen.Add(n.whoAmI);
                chosen.Sort((a,b)=>Vector2.DistanceSquared(Projectile.Center,Main.npc[a].Center)
                    .CompareTo(Vector2.DistanceSquared(Projectile.Center,Main.npc[b].Center)));
                if(chosen.Count>3)chosen.RemoveRange(3,chosen.Count-3);
                ArcanaFx.Sound("p_imp_hylctrmx_h",Projectile.Center,.77f);
            }
            if(Age is 10 or 17 or 24)
                foreach(int i in chosen)
                {
                    NPC n=Main.npc[i];
                    if(!ArcanaFx.Valid(n)||Vector2.DistanceSquared(n.Center,Projectile.Center)>196*196)continue;
                    var state=n.GetGlobalNPC<ArcanaNPC>();
                    int damage=Dmg(Projectile.damage*.72f);
                    if(Age==10&&state.Neural>= (n.boss?100:80))
                    {
                        state.Neural=0;state.NeuralWindow=141;ruptures.Add(i);
                        ArcanaFx.Sound("p_imp_hylctrmx_d",n.Center,.66f);
                    }
                    bool elemental=state.NeuralWindow>0;
                    if(elemental)damage+=Dmg(Projectile.damage*.14f);
                    if(LocalOwner)
                    {
                        ArcanaFx.Spawn(Owner,Projectile.GetSource_FromThis(),ModContent.ProjectileType<ArcanaFocusedHit>(),
                            n.Center,Vector2.Zero,damage,Projectile.knockBack,(int)Rite.Neural,i,elemental?1:0);
                        ArcanaFx.Spawn(Owner,Projectile.GetSource_FromThis(),ModContent.ProjectileType<ArcanaPulse>(),
                            n.Center,Vector2.UnitX*Owner.direction,0,0,(int)Rite.Neural,ruptures.Contains(i)?3:1,31);
                    }
                }
            return;
        }
        if(Route!=Rite.Cold)return;
        if(Age==12&&Mode<3)
        {
            ArcanaFx.Sound("p_imp_iceprick_s",Projectile.Center,.78f);
            foreach(var n in Main.ActiveNPCs)
            {
                if(!ArcanaFx.Valid(n)||Vector2.DistanceSquared(n.Center,Projectile.Center)>196*196)continue;
                n.GetGlobalNPC<ArcanaNPC>().AddCold(n,Mode==2?2:1);
                if(LocalOwner)
                {
                    Owner.ApplyDamageToNPC(n,Dmg(Projectile.damage*1.35f),0,Owner.direction,false,DamageClass.Magic,damageVariation:true);
                    ArcanaFx.Spawn(Owner,Projectile.GetSource_FromThis(),ModContent.ProjectileType<ArcanaPulse>(),n.Center,
                        Vector2.UnitY,0,0,(int)Rite.Cold,Mode,33);
                }
            }
        }
        if(Mode==3)
        {
            if(Age==1)ArcanaFx.Sound("p_atk_iceprick_s",Projectile.Center);
            if(Age%12==1)
                foreach(var n in Main.ActiveNPCs)
                    if(ArcanaFx.Valid(n)&&Vector2.DistanceSquared(n.Center,Projectile.Center)<=248*248 &&
                       n.GetGlobalNPC<ArcanaNPC>().Frozen>0)n.GetGlobalNPC<ArcanaNPC>().Frozen=Math.Max(14,n.GetGlobalNPC<ArcanaNPC>().Frozen);
            if(Projectile.timeLeft==2)
            {
                ArcanaFx.Sound("p_skill_iceprickend",Projectile.Center,.78f);
                foreach(var n in Main.ActiveNPCs)
                {
                    var s=n.GetGlobalNPC<ArcanaNPC>();
                    if(!ArcanaFx.Valid(n)||s.Frozen<=0||Vector2.DistanceSquared(n.Center,Projectile.Center)>248*248)continue;
                    s.Frozen=0;s.Chill=0;
                    if(LocalOwner)
                    {
                        Owner.ApplyDamageToNPC(n,Dmg(Projectile.damage*2.15f),0,Owner.direction,false,DamageClass.Magic,damageVariation:true);
                        ArcanaFx.Spawn(Owner,Projectile.GetSource_FromThis(),ModContent.ProjectileType<ArcanaPulse>(),n.Center,
                            Vector2.UnitY,0,0,(int)Rite.Cold,3,44);
                    }
                }
            }
        }
    }
    public override bool PreDraw(ref Color c)
    {
        float f=Math.Clamp(Age/12f,0,1)*Fade(Projectile.timeLeft,19),t=Main.GlobalTimeWrappedHourly;
        float size=Route==Rite.Thread?100:Route==Rite.Neural?152:Mode==3?248:196;
        ArcanaLayers.Field(Route,Projectile.Center,size,t,f,Mode);
        if(Route==Rite.Neural)
            for(int i=0;i<3;i++)
                if(Age>=9+i*7&&Age<20+i*7)
                {
                    float a=-.65f+i*.72f;
                    CombatLight.Arc(Projectile.Center,a,94,62,-1.1f,2.2f,10,ArcanaFx.Hue(Route),.86f*f);
                    CombatLight.Glint(Projectile.Center+a.ToRotationVector2()*94,a,42,ArcanaFx.Hue(Route),f);
                }
        return false;
    }
}

public sealed class ArcanaFocusedHit : ArcanaProjectile
{
    public override void SetDefaults()
    {
        Projectile.width=Projectile.height=26;Projectile.timeLeft=5;
        Projectile.DamageType=DamageClass.Melee;Projectile.friendly=true;Projectile.tileCollide=false;
        Projectile.penetrate=1;Projectile.usesLocalNPCImmunity=true;Projectile.localNPCHitCooldown=-1;
    }
    public override bool ShouldUpdatePosition()=>false;
    public override bool? CanHitNPC(NPC n)=>n.whoAmI==Mode&&ArcanaFx.Valid(n)?null:false;
    public override void AI()
    {
        if(Mode<0||Mode>=Main.maxNPCs||!ArcanaFx.Valid(Main.npc[Mode])){Projectile.Kill();return;}
        Projectile.Center=Main.npc[Mode].Center;
    }
    public override void ModifyHitNPC(NPC n,ref NPC.HitModifiers hit)
    {
        if(Projectile.ai[2]==1){hit.Defense*=0;hit.ArmorPenetration+=Math.Max(0,n.defense);}
    }
    public override bool PreDraw(ref Color c)=>false;
}

public sealed class ArcanaInjection : ArcanaProjectile
{
    private const int Travel=22, Needles=15, Interval=2;
    private const int End=Travel+(Needles-1)*Interval;
    private Vector2 start,finish;
    private bool resolved;
    private Projectile Summon()
    {
        int identity=~(int)Projectile.ai[0];
        foreach(var p in Main.ActiveProjectiles)
            if(p.owner==Projectile.owner&&p.identity==identity&&ArcanaFx.Pet(p))return p;
        return null;
    }
    private NPC TownNpc()
    {
        int n=(int)Projectile.ai[0];
        return n>=0&&n<Main.maxNPCs&&ArcanaFx.Injectable(Main.npc[n])?Main.npc[n]:null;
    }
    public override void SetDefaults()
    {Projectile.width=Projectile.height=16;Projectile.tileCollide=false;Projectile.ignoreWater=true;Projectile.timeLeft=68;}
    public override bool ShouldUpdatePosition()=>false;
    public override bool? CanDamage()=>false;
    public override void AI()
    {
        Projectile.localAI[0]++;
        if(Age==1)
        {
            start=Projectile.Center;
            ArcanaFx.Sound(Mode==1?"p_skill_fulminatingpotionX":"p_skill_fulminatingpotionY",start,.68f);
        }
        var q=Projectile.ai[0]<0?Summon():null;
        var n=Projectile.ai[0]>=0?TownNpc():null;
        if(!resolved && q==null && n==null){Projectile.Kill();return;}
        if(!resolved)finish=q?.Center??n.Center;
        float f=Math.Clamp(Age/(float)Travel,0,1);
        Projectile.Center=Vector2.Lerp(start,finish,f)+new Vector2(0,-MathF.Sin(MathHelper.Pi*f)*34);
        if(Age>=Travel&&Age<=End&&(Age-Travel)%Interval==0)
        {
            if((Age-Travel)%6==0)
                ArcanaFx.Sound(Mode==1?"p_atk_dartpistol_x":"p_atk_dartpistol_y",finish,.41f);
            if(n!=null&&ArcanaFx.Server)
            {
                NPC.HitInfo hit=new(){Damage=1,SourceDamage=1,Knockback=0,HitDirection=0};
                n.StrikeNPC(hit);
                if(Main.netMode==NetmodeID.Server)NetMessage.SendStrikeNPC(n,hit);
            }
        }
        if(Age!=End||resolved)return;
        resolved=true;
        int duration=Math.Clamp((int)Projectile.ai[2],90,5400);
        if(q!=null&&Mode==2)
        {
            q.GetGlobalProjectile<ArcanaSummon>().Adrenal=duration;q.netUpdate=true;
        }
        if(n!=null && n.active && n.life>0 && ArcanaFx.Server)
        {
            var state=n.GetGlobalNPC<ArcanaNPC>();state.DartTicks=duration;state.DartMode=Mode;n.netUpdate=true;
        }
    }
    public override bool PreDraw(ref Color c)
    {
        float f=Age<End?1:Fade(Projectile.timeLeft,16);
        Vector2 v=(finish-start).SafeNormalize(Vector2.UnitX);
        if(Age<End)
        {
            float cycle=Math.Clamp((Age%6)/6f,0,1);
            Vector2 stream=Age<Travel?Projectile.Center:Vector2.Lerp(start,finish,cycle);
            ArcanaFx.Line(stream-v*30,stream,ArcanaFx.Hue(Rite.Dart)*(.67f*f),3);
            ArcanaLayers.Injection(stream,v.ToRotation(),Age,f,Mode==2,false);
        }
        ArcanaLayers.Injection(Projectile.Center,v.ToRotation(),Age,f,Mode==2,Age>=Travel);
        return false;
    }
}
