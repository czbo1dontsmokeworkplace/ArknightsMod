using System;
using ArknightsMod.Players;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Items.Weapons.Sniper.Ranged1218;

public abstract class ReturningDisc1218:RangedRoute1218
{
    protected override int Interval=>38;
    internal int Index=>Route;
    public override bool CanUseItem(Player p)
        =>!ArknightsKeybinds.SkillActivatePressed(p)&&p.ownedProjectileCounts[ModContent.ProjectileType<DiscThrow1218>()]==0&&p.ownedProjectileCounts[ModContent.ProjectileType<OrbitDisc1218>()]<7;
    public override void HoldItem(Player p)
    {
        base.HoldItem(p);if(p.whoAmI!=Main.myPlayer)return;
        var w=p.GetModPlayer<WeaponPlayer>();
        if(w.CurrentSkill?.Key.Item!=Name||!ArknightsKeybinds.SkillActivatePressed(p))return;
        if(Route==7&&Active(p)==0){w.SkillActive=false;return;}
        if(w.Skill==0&&Route!=7)return; // Automatic enhanced next attack.
        if(!HasSkill(p,w.Skill))return;
        Activate(w,Route<7||w.Skill>0);
        RangedFx1218.Flash(p.GetSource_ItemUse(Item),p.whoAmI,p.MountedCenter,Route,3,0f);
        RangedFx1218.Sound(Route==5?"p_atk_rbbtbmrng_h":Route==6?"p_atk_wtlphrbgd_h":"p_atk_nghtmrdisrsn_d",p.Center,.55f);
    }
    public override bool Shoot(Player p,EntitySource_ItemUse_WithAmmo src,Vector2 pos,Vector2 vel,int type,int damage,float kb)
    {
        if(p.whoAmI!=Main.myPlayer)return false;
        int mode=Active(p)+1;
        if(Route!=7&&HasSkill(p,0)){Spend(p.GetModPlayer<WeaponPlayer>());mode=1;}
        Projectile.NewProjectile(src,p.MountedCenter,vel.SafeNormalize(Vector2.UnitX*p.direction),ModContent.ProjectileType<DiscThrow1218>(),
            damage,kb,p.whoAmI,Route,mode);
        return false;
    }
}
public sealed class CaperDisc:ReturningDisc1218
{
    protected override int Route=>5;
    protected override int Icon=>ItemID.CombatWrench;
    public override void SetDefaults()
    {
        base.SetDefaults();
        Item.damage = 52;
    }
    public override void AddRecipes()=>Recipe(ItemID.CombatWrench,ItemID.HellstoneBar,8);
}
public sealed class BrigidDisc:ReturningDisc1218
{
    protected override int Route=>6;
    protected override int Icon=>ItemID.FlyingKnife;
    public override void SetDefaults()
    {
        base.SetDefaults();
        Item.damage = 91;
    }
    protected override int Rarity=>ItemRarityID.Pink;
    public override void AddRecipes()=>Recipe(ItemID.FlyingKnife,ItemID.SoulofMight,8,TileID.MythrilAnvil);
}
public sealed class NarantuyaDisc:ReturningDisc1218
{
    protected override int Route=>7;
    protected override int Icon=>ItemID.PaladinsHammer;
    public override void SetDefaults()
    {
        base.SetDefaults();
        Item.damage = 135;
    }
    protected override int Rarity=>ItemRarityID.Yellow;
    public override void AddRecipes()=>Recipe(ItemID.PaladinsHammer,ItemID.ShroomiteBar,14,TileID.MythrilAnvil);
}
public sealed class DiscThrow1218:ModProjectile
{
    public override string Texture=>"Terraria/Images/Projectile_0";
    int route=>(int)Projectile.ai[0];int mode=>(int)Projectile.ai[1];int age;
    int Release=>route switch{5=>mode==2?13:20,6=>mode==2?12:15,_=>mode==1?14:mode==2?12:mode==3?15:20};
    public override void SetDefaults(){Projectile.width=Projectile.height=2;Projectile.tileCollide=false;Projectile.timeLeft=40;}
    public override bool? CanDamage()=>false;
    public override bool ShouldUpdatePosition()=>false;
    internal static string CastClip(int r,int m)=>r==5?(m==2?"p_atk_rbbtbmrng_h":m==1?"p_atk_rbbtbmrng_d":"p_atk_rbbtbmrng_n"):
        r==6?(m==2?"p_atk_wtlphrbgd_h":m==1?"p_atk_wtlphrbgd_d":"p_atk_wtlphrbgd_n"):
        m==3?"p_atk_nghtmrdisrsn_s":m==2?"p_atk_nghtmrdisrsn_h":m==1?"p_atk_nghtmrdisrsn_d":"p_atk_nghtmrdisrsn_n";
    public override void AI()
    {
        Player p=Main.player[Projectile.owner];
        if(!p.active||p.dead||p.HeldItem.ModItem is not ReturningDisc1218 w||w.Index!=route){Projectile.Kill();return;}
        Vector2 aim=Projectile.velocity.SafeNormalize(Vector2.UnitX*p.direction);Projectile.rotation=aim.ToRotation();
        Projectile.Center=p.MountedCenter+aim*25f;
        p.ChangeDir(aim.X<0?-1:1);
        float arm=ThrowAngle(p,age+1);
        p.SetCompositeArmFront(true,Player.CompositeArmStretchAmount.Full,arm*p.gravDir-MathHelper.PiOver2);
        if(++age==Release)
        {
            RangedFx1218.Sound(CastClip(route,mode),Projectile.Center,.67f);
            if(p.whoAmI==Main.myPlayer)
            {
                if(!(route!=7&&mode==1))RangedRoute1218.AwardAttackCharge(p);
                var src=Projectile.GetSource_FromThis();RangedFx1218.Flash(src,p.whoAmI,Projectile.Center,route,0,Projectile.rotation);
                int count=route==5&&mode==2?2:route==7&&mode==3?3:1;
                int group=-1;
                if(route==7&&mode==3)
                {
                    int idx=Projectile.NewProjectile(src,p.Center,Vector2.Zero,ModContent.ProjectileType<NarantCatch1218>(),Projectile.damage,0,p.whoAmI);
                    if(Main.projectile.IndexInRange(idx))group=Main.projectile[idx].identity;
                }
                float mult=route switch {5=>mode==2?1.6f:mode==1?2.3f:1f,6=>mode==2?1.5f:mode==1?1.3f:1f,
                    _=>mode==3?1.75f:mode==2?2.5f:mode==1?1.9f:1f};
                for(int i=0;i<count;i++)
                {
                    Vector2 direction=aim.RotatedBy((i-(count-1)*.5f)*(count==3?.19f:.20f));
                    Projectile.NewProjectile(src,Projectile.Center,direction*(route==7?15.4f:13.9f),ModContent.ProjectileType<OrbitDisc1218>(),
                        RangedFx1218.Dmg(Projectile.damage,mult),Projectile.knockBack,p.whoAmI,route,mode,group+1);
                }
            }
        }
        if(age>Release+10)Projectile.Kill();
    }
    private float ThrowAngle(Player p,int tick)
    {
        float t=MathHelper.SmoothStep(0,1,Math.Clamp(tick/(float)Release,0,1));
        float recover=MathF.Sin(Math.Clamp((tick-Release)/10f,0,1)*MathHelper.Pi);
        return Projectile.rotation+((1-t)*(route==5?1.34f:route==6?-.93f:1.16f)-.29f*recover)*p.direction*p.gravDir;
    }
    public override bool PreDraw(ref Color lc)
    {
        float t=Math.Clamp(age/(float)Release,0f,1f);
        float s=age>Release?1f-(age-Release)/10f:1f;
        if(age<Release)
        {
            Player owner=Main.player[Projectile.owner];
            float a=ThrowAngle(owner,age);
            Vector2 pivot=owner.GetFrontHandPosition(Player.CompositeArmStretchAmount.Full,a*owner.gravDir-MathHelper.PiOver2);
            RangedFx1218.DrawWeapon(route,pivot+a.ToRotationVector2()*7,route==5?new Vector2(25):new Vector2(34,17),a+t*.42f,Color.White);
        }
        // Follow the hand through release without drawing a full mask over the weapon.
        Player p=Main.player[Projectile.owner];
        float sign=p.direction*p.gravDir*(route==6?-1:1);
        float phase=MathHelper.SmoothStep(0,1,t);
        Color tint=RangedFx1218.Colors[route];
        CombatLight.Arc(p.MountedCenter,Projectile.rotation,24,23,sign*(1.25f-phase),-sign*phase,4,tint,.76f*s,10);
        if(mode>0)CombatLight.Arc(p.MountedCenter,Projectile.rotation,30,29,sign*(1.51f-phase),-sign*phase,3,tint,.68f*s,10);
        return false;
    }
}
public sealed class OrbitDisc1218:ModProjectile
{
    public override string Texture=>"Terraria/Images/Projectile_0";
    int R=>(int)Projectile.ai[0];int Mode=>(int)Projectile.ai[1];
    int Age,ReturnAt=-1,Bounces,LastHit=-1,Attached=-1,AttachEpoch,AttachAge,Through;
    bool Returning,Returned;
    private bool CanBounce=>(R==6||R==7)&&Mode==1;
    public override void SetStaticDefaults(){ProjectileID.Sets.TrailCacheLength[Type]=11;ProjectileID.Sets.TrailingMode[Type]=0;}
    public override void SetDefaults()
    {
        Projectile.width=Projectile.height=27;Projectile.timeLeft=235;Projectile.friendly=true;
        Projectile.DamageType=DamageClass.Ranged;Projectile.penetrate=-1;Projectile.tileCollide=true;Projectile.ignoreWater=true;
        Projectile.usesLocalNPCImmunity=true;Projectile.localNPCHitCooldown=13;
    }
    private void Return()
    {
        Returning=true;Projectile.tileCollide=false;Attached=-1;
    }
    public override bool OnTileCollide(Vector2 v)
    {
        if(!Returning){if(R==7&&Mode==2&&ReturnAt>=0){Projectile.tileCollide=false;Projectile.velocity=v;return false;}Return();}
        return false;
    }
    public override bool? CanDamage()
    {
        if(Attached<0)return null;
        if(AttachAge is 15 or 30 or 45 or 60)return null;
        return false;
    }
    public override bool? CanHitNPC(NPC n)
    {
        if(Attached>=0)return n.whoAmI==Attached&&AttachEpoch==RangedFx1218.Epoch(n)?null:false;
        if(!Returning&&R==7&&Mode==2&&ReturnAt>=0)return false;
        return null;
    }
    public override void ModifyHitNPC(NPC n,ref NPC.HitModifiers h)
    {
        if(R==7&&Mode==2&&Returning)h.SourceDamage*=.8f;
    }
    public override void OnHitNPC(NPC n,NPC.HitInfo hit,int damageDone)
    {
        if(!n.active&&Attached>=0){Return();return;}
        LastHit=n.whoAmI;
        string clip=R==5?Mode==1?"p_imp_rbbtbmrng_d":"p_imp_rbbtbmrng_h":
            R==6?Mode==2?"p_imp_wtlphrbgd_h":Mode==1?"p_imp_wtlphrbgd_d":"p_imp_wtlphrbgd_n":
            Mode==3?"p_imp_nghtmrdisrsn_s":Mode==2?"p_imp_nghtmrdisrsn_h":"p_imp_nghtmrdisrsn_d";
        RangedFx1218.Sound(clip,Projectile.Center,.58f);
        if(Projectile.owner==Main.myPlayer)RangedFx1218.Flash(Projectile.GetSource_FromThis(),Projectile.owner,Projectile.Center,R,Mode>=2?3:1,Projectile.rotation);
        if(Returning||Attached>=0)return;
        if(R==6&&Mode==2&&n.life>0)
        {
            Attached=n.whoAmI;AttachEpoch=RangedFx1218.Epoch(n);AttachAge=0;Projectile.velocity=Vector2.Zero;Projectile.tileCollide=false;
            n.GetGlobalNPC<RangedToken1218>().SluggishTime=60;
            return;
        }
        if(R==7&&Mode==2)
        {
            ReturnAt=Age+30;n.GetGlobalNPC<RangedToken1218>().SluggishTime=60;return;
        }
        if(CanBounce&&Bounces<3)
        {
            NPC best=null;float sq=230*230;
            foreach(NPC candidate in Main.ActiveNPCs)
            {
                if(candidate.whoAmI==n.whoAmI||!candidate.CanBeChasedBy()||Projectile.localNPCImmunity[candidate.whoAmI]>0)continue;
                float d=Vector2.DistanceSquared(candidate.Center,Projectile.Center);
                if(d<sq&&Collision.CanHitLine(Projectile.Center,2,2,candidate.Center,2,2)){sq=d;best=candidate;}
            }
            if(best!=null)
            {
                Bounces++;Through=best.whoAmI+1;
                Projectile.velocity=(best.Center-Projectile.Center).SafeNormalize(Projectile.velocity.SafeNormalize(Vector2.UnitX))*18.5f;
                return;
            }
        }
        if(CanBounce)Return();
    }
    public override void AI()
    {
        Player p=Main.player[Projectile.owner];
        if(!p.active||p.dead){Projectile.Kill();return;}
        Age++;
        if(Attached>=0)
        {
            NPC n=Main.npc[Attached];
            if(!n.active||RangedFx1218.Epoch(n)!=AttachEpoch||++AttachAge>60)Return();
            else Projectile.Center=n.Center+new Vector2(15,5).RotatedBy(AttachAge*.24f);
        }
        else if(Returning)
        {
            Vector2 d=p.MountedCenter-Projectile.Center;
            if(d.LengthSquared()<28*28){Returned=true;Projectile.Kill();return;}
            Projectile.velocity=Vector2.Lerp(Projectile.velocity,d.SafeNormalize(Vector2.UnitX)*(R==7?21f:19f),.26f);
        }
        else
        {
            if(Through>0&&Main.npc[Through-1].active&&CanBounce)
            {
                Vector2 target=Main.npc[Through-1].Center;
                Projectile.velocity=Vector2.Lerp(Projectile.velocity,(target-Projectile.Center).SafeNormalize(Vector2.UnitX)*18f,.16f);
            }
            int ttl=R==7&&Mode==1?24:CanBounce?42:R==7?36:32;
            if(ReturnAt>=0?Age>=ReturnAt:Age>=ttl+Bounces*8)Return();
        }
        Projectile.rotation+=(Returning?-.32f:.32f)*(R==7?1.24f:1f);
        Lighting.AddLight(Projectile.Center,RangedFx1218.Colors[R].ToVector3()*.33f);
    }
    public override void OnKill(int t)
    {
        if(!Returned||Projectile.owner!=Main.myPlayer)return;
        if(R==7&&Mode==3&&Projectile.ai[2]>0)
            foreach(var q in Main.ActiveProjectiles)
                if(q.owner==Projectile.owner&&q.identity==(int)Projectile.ai[2]-1&&q.ModProjectile is NarantCatch1218 group){group.Caught();break;}
        RangedFx1218.Flash(Projectile.GetSource_FromThis(),Projectile.owner,Projectile.Center,R,0,Projectile.rotation);
    }
    public override bool PreDraw(ref Color lc)
    {
        Vector2 center=Projectile.Center;
        Color tint=RangedFx1218.Colors[R];int step=R==5?2:1;
        for(int i=step;i<Projectile.oldPos.Length;i+=step)
        {
            Vector2 a=Projectile.oldPos[i-step],b=Projectile.oldPos[i];
            if(a==Vector2.Zero||b==Vector2.Zero)continue;
            float f=1-i/(float)Projectile.oldPos.Length;
            Vector2 mid=(a+b)*.5f+Projectile.Size*.5f;
            RangedFx1218.Draw(R,1,mid,new Vector2((a-b).Length()+13,4+9*f),(a-b).ToRotation(),RangedFx1218.Glow(tint,.52f*f));
        }
        float size=(R==7?41:35)+(Mode>0?4:0);float angle=Projectile.rotation;
        RangedFx1218.Draw(R,0,center,new Vector2(size,size*.78f),angle,RangedFx1218.Glow(tint,.55f));
        RangedFx1218.DrawWeapon(R,center,new Vector2(size,R==5?size:R==6?size*.52f:size*.56f),angle,Color.White);
        float spin=angle*(Returning?-1:1);
        float r=size*.52f;
        int blades=R==5?2:R==6?1:3;
        for(int i=0;i<blades;i++)
        {
            float arc=spin+i*MathHelper.TwoPi/blades;
            CombatLight.Arc(center,arc,r,r*(R==6?.61f:1f),-1.8f,2.22f,Mode>0?5:3,tint,.84f,10);
            CombatLight.Spot(center+arc.ToRotationVector2()*r,6,10,arc,Color.White,.73f);
        }
        if(Returning)CombatLight.Arc(center,spin,r+4,r+4,1,3,2,Color.White,.64f);

        if(R!=5||Mode>0)RangedFx1218.Draw(R,3,center,new Vector2(size*.71f),angle+.5f,RangedFx1218.Glow(Color.White,.36f));
        if(Attached>=0)RangedFx1218.Draw(6,4,center,new Vector2(size+24),angle,RangedFx1218.Glow(tint,.64f));
        return false;
    }
}
public sealed class NarantCatch1218:ModProjectile
{
    public override string Texture=>"Terraria/Images/Projectile_0";
    int Count;
    public override void SetDefaults(){Projectile.width=Projectile.height=2;Projectile.tileCollide=false;Projectile.timeLeft=250;Projectile.hide=true;}
    public override bool? CanDamage()=>false;
    public override bool ShouldUpdatePosition()=>false;
    internal void Caught()
    {
        if(++Count!=3||Projectile.owner!=Main.myPlayer)return;
        Player p=Main.player[Projectile.owner];if(!p.active||p.dead)return;
        var src=Projectile.GetSource_FromThis();Vector2 at=p.MountedCenter;
        RangedFx1218.Sound("p_atk_slyrnghtmrdisrsn_s",at,.79f);
        RangedFx1218.Flash(src,p.whoAmI,at,7,3,0f);
        int a=-1,b=-1;
        for(int i=0;i<3;i++)
        {
            NPC best=null;float sq=272*272;
            foreach(NPC n in Main.ActiveNPCs)
            {
                if(n.whoAmI==a||n.whoAmI==b||!n.CanBeChasedBy())continue;
                float d=Vector2.DistanceSquared(at,n.Center);if(d<sq){sq=d;best=n;}
            }
            if(best==null)break;
            if(i==0)a=best.whoAmI;else if(i==1)b=best.whoAmI;
            Projectile.NewProjectile(src,best.Center,Vector2.Zero,ModContent.ProjectileType<NarantSunCut1218>(),
                RangedFx1218.Dmg(Projectile.damage,1.6f),0,p.whoAmI,best.whoAmI+1);
        }
        Projectile.Kill();
    }
}
public sealed class NarantSunCut1218:ModProjectile
{
    public override string Texture=>"Terraria/Images/Projectile_0";
    int stamp;
    public override void SetDefaults(){Projectile.width=Projectile.height=52;Projectile.friendly=true;Projectile.tileCollide=false;Projectile.DamageType=DamageClass.Ranged;Projectile.penetrate=1;Projectile.timeLeft=5;Projectile.hide=true;}
    public override void OnSpawn(IEntitySource src){int t=(int)Projectile.ai[0]-1;if(Main.npc.IndexInRange(t))stamp=RangedFx1218.Epoch(Main.npc[t]);}
    public override bool? CanHitNPC(NPC n)=>n.whoAmI==(int)Projectile.ai[0]-1&&stamp==RangedFx1218.Epoch(n)?null:false;
    public override void OnHitNPC(NPC n,NPC.HitInfo hit,int d)
    {
        n.GetGlobalNPC<RangedToken1218>().SluggishTime=60;
        RangedFx1218.Sound("p_imp_nghtmrdisrsn_s",Projectile.Center,.61f);
        if(Projectile.owner==Main.myPlayer)RangedFx1218.Flash(Projectile.GetSource_FromThis(),Projectile.owner,Projectile.Center,7,3,0);
    }
}

