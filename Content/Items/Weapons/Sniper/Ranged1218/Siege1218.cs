using System;
using System.Collections.Generic;
using ArknightsMod.Players;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Items.Weapons.Sniper.Ranged1218;

public sealed class SiegeState1218:ModPlayer
{
    internal int Marker=-1, MarkerEpoch, Rounds;
    public override void UpdateDead(){Marker=-1;Rounds=0;}
}
public sealed class ToddifonsBallista:RangedRoute1218
{
    protected override int Route=>0;
    protected override int Icon=>ItemID.HallowedRepeater;
    public override void SetDefaults()
    {
        base.SetDefaults();
        Item.damage = 440;
    }
    protected override int Interval=>82;
    protected override int Rarity=>ItemRarityID.Pink;
    public override void AddRecipes()=>Recipe(ItemID.HallowedRepeater,ItemID.SoulofMight,12,TileID.MythrilAnvil);
    public override bool AltFunctionUse(Player player)=>true;
    public override bool CanUseItem(Player p)
    {
        if(ArknightsKeybinds.SkillActivatePressed(p))return false;
        Item.useAnimation=Item.useTime=p.altFunctionUse==2?14:Active(p)==1?92:82;
        return p.altFunctionUse==2||p.ownedProjectileCounts[ModContent.ProjectileType<SiegeDraw1218>()]==0;
    }
    private static NPC Select(Player p)
        =>RangedFx1218.Find(Main.MouseWorld,280f,true,origin:p.MountedCenter)??RangedFx1218.Find(Main.MouseWorld,750f,true,origin:p.MountedCenter);
    public override void HoldItem(Player p)
    {
        base.HoldItem(p); if(p.whoAmI!=Main.myPlayer)return;
        var w=p.GetModPlayer<WeaponPlayer>();var st=p.GetModPlayer<SiegeState1218>();
        if(w.CurrentSkill?.Key.Item!=Name)return;
        if(Active(p)==0 && st.Marker>=0 && Main.npc.IndexInRange(st.Marker))
        {
            NPC n=Main.npc[st.Marker];
            if(n.active&&RangedFx1218.Epoch(n)==st.MarkerEpoch)n.GetGlobalNPC<RangedToken1218>().MarkTime=2;
        }
        if(!ArknightsKeybinds.SkillActivatePressed(p))return;
        if(Active(p)==1){w.SkillActive=false;st.Rounds=0;return;}
        if(!HasSkill(p,w.Skill))return;
        if(w.Skill==0)
        {
            NPC n=Select(p);if(n==null)return;
            st.Marker=n.whoAmI;st.MarkerEpoch=RangedFx1218.Epoch(n);Activate(w,true);
            RangedFx1218.Flash(p.GetSource_ItemUse(Item),p.whoAmI,n.Center,0,3,0f);
        }
        else {Activate(w,false);st.Rounds=10; RangedFx1218.Flash(p.GetSource_ItemUse(Item),p.whoAmI,p.Center,0,3,0f);}
        RangedFx1218.Sound("p_atk_bigbow_s_cast",p.Center,.40f);
    }
    public override bool Shoot(Player p,EntitySource_ItemUse_WithAmmo src,Vector2 pos,Vector2 vel,int type,int damage,float kb)
    {
        if(p.whoAmI!=Main.myPlayer)return false;
        var st=p.GetModPlayer<SiegeState1218>();int skill=Active(p);
        if(p.altFunctionUse==2)
        {
            NPC n=Select(p);if(n!=null){st.Marker=n.whoAmI;st.MarkerEpoch=RangedFx1218.Epoch(n);
            RangedFx1218.Flash(src,p.whoAmI,n.Center,0,1,0f);}
            return false;
        }
        Vector2 aim=vel.SafeNormalize(Vector2.UnitX*p.direction);int target=-1;
        if(st.Marker>=0 && Main.npc.IndexInRange(st.Marker))
        {
            NPC n=Main.npc[st.Marker];
            if(n.active&&RangedFx1218.Epoch(n)==st.MarkerEpoch&&Vector2.DistanceSquared(n.Center,p.Center)<900f*900f)
                target=n.whoAmI;
        }
        int mode=skill+1;
        SiegeDraw1218.Start(src,p,0,mode,skill==0?RangedFx1218.Dmg(damage,1.8f):skill==1?RangedFx1218.Dmg(damage,2.4f):damage,kb,aim,target);
        return false;
    }
}
public sealed class RosaHarpoon:RangedRoute1218
{
    protected override int Route=>1;
    protected override int Icon=>ItemID.ChlorophyteShotbow;
    public override void SetDefaults()
    {
        base.SetDefaults();
        Item.damage = 1419;
    }
    protected override int Interval=>80;
    protected override int Rarity=>ItemRarityID.Yellow;
    public override void AddRecipes()=>Recipe(ItemID.ChlorophyteShotbow,ItemID.ShroomiteBar,12,TileID.MythrilAnvil);
    public override bool AltFunctionUse(Player player)=>true;
    public override bool CanUseItem(Player p)
    {
        if(ArknightsKeybinds.SkillActivatePressed(p)||Active(p)==2)return false;
        Item.useTime=Item.useAnimation=p.altFunctionUse==2?26:80;
        return p.ownedProjectileCounts[ModContent.ProjectileType<SiegeDraw1218>()]==0;
    }
    public override void HoldItem(Player p)
    {
        base.HoldItem(p);if(p.whoAmI!=Main.myPlayer||!ArknightsKeybinds.SkillActivatePressed(p))return;
        var w=p.GetModPlayer<WeaponPlayer>();
        if(!HasSkill(p,w.Skill))return;
        if(w.Skill<2){Activate(w,true);RangedFx1218.Flash(p.GetSource_ItemUse(Item),p.whoAmI,p.Center,1,3,0);}
        else
        {
            var targets=new List<int>(4);Vector2 cursor=Main.MouseWorld;
            for(int i=0;i<4;i++)
            {
                NPC best=null;float last=float.MaxValue;int bestWeight=-1;
                foreach(NPC n in Main.ActiveNPCs)
                {
                    if(!n.CanBeChasedBy()||targets.Contains(n.whoAmI)||Vector2.DistanceSquared(p.MountedCenter,n.Center)>940*940
                        ||!Collision.CanHitLine(p.MountedCenter,1,1,n.Center,1,1))continue;
                    float score=Vector2.DistanceSquared(cursor,n.Center);int weight=RangedFx1218.WeightClass(n);
                    if(weight>bestWeight||(weight==bestWeight&&score<last)){last=score;best=n;bestWeight=weight;}
                }
                if(best==null)break;targets.Add(best.whoAmI);
            }
            if(targets.Count==0)return;
            Activate(w,true);int duration=Math.Clamp((int)MathF.Ceiling(480*WeaponPlayer.ActiveDurationMultiplier),8,480);var src=p.GetSource_ItemUse(Item);
            RangedFx1218.Sound("p_skill_bound3_hit_first",p.Center);
            foreach(int t in targets)Projectile.NewProjectile(src,Main.npc[t].Center,Vector2.Zero,ModContent.ProjectileType<RosaBind1218>(),
                RangedFx1218.Dmg(p.GetWeaponDamage(Item),1.25f),0,p.whoAmI,t+1,duration);
        }
    }
    public override bool Shoot(Player p,EntitySource_ItemUse_WithAmmo src,Vector2 pos,Vector2 vel,int type,int damage,float kb)
    {
        if(p.whoAmI!=Main.myPlayer)return false;
        int skill=Active(p);bool shortMode=p.altFunctionUse==2;
        Vector2 aim=vel.SafeNormalize(Vector2.UnitX*p.direction);
        int dmg=RangedFx1218.Dmg(damage,(shortMode?.66f:1f)*(skill==0?2f:skill==1?1.9f:1));
        int main=RangedFx1218.Find(Main.MouseWorld,shortMode?145f:270f,true,origin:p.MountedCenter)?.whoAmI??-1;
        SiegeDraw1218.Start(src,p,1,shortMode?(skill==1?4:3):skill==1?2:0,dmg,kb,aim,main);
        return false;
    }
}
public sealed class SiegeDraw1218:ModProjectile
{
    public override string Texture=>"Terraria/Images/Projectile_0";
    private int Route=>(int)Projectile.ai[0];private int Mode=>(int)Projectile.ai[1];private int Age=>(int)Projectile.localAI[0];
    private int targetEpoch;
    internal static void Start(IEntitySource src,Player p,int route,int mode,int damage,float kb,Vector2 aim,int target)
        =>Projectile.NewProjectile(src,p.MountedCenter,aim,ModContent.ProjectileType<SiegeDraw1218>(),damage,kb,p.whoAmI,route,mode,target+1);
    public override void SetDefaults(){Projectile.width=Projectile.height=2;Projectile.timeLeft=68;Projectile.tileCollide=false;}
    public override void OnSpawn(IEntitySource src)
    {
        int t=(int)Projectile.ai[2]-1;
        if(Main.npc.IndexInRange(t)&&Main.npc[t].active)targetEpoch=RangedFx1218.Epoch(Main.npc[t]);
        if(Route==0)RangedFx1218.Sound(Mode==2?"p_atk_bigbow_s_cast":Mode==1?"p_atk_bigbow_h":"p_atk_bigbow_n",Projectile.Center);
    }
    public override bool? CanDamage()=>false;
    public override bool ShouldUpdatePosition()=>false;
    public override void AI()
    {
        Player p=Main.player[Projectile.owner];if(!p.active||p.dead||(Route==0?p.HeldItem.ModItem is not ToddifonsBallista:p.HeldItem.ModItem is not RosaHarpoon)){Projectile.Kill();return;}
        Projectile.localAI[0]++;
        Vector2 heading=Projectile.velocity.SafeNormalize(Vector2.UnitX*p.direction);
        int t=(int)Projectile.ai[2]-1;
        if(Main.npc.IndexInRange(t)&&Main.npc[t].active&&RangedFx1218.Epoch(Main.npc[t])==targetEpoch
            &&Collision.CanHitLine(p.MountedCenter,1,1,Main.npc[t].Center,1,1))heading=(Main.npc[t].Center-p.MountedCenter).SafeNormalize(heading);
        Projectile.rotation=heading.ToRotation();Projectile.Center=RangedFx1218.Bore(p,heading,Route);
        p.ChangeDir(heading.X>=0?1:-1);p.itemRotation=(heading*p.direction).ToRotation();
        p.SetCompositeArmBack(true,Player.CompositeArmStretchAmount.ThreeQuarters,Projectile.rotation*p.gravDir-MathHelper.PiOver2+.14f*p.direction);
        int release=Route==0?(Mode==2?54:46):Mode>=3?7:16; // compressed Terraria cycles preserve each Spine event's phase.
        var (lift,kick)=Pose(release);
        RangedFx1218.Brace(p,Projectile.rotation-lift*p.direction*p.gravDir,5*kick);
        if(Route==1&&Mode<3&&Age==release+12)RangedFx1218.Sound("p_atk_bound_n_cast",Projectile.Center,.46f);
        if(Age==release)
        {
            if(Route==0&&Mode==2)RangedFx1218.Sound("p_atk_bigbow_s",Projectile.Center);
            if(Route==1)RangedFx1218.Sound(Mode>=2?"p_atk_bound_h":"p_atk_bound_n",Projectile.Center);
            if(Projectile.owner==Main.myPlayer)
            {
                if(Route==0&&Mode==2)
                {
                    var playerState=p.GetModPlayer<SiegeState1218>();
                    var skillState=p.GetModPlayer<WeaponPlayer>();
                    if(p.HeldItem.ModItem is not ToddifonsBallista toddi || toddi.Active(p)!=1 || playerState.Rounds<=0){Projectile.Kill();return;}
                    if(--playerState.Rounds==0)skillState.SkillActive=false;
                }
                var src=Projectile.GetSource_FromThis(); RangedFx1218.Flash(src,Projectile.owner,Projectile.Center,Route,0,Projectile.rotation);
                bool split=Route==1&&(Mode==2||Mode==4);
                bool validPrimary=Main.npc.IndexInRange(t)&&Main.npc[t].active&&RangedFx1218.Epoch(Main.npc[t])==targetEpoch;
                SiegeShot1218.Send(src,Projectile.owner,Projectile.Center,heading,Route,Mode,Projectile.damage,Projectile.knockBack,
                    split&&validPrimary?t:-1);
                if(Route==1&&(Mode==2||Mode==4))
                {
                    Vector2 at=p.MountedCenter+heading*(Mode==4?200f:420f);
                    NPC second=RangedFx1218.Find(at,Mode==4?225f:430f,true,t,origin:p.MountedCenter);
                    if(second!=null)SiegeShot1218.Send(src,Projectile.owner,Projectile.Center,(second.Center-Projectile.Center).SafeNormalize(heading),1,Mode,Projectile.damage,Projectile.knockBack,second.whoAmI);
                }
            }
        }
        if(Age>=release+14)Projectile.Kill();
    }
    private (float lift,float kick) Pose(int release)
    {
        float wind=Math.Max(0,1-Age/(float)release);
        float snap=Age<=release?0:Math.Clamp(1-(Age-release-1)/14f,0,1);
        return (.18f*snap*snap+.24f*wind*wind,snap*snap);
    }
    public override bool PreDraw(ref Color lightColor)
    {
        int release=Route==0?(Mode==2?54:46):Mode>=3?7:16; float f=Math.Clamp(Age/(float)release,0f,1f);
        Vector2 p=Projectile.Center,axis=Projectile.rotation.ToRotationVector2();
        Color c=RangedFx1218.Colors[Route];float snap=Age<=release?1f:Math.Clamp(1-(Age-release)/14f,0,1);
        var (lift,kick)=Pose(release);
        RangedFx1218.Held(Main.player[Projectile.owner],Route,axis,lift,5*kick,Age>=release?0:f);
        if(Age<release)
        {
            var side=new Vector2(-axis.Y,axis.X);
            for(int i=-1;i<=1;i+=2)
                CombatLight.Beam(p-axis*14+side*i*10,p-axis*(15+f*19),2,c,.64f*f);
            CombatLight.Glint(p-axis*3,Projectile.rotation,19*f,c,f*.8f);
        }
        RangedFx1218.Draw(Route,6,p-axis*8,new Vector2(14+39*f,16+24*f),Projectile.rotation,
            RangedFx1218.Glow(c,snap*(.22f+.65f*f)));
        RangedFx1218.Draw(Route,2,p+axis*(f*11),new Vector2(13+11*f),Projectile.rotation-f,RangedFx1218.Glow(Color.White,.6f*f*snap));
        if(Mode==2)RangedFx1218.Tether(Route,5,p-axis*20,p+axis*17,4+5*f,RangedFx1218.Glow(c,f*snap*.68f));
        return false;
    }
}
public sealed class SiegeShot1218:ModProjectile
{
    public override string Texture=>"Terraria/Images/Projectile_0";
    int Route=>(int)Projectile.ai[0];int Mode=>(int)Projectile.ai[1];
    private int Reserved=>(int)Projectile.ai[2]-1;
    private int reservedEpoch;
    internal static void Send(IEntitySource src,int owner,Vector2 p,Vector2 axis,int route,int mode,int damage,float kb,int reserved=-1)
        =>Projectile.NewProjectile(src,p,axis*(route==0?21f:mode>=3?26:25),ModContent.ProjectileType<SiegeShot1218>(),damage,kb,owner,route,mode,reserved+1);
    public override void SetDefaults(){Projectile.width=22;Projectile.height=12;Projectile.timeLeft=90;Projectile.friendly=true;Projectile.DamageType=DamageClass.Ranged;Projectile.penetrate=1;Projectile.usesLocalNPCImmunity=true;Projectile.localNPCHitCooldown=-1;}
    public override void OnSpawn(IEntitySource source)
    {
        if(Route==1&&Mode>=3)Projectile.timeLeft=16;
        if(Main.npc.IndexInRange(Reserved)&&Main.npc[Reserved].active)reservedEpoch=RangedFx1218.Epoch(Main.npc[Reserved]);
    }
    public override bool? CanHitNPC(NPC n)
        =>Reserved<0 || n.whoAmI==Reserved&&RangedFx1218.Epoch(n)==reservedEpoch ? null : false;
    public override void AI(){Projectile.rotation=Projectile.velocity.ToRotation();if(Route==0)Projectile.velocity.Y+=.036f;Lighting.AddLight(Projectile.Center,RangedFx1218.Colors[Route].ToVector3()*.35f);}
    public override void ModifyHitNPC(NPC target,ref NPC.HitModifiers modifiers)
    {
        if(Route==1&&(target.boss||target.knockBackResist<=.3f))modifiers.DefenseEffectiveness*=.50f;
    }
    public override void OnHitNPC(NPC n,NPC.HitInfo hit,int damageDone)
    {
        RangedFx1218.Sound(Route==0?Mode==2?"p_imp_bigbow_s":Mode==1?"p_imp_bigbow_h":"p_imp_bigbow_n":"p_imp_bound_n",Projectile.Center);
        if(Route==1&&Mode>=3)n.GetGlobalNPC<RangedToken1218>().SluggishTime=40;
        if(Projectile.owner!=Main.myPlayer)return;
        var src=Projectile.GetSource_FromThis();
        RangedFx1218.Flash(src,Projectile.owner,Projectile.Center,Route,1,Projectile.rotation);
        if(Route==0&&Mode==2)Projectile.NewProjectile(src,n.Center,Vector2.Zero,ModContent.ProjectileType<ToddiFuse1218>(),
            RangedFx1218.Dmg(Projectile.damage,1f/3f),Projectile.knockBack*.4f,Projectile.owner,n.whoAmI+1);
    }
    public override bool OnTileCollide(Vector2 v)
    {
        if(Projectile.owner==Main.myPlayer)
        {
            var src=Projectile.GetSource_FromThis();RangedFx1218.Flash(src,Projectile.owner,Projectile.Center,Route,1,Projectile.rotation);
            if(Route==0&&Mode==2)Projectile.NewProjectile(src,Projectile.Center,Vector2.Zero,ModContent.ProjectileType<ToddiFuse1218>(),
                RangedFx1218.Dmg(Projectile.damage,1f/3f),Projectile.knockBack*.4f,Projectile.owner,0);
        }
        return true;
    }
    public override bool PreDraw(ref Color lightColor)
    {
        Vector2 axis=Projectile.velocity.SafeNormalize(Vector2.UnitX),p=Projectile.Center;float len=Route==0?122:101;Color c=RangedFx1218.Colors[Route];
        len=Math.Min(len,(91-Projectile.timeLeft)*Projectile.velocity.Length());
        CombatLight.Beam(p-axis*len,p,Mode==2?12:8,c,.44f);
        CombatLight.Beam(p-axis*len*.68f,p,2.2f,Color.White,.73f);
        RangedFx1218.Tether(Route,1,p-axis*len,p,Mode==2?17:11,RangedFx1218.Glow(c,.39f));
        RangedFx1218.Tether(Route,5,p-axis*(len*.62f),p+axis*16f,Mode==2?13:7,RangedFx1218.Glow(Color.Lerp(c,Color.White,.60f),.70f));
        RangedFx1218.Draw(Route,0,p,new Vector2(Route==0?51:32,Route==0?25:18),Projectile.rotation,Color.White);
        return false;
    }
}
public sealed class ToddiFuse1218:ModProjectile
{
    public override string Texture=>"Terraria/Images/Projectile_0";
    private int stamp;
    public override void SetDefaults(){Projectile.width=Projectile.height=8;Projectile.timeLeft=96;Projectile.tileCollide=false;Projectile.friendly=true;Projectile.DamageType=DamageClass.Ranged;Projectile.penetrate=-1;Projectile.usesLocalNPCImmunity=true;Projectile.localNPCHitCooldown=-1;}
    public override bool? CanDamage()=>Projectile.timeLeft<=6?null:false;
    public override bool ShouldUpdatePosition()=>false;
    public override void OnSpawn(IEntitySource src){int i=(int)Projectile.ai[0]-1;if(Main.npc.IndexInRange(i)&&Main.npc[i].active)stamp=RangedFx1218.Epoch(Main.npc[i]);}
    public override void AI()
    {
        int i=(int)Projectile.ai[0]-1;
        if(Projectile.timeLeft>6&&Main.npc.IndexInRange(i)&&Main.npc[i].active&&RangedFx1218.Epoch(Main.npc[i])==stamp)Projectile.Center=Main.npc[i].Center;
        else if(Projectile.timeLeft>6&&Main.npc.IndexInRange(i))Projectile.ai[0]=0;
        if(Projectile.timeLeft==6)
        {
            RangedFx1218.Sound("p_imp_bigbow_s_explo",Projectile.Center,.82f);
            if(Projectile.owner==Main.myPlayer)RangedFx1218.Flash(Projectile.GetSource_FromThis(),Projectile.owner,Projectile.Center,0,3,0);
        }
    }
    public override bool? Colliding(Rectangle a,Rectangle target)
        =>Vector2.DistanceSquared(Projectile.Center,Vector2.Clamp(Projectile.Center,new Vector2(target.Left,target.Top),new Vector2(target.Right,target.Bottom)))<=96f*96f;
    public override bool PreDraw(ref Color lightColor)
    {
        if(Projectile.timeLeft<=6)return false; float t=1f-Projectile.timeLeft/96f;
        Vector2 p=Projectile.Center;
        RangedFx1218.Draw(0,3,p,new Vector2(23+18*t),t*.6f,Color.White*(.65f+.22f*MathF.Sin(t*35)));
        RangedFx1218.Draw(0,4,p,new Vector2(12+31*t),-t*2,RangedFx1218.Glow(RangedFx1218.Colors[0],.28f+t*.45f));
        return false;
    }
}
public sealed class RosaBind1218:ModProjectile
{
    public override string Texture=>"Terraria/Images/Projectile_0";
    int Epoch,Age;
    public override void SetDefaults(){Projectile.width=Projectile.height=4;Projectile.friendly=true;Projectile.DamageType=DamageClass.Ranged;Projectile.timeLeft=500;Projectile.tileCollide=false;Projectile.penetrate=-1;Projectile.usesLocalNPCImmunity=true;Projectile.localNPCHitCooldown=0;}
    public override bool ShouldUpdatePosition()=>false;
    public override void OnSpawn(IEntitySource src)
    {
        int t=(int)Projectile.ai[0]-1;
        if(Main.npc.IndexInRange(t)&&Main.npc[t].active)Epoch=RangedFx1218.Epoch(Main.npc[t]);
    }
    public override bool? CanDamage()
    {
        int d=(int)Projectile.ai[1];for(int k=1;k<=8;k++)if(Age==(int)MathF.Ceiling(k*d/8f))return null;return false;
    }
    public override bool? CanHitNPC(NPC n)=>n.whoAmI==(int)Projectile.ai[0]-1&&RangedFx1218.Epoch(n)==Epoch?null:false;
    public override bool? Colliding(Rectangle a,Rectangle b)=>true;
    public override void AI()
    {
        int i=(int)Projectile.ai[0]-1;Player owner=Main.player[Projectile.owner];
        if(owner.dead||owner.HeldItem.ModItem is not RosaHarpoon||!Main.npc.IndexInRange(i)||!Main.npc[i].active||RangedFx1218.Epoch(Main.npc[i])!=Epoch){Projectile.Kill();return;}
        int dur=(int)Projectile.ai[1];if(++Age>dur){Projectile.Kill();return;}
        NPC n=Main.npc[i];Projectile.Center=n.Center;n.GetGlobalNPC<RangedToken1218>().RootTime=2;
        if(owner.ownedProjectileCounts[ModContent.ProjectileType<SiegeDraw1218>()]>0)return;
        foreach(var q in Main.ActiveProjectiles)
            if(q.owner==Projectile.owner && q.type==Type && q.whoAmI<Projectile.whoAmI)return;
        Vector2 dir=(n.Center-owner.MountedCenter).SafeNormalize(Vector2.UnitX);
        owner.ChangeDir(dir.X<0?-1:1);
        RangedFx1218.Brace(owner,dir.ToRotation(),0);
    }
    public override void OnHitNPC(NPC target,NPC.HitInfo hit,int damageDone)
    {
        // Eight distinct pulse frames follow the duration multiplier, without vanilla global NPC i-frames dropping pulses.

        RangedFx1218.Sound("p_skill_bound3_hit",target.Center,.46f);
        if(Projectile.owner==Main.myPlayer)RangedFx1218.Flash(Projectile.GetSource_FromThis(),Projectile.owner,target.Center,1,1,0);
    }
    public override void OnKill(int timeLeft)=>RangedFx1218.Sound("p_skill_bound3_end",Projectile.Center,.54f);
    public override bool PreDraw(ref Color lightColor)
    {
        Player owner=Main.player[Projectile.owner];Vector2 p=Projectile.Center;
        // Only one fork owns the hand while all other cables leave its muzzle.
        Vector2 dir=(p-owner.MountedCenter).SafeNormalize(Vector2.UnitX);
        bool first=true;
        foreach(var q in Main.ActiveProjectiles)
        {
            if(q.whoAmI>=Projectile.whoAmI)break;
            if(q.owner==Projectile.owner && q.type==Type)
            {first=false;dir=(q.Center-owner.MountedCenter).SafeNormalize(dir);break;}
        }
        if(first && owner.HeldItem.ModItem is RosaHarpoon && owner.ownedProjectileCounts[ModContent.ProjectileType<SiegeDraw1218>()]==0)
            RangedFx1218.Held(owner,1,dir,0,0);
        // Rosa's cable exits the upper barrel, above the yellow reel.
        Vector2 start=RangedFx1218.RosaBore(owner,dir);
        Color c=RangedFx1218.Colors[1]; float f=Math.Clamp(((int)Projectile.ai[1]-Age)/9f,0f,1f);
        Vector2 pull=(p-start).SafeNormalize(Vector2.UnitX);
        float dist=Vector2.Distance(p,start);
        CombatLight.Beam(start,p,5,c,.4f*f);
        for(int j=0;j<4;j++)
        {
            float u=(Age/35f+j*.25f)%1;
            CombatLight.Spot(start+pull*dist*u,14,3,pull.ToRotation(),Color.White,f*.85f);
        }
        CombatLight.Arc(p,Age*.047f,22,14,0,5.9f,3,c,.76f*f);
        RangedFx1218.Tether(1,5,start,p,2,RangedFx1218.Glow(Color.White,.38f*f));
        RangedFx1218.Draw(1,0,p,new Vector2(37,25),(p-start).ToRotation(),Color.White*f);
        RangedFx1218.Draw(1,4,p,new Vector2(36+6*MathF.Sin(Age*.23f)),Age*.04f,RangedFx1218.Glow(c,.58f*f));
        return false;
    }
}

