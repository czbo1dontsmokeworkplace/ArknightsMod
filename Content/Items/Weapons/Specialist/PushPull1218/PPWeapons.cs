using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ArknightsMod.Content.Items.Material;
using ArknightsMod.Content.Items.Weapons;
using ArknightsMod.Content.Tiles.Infrastructure;
using ArknightsMod.Players;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Items.Weapons.Specialist.PushPull1218;

public abstract class PPWeapon : ExpansionWeaponBase
{
    internal abstract int Route { get; }
    internal abstract int Previous { get; }
    internal abstract int TierMaterial { get; }
    internal abstract int EnemyReach { get; }
    public override string Texture => $"ArknightsMod/Assets/Weapons1218/PushPull/{Name}";
    public override bool AltFunctionUse(Player p)=>true;
    public override void HoldItem(Player p)
    {
        base.HoldItem(p);
        if(Route!=2 || p.whoAmI!=Main.myPlayer || p.dead)return;
        WeaponPlayer skill=p.GetModPlayer<WeaponPlayer>();
        if(skill.Skill!=1||!Ready(p,skill))return;
        skill.DelStockCount();skill.SkillTimer=0;skill.SkillActive=true;
        PPArt.Audio("p_atk_watercannon_s",p.Center,SoundID.Item21);
        PPArt.Light(p.Center,2,.7f);
    }
    public override void SetDefaults()
    {
        Item.DamageType=DamageClass.MeleeNoSpeed;
        Item.width=Item.height=42; Item.knockBack=3.5f;Item.crit=4;
        Item.value=Item.sellPrice(gold: Route is 2 or 5?14:5);
        Item.rare=Route is 2 or 5?ItemRarityID.Red:ItemRarityID.Lime;
        Item.useStyle=ItemUseStyleID.Shoot;Item.useTime=Item.useAnimation=36;
        Item.noMelee=true;Item.noUseGraphic=true;Item.autoReuse=true;
        Item.shoot=ModContent.ProjectileType<PPPose>();Item.shootSpeed=1f;
    }
    public override bool CanUseItem(Player p)
    {
        if(p.ownedProjectileCounts[Item.shoot]>0)return false;
        WeaponPlayer skill=p.GetModPlayer<WeaponPlayer>();
        if(ArknightsKeybinds.SkillActivatePressed(p))
        {
            if(p.whoAmI==Main.myPlayer && Ready(p,skill) && !skill.CurrentSkill.AutoTrigger)
            {
                int index=skill.Skill;
                if(Route==5 && index==1)
                {
                    skill.DelStockCount();
                    skill.SkillTimer=0;
                    skill.SkillActive=true;
                    PPArt.Audio("p_atk_seasword_d",p.Center,SoundID.Item71);
                }
                else
                {
                    Vector2 target=PPCombat.AimPoint(p,EnemyReach+160);
                    // Invalid targets never consume an active in a wall.
                    if((Route==4 || Route==5&&index==2) && Vector2.DistanceSquared(PPCombat.Clear(p.MountedCenter,target),p.MountedCenter)<54*54)
                        return false;
                    skill.DelStockCount();
                    Spawn(p,p.GetSource_ItemUse(Item),3+index,target,p.GetWeaponDamage(Item),Item.knockBack);
                }
            }
            return false;
        }
        bool right=p.altFunctionUse==2;
        if(Route==2&&right)
        {
            if(p.whoAmI!=Main.myPlayer)return false;
            return PPDevice.Ground(p,PPCombat.AimPoint(p,410),out _);
        }
        Item.useTime=Item.useAnimation=Timings(Route,right?1:0).end;
        if(Route==5 && skill.Skill==1&&skill.SkillActive)Item.useTime=Item.useAnimation=54;
        if(Route==2 && skill.Skill==1 && (skill.SkillActive||Ready(p,skill)))Item.useTime=Item.useAnimation=49;
        return base.CanUseItem(p);
    }
    internal bool Ready(Player p, WeaponPlayer skill) =>
        skill.CurrentSkill?.Key.Item==Name && skill.StockCount>0 && !skill.SkillActive && !NecrosisPlayer.BlocksSkill(p);
    public override bool Shoot(Player p, EntitySource_ItemUse_WithAmmo source, Vector2 position,Vector2 velocity,int type,int damage,float knockback)
    {
        if(p.whoAmI!=Main.myPlayer)return false;
        int action=p.altFunctionUse==2?1:0;
        if(Route==2&&action==1)
        {
            PPDevice.Place(p,source,PPCombat.AimPoint(p,410),damage);
            return false;
        }
        var skill=p.GetModPlayer<WeaponPlayer>();
        bool same=skill.CurrentSkill?.Key.Item==Name;
        if (same && Route==2 && skill.Skill==1 && !skill.SkillActive && Ready(p,skill))
        {
            skill.DelStockCount();skill.SkillTimer=0;skill.SkillActive=true;
            PPArt.Audio("p_atk_watercannon_s",p.Center,SoundID.Item21);
        }
        if(same && Ready(p,skill) && skill.Skill==0 && (Route<3||action==1||Route==5))
        {
            skill.DelStockCount();
            action+=6;
        }
        else if (same && skill.Skill==1 && skill.SkillActive)
        {
            if(Route==2)action=8;
            if(Route==5)action=9;
        }
        Spawn(p,source,action,PPCombat.AimPoint(p,EnemyReach+160),damage,knockback);
        return false;
    }
    private void Spawn(Player p,IEntitySource source,int action,Vector2 target,int damage,float knockback)
    {
        Vector2 offset=target-p.MountedCenter;
        Vector2 dir=offset.SafeNormalize(new Vector2(p.direction,0));
        float distance=offset.Length();
        int i=Projectile.NewProjectile(source,p.MountedCenter,dir,Item.shoot,damage,knockback,p.whoAmI,Route,action,distance);
        if(Main.projectile.IndexInRange(i))Main.projectile[i].CritChance=p.GetWeaponCrit(Item);
    }
    internal static (int hit,int end) Timings(int route,int a)
    {
        // Source action events were normalized to Terraria's snappier attack cycle; their relative windup stays distinct.
        if(a==5)return route==2?(20,47):(22,51);
        if(a==4)return route switch {0=>(36,50),1=>(24,50),3=>(41,55),4=>(34,53),_=>(26,49)};
        if(a==8)return (12,49);
        if(a==9)return (21,54);
        if(a>=6)return route switch {0=>(16,37),1=>(15,41),2=>(17,41),3=>(19,46),4=>(20,48),_=>(18,46)};
        if(a==1)return route switch {0=>(20,45),1=>(17,42),3=>(18,44),4=>(18,45),_=>(19,46)};
        return route switch {0=>(13,30),1=>(13,34),2=>(17,36),3=>(15,32),4=>(13,34),_=>(17,36)};
    }
    public override void AddRecipes()
    {
        Recipe r=CreateRecipe().AddIngredient(Previous)
          .AddIngredient(TierMaterial,Route is 2 or 5?15:12).AddTile<FactoryTile>();
        r.Register();
    }
}
public sealed class FEaterGauntlets:PPWeapon
{
    public override void SetDefaults()
    {
        base.SetDefaults();
        Item.damage = 480;
    }
    internal override int Route=>0;
    internal override int EnemyReach=>450;
    internal override int Previous=>ModContent.ItemType<Shaw.ShawAxe>();
    internal override int TierMaterial=>ItemID.SoulofMight;
}
public sealed class EnforcerImpactGun:PPWeapon
{
    public override void SetDefaults()
    {
        base.SetDefaults();
        Item.damage = 451;
    }
    internal override int Route=>1;
    internal override int EnemyReach=>550;
    internal override int Previous=>ModContent.ItemType<FEaterGauntlets>();
    internal override int TierMaterial=>ItemID.ChlorophyteBar;
}
public sealed class WeedyNitrogenCannon:PPWeapon
{
    public override void SetDefaults()
    {
        base.SetDefaults();
        Item.damage = 622;
    }
    internal override int Route=>2;
    internal override int EnemyReach=>680;
    internal override int Previous=>ModContent.ItemType<EnforcerImpactGun>();
    internal override int TierMaterial=>ItemID.FragmentVortex;
}
public sealed class CliffheartClimbingChain:PPWeapon
{
    public override void SetDefaults()
    {
        base.SetDefaults();
        Item.damage = 272;
    }
    internal override int Route=>3;
    internal override int EnemyReach=>560;
    internal override int Previous=>ModContent.ItemType<Rope.RopeClaw>();
    internal override int TierMaterial=>ItemID.PalladiumBar;
}
public sealed class SnowsantCaptureNet:PPWeapon
{
    public override void SetDefaults()
    {
        base.SetDefaults();
        Item.damage = 319;
    }
    internal override int Route=>4;
    internal override int EnemyReach=>610;
    internal override int Previous=>ModContent.ItemType<CliffheartClimbingChain>();
    internal override int TierMaterial=>ItemID.ChlorophyteBar;
}
public sealed class GladiiaAbyssalLance:PPWeapon
{
    public override void SetDefaults()
    {
        base.SetDefaults();
        Item.damage = 1146;
    }
    internal override int Route=>5;
    internal override int EnemyReach=>720;
    internal override int Previous=>ModContent.ItemType<SnowsantCaptureNet>();
    internal override int TierMaterial=>ItemID.FragmentSolar;
}

internal static class PPCombat
{
    internal static Vector2 AimPoint(Player p,float range)
    {
        Vector2 delta=Main.MouseWorld-p.MountedCenter;
        if(!float.IsFinite(delta.X)||!float.IsFinite(delta.Y))delta=Vector2.UnitX*p.direction;
        return p.MountedCenter+delta.SafeNormalize(new Vector2(p.direction,0))*Math.Clamp(delta.Length(),8,range);
    }
    internal static Vector2 Clear(Vector2 start,Vector2 end)
    {
        Vector2 d=end-start; float len=d.Length();
        if (len<1)return start;
        Vector2 dir=d/len, prev=start;
        for(float t=Math.Min(5,len);t<=len;t=Math.Min(len,t+6))
        {
            Vector2 next=start+dir*t;
            if(Collision.SolidCollision(next-new Vector2(3),6,6)||!Collision.CanHitLine(prev,1,1,next,1,1))return prev;
            if(t==len)break;
            prev=next;
        }
        return end;
    }
    internal static bool Valid(NPC n)=>n.active&&!n.friendly&&!n.dontTakeDamage&&(n.CanBeChasedBy()||n.type==NPCID.TargetDummy);
    internal static bool Visible(Vector2 start,NPC n)=>Collision.CanHitLine(start,1,1,n.Center,2,2);
    internal static int Family(NPC n) => n.realLife>=0&&n.realLife<Main.maxNPCs&&Main.npc[n.realLife].active ? n.realLife : n.whoAmI;
    internal static bool Mobile(NPC n)=>Valid(n)&&!n.boss&&n.realLife<0&&n.knockBackResist>.025f;
    internal static List<NPC> Pick(Vector2 origin,Vector2 cursor,float reach,int limit,Vector2 facing=default,float cone=-1,bool preferBlocking=false)
    {
        var pool=new List<NPC>();
        foreach(NPC n in Main.ActiveNPCs)
        {
            if(!Valid(n)||Vector2.DistanceSquared(origin,n.Center)>reach*reach||!Visible(origin,n))continue;
            if(cone>-1 && Vector2.Dot((n.Center-origin).SafeNormalize(facing),facing)<cone) continue;
            pool.Add(n);
        }
        pool.Sort((a,b)=>
        {
            if(preferBlocking)
            {
                int p=(Vector2.DistanceSquared(origin,a.Center)>10000f).CompareTo(Vector2.DistanceSquared(origin,b.Center)>10000f);
                if(p!=0)return p;
            }
            int d=Vector2.DistanceSquared(cursor,a.Center).CompareTo(Vector2.DistanceSquared(cursor,b.Center));
            return d!=0?d:a.whoAmI.CompareTo(b.whoAmI);
        });
        var families=new HashSet<int>();
        pool.RemoveAll(n=>!families.Add(Family(n)));
        if(pool.Count>limit)pool.RemoveRange(limit,pool.Count-limit);
        return pool;
    }
    internal static List<NPC> Line(Vector2 start,Vector2 aim,float depth,float thickness,int cap)
    {
        Vector2 endpoint=Clear(start,start+aim*depth);
        float len=Vector2.Distance(start,endpoint);
        return Pick(start,endpoint,len+18,Main.maxNPCs,aim,.22f).Where(n=>
        {
            float along=Vector2.Dot(n.Center-start,aim);
            float cross=Math.Abs(Vector2.Dot(n.Center-start,new Vector2(-aim.Y,aim.X)));
            return along>-4 && along<len+7 && cross<=thickness+Math.Min(25,n.width*.30f);
        }).OrderBy(n=>Vector2.Dot(n.Center-start,aim)).ThenBy(n=>n.whoAmI).Take(cap).ToList();
    }
    internal static void Damage(Projectile src,NPC n,float scale,float push,Vector2 vector,
        int stun=0,int wall=0,int brushed=0,int slow=0,bool trueStrike=false,bool frost=false,bool arts=false,float slowRate=.70f)
    {
        if(src.owner!=Main.myPlayer||!Valid(n))return;
        int i=Projectile.NewProjectile(src.GetSource_FromThis(),n.Center,Vector2.Zero,
              ModContent.ProjectileType<PPDirectedHit>(),Math.Max(1,(int)MathF.Round(src.damage*scale)),0,src.owner,n.whoAmI);
        if(!Main.projectile.IndexInRange(i))return;
        var p=Main.projectile[i];
        p.CritChance=src.CritChance;
        if(arts)p.DamageType=DamageClass.Magic;
        if(trueStrike){p.ArmorPenetration=999;p.CritChance=0;}
        if(p.ModProjectile is PPDirectedHit hit)
        {
            hit.Force=push;hit.Direction=vector;hit.Stun=stun;hit.Wall=wall;hit.Brushed=brushed;
            hit.Slow=slow;hit.SlowRate=slowRate;hit.Frost=frost;hit.Born=Main.GameUpdateCount;
        }
        // These are one-shot targeted helper projectiles; keeping them alive would duplicate hits.
        p.Damage();
        p.Kill();
    }
    internal static Vector2 PullTo(Player p,NPC n)=>p.MountedCenter+(n.Center-p.MountedCenter).SafeNormalize(new Vector2(p.direction,0))*39f-n.Center;
}
public sealed class PPDirectedHit:ModProjectile
{
    internal float Force,SlowRate;
    internal Vector2 Direction;
    internal int Stun,Wall,Brushed,Slow;
    internal bool Frost;
    internal ulong Born;
    public override string Texture=>"Terraria/Images/Projectile_"+ProjectileID.Bullet;
    public override void SetDefaults()
    {
        Projectile.width=Projectile.height=2;Projectile.friendly=true;Projectile.tileCollide=false;Projectile.ignoreWater=true;
        Projectile.penetrate=-1;Projectile.timeLeft=2;Projectile.hide=true;
        Projectile.DamageType=DamageClass.MeleeNoSpeed;
        Projectile.usesLocalNPCImmunity=true;Projectile.localNPCHitCooldown=-1;
    }
    public override bool? CanHitNPC(NPC target) =>
        target.whoAmI==(int)Projectile.ai[0] && PPCombat.Valid(target) && Born==Main.GameUpdateCount ? null : false;
    public override bool? Colliding(Rectangle a,Rectangle b)=>true;
    public override bool PreDraw(ref Color lightColor)=>false;
    public override void OnHitNPC(NPC n,NPC.HitInfo hit,int dealt)
    {
        if(!PPCombat.Mobile(n))return;
        var g=n.GetGlobalNPC<PPDisplacement>();
        g.Stun=Math.Max(g.Stun,Stun);
        if(Slow>0)g.ApplySlow(Slow,SlowRate);
        if(Force<=0)return;
        float weight=MathHelper.Lerp(.25f,1f,Math.Clamp(n.knockBackResist,.02f,1f));
        if(n.width+n.height>120)weight*=.75f;
        g.Axis=Direction.SafeNormalize(Vector2.UnitX);
        g.Remaining=Math.Max(0,Math.Min(Force*weight,Direction.Length()>1.2f?Direction.Length():Force));
        g.Speed=9+Force*.045f;
        g.WallStun=Wall;g.BrushStun=Brushed;g.Contacted.Clear();
        if(Frost)
        {
            g.Frost=480;g.Debt=0;
            g.FrostLimit=Math.Max(1,(int)(Projectile.damage*.40f));
            g.FrostPaid=0;g.Owner=Projectile.owner;g.FrostLast=n.Center;
        }
    }
}
public sealed class PPDisplacement:GlobalNPC
{
    public override bool InstancePerEntity=>true;
        private static int sequence;
    internal int SpawnId;
    public override void OnSpawn(NPC npc,IEntitySource source)=>SpawnId=System.Threading.Interlocked.Increment(ref sequence);
    internal Vector2 Axis,FrostLast;
    internal float Remaining,Speed,Debt,SlowRate=1f;
    internal void ApplySlow(int duration,float rate)
    {
        SlowRate=Slow>0?Math.Min(SlowRate,Math.Clamp(rate,.2f,1f)):Math.Clamp(rate,.2f,1f);
        Slow=Math.Max(Slow,duration);
    }
    internal int Stun,Slow,WallStun,BrushStun,Frost,FrostLimit,FrostPaid,Owner;
    internal readonly HashSet<int> Contacted=new();
    public override bool PreAI(NPC n)
    {
        if(Stun>0){Stun--;if(PPCombat.Mobile(n)){n.velocity.X*=.75f;return false;}}
        return true;
    }
    public override void PostAI(NPC n)
    {
        if(!PPCombat.Mobile(n)){Remaining=0;return;}
        if(Slow>0){Slow--;n.velocity.X*=SlowRate;}
        if(Main.netMode==NetmodeID.MultiplayerClient)return;
        if(Frost>0)
        {
            Frost--;
            Vector2 natural=n.Center-FrostLast;
            float len=natural.Length();
            // Reject teleport/network corrections and require a plausible per-update movement.
            if(len>.35f&&len<=22f)Debt+=len;
        }
        if(Remaining<=.2f){PayFrost(n);return;}
        Vector2 step=Axis*Math.Min(Remaining,Speed);
        Vector2 moved=Collision.TileCollision(n.position,step,n.width,n.height,false,false);
        n.position+=moved;
        n.netUpdate=true;
        Remaining-=step.Length();
        if(WallStun>0 && Math.Abs(step.X-moved.X)>1.8f && Math.Abs(Axis.X)>.34f)
        {
            Stun=Math.Max(Stun,WallStun);
            Remaining=0;
            PPArt.Sparks(n.Center,Color.Goldenrod,12,3.2f);
            PPArt.Audio("p_imp_fgun_h",n.Center,SoundID.Tink);
        }
        if(BrushStun>0)
        {
            foreach(NPC other in Main.ActiveNPCs)
                if(other.whoAmI!=n.whoAmI&&other.Hitbox.Intersects(n.Hitbox)&&PPCombat.Mobile(other)&&Contacted.Add(other.whoAmI))
                {
                    var g=other.GetGlobalNPC<PPDisplacement>();
                    g.Stun=Math.Max(g.Stun,BrushStun);
                    PPArt.Sparks(other.Center,new Color(249,228,145),6,2.5f);
                }
        }
        if(Frost>0 && moved.LengthSquared()>.25f && Vector2.Dot(moved,Axis)>.5f)Debt+=moved.Length();
        PayFrost(n);
    }
    private void PayFrost(NPC n)
    {
        if(Frost<=0)return;
        FrostLast=n.Center;
        if(Debt>=22 && FrostPaid<FrostLimit && Main.player.IndexInRange(Owner)&&Main.player[Owner].active)
        {
            int damage=Math.Max(1,(int)MathF.Round(FrostLimit*.17f));
            damage=Math.Min(damage,FrostLimit-FrostPaid);FrostPaid+=damage;Debt-=22;
            n.StrikeNPC(new NPC.HitInfo{Damage=damage,HitDirection=Math.Sign(Axis.X),Knockback=0},true);
            PPArt.Sparks(n.Center,new Color(154,235,254),3,2.4f);
        }
    }
}
