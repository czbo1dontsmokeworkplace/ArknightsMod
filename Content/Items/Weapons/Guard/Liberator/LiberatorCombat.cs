using System;
using System.Collections.Generic;
using System.Linq;
using ArknightsMod.Players;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Items.Weapons.Guard.Liberator;

internal static class LiberatorGround
{
    internal static bool Find(Vector2 near,int up,int down,out Vector2 ground)
    {
        ground=default;
        int x=(int)MathF.Floor(near.X/16f);if(x<2||x>=Main.maxTilesX-2)return false;
        int a=Math.Max(2,(int)MathF.Floor((near.Y-up)/16f));
        int b=Math.Min(Main.maxTilesY-3,(int)MathF.Floor((near.Y+down)/16f));
        float best=float.MaxValue;
        for(int y=a;y<=b;y++)
        {
            Tile t=Framing.GetTileSafely(x,y);
            if(!t.HasUnactuatedTile||(!Main.tileSolid[t.TileType]&&!Main.tileSolidTop[t.TileType]))continue;
            float yy=y*16f+(t.IsHalfBlock?8f:0f);
            float micro=near.X-x*16f;
            if((int)t.Slope==1)yy+=micro;
            if((int)t.Slope==2)yy+=16f-micro;
            if(Collision.SolidCollision(new Vector2(near.X-3,yy-12),6,7))continue;
            float d=Math.Abs(near.Y-yy);
            if(d<best){best=d;ground=new Vector2(near.X,yy-3f);}
        }
        return best!=float.MaxValue;
    }
    internal static bool Reachable(Vector2 origin,Vector2 end)
    {
        if(!Find(origin,48,86,out var point))return false;
        int steps=Math.Clamp((int)MathF.Ceiling(MathF.Abs(end.X-origin.X)/12),1,48);
        for(int i=1;i<=steps;i++)
        {
            float x=MathHelper.Lerp(origin.X,end.X,i/(float)steps);
            if(!Find(new Vector2(x,point.Y),19,24,out var next))return false;
            if(Collision.SolidCollision(next-new Vector2(3,12),6,7))return false;
            point=next;
        }
        return Math.Abs(point.Y-end.Y)<32f;
    }
    internal static bool Supported(NPC npc)
        => Find(npc.Bottom,10,26,out var ground)&&Math.Abs(ground.Y-npc.Bottom.Y)<27;
}

public sealed class LiberatorHeld : ModProjectile
{
    public override string Texture=>"Terraria/Images/Projectile_1";
    internal LiberatorKind Kind=>(LiberatorKind)(int)Projectile.ai[0];
    internal int RemoteMode=>(int)Projectile.ai[2];
    private int lastMode=-1, elapsed;
    public override void SetDefaults(){
        Projectile.width=12;Projectile.height=12;Projectile.timeLeft=2;
        Projectile.tileCollide=false;Projectile.ignoreWater=true;Projectile.netImportant=true;
    }
    public override bool? CanDamage()=>false;
    public override bool ShouldUpdatePosition()=>false;
    public override void AI()
    {
        Player p=Main.player[Projectile.owner];
        if(!p.active||p.dead||p.HeldItem.ModItem is not LiberatorWeapon w||w.Kind!=Kind||
            p.selectedItem!=(int)Projectile.ai[1]){Projectile.Kill();return;}
        Projectile.Center=p.MountedCenter;
        Projectile.timeLeft=2;
        if(p.whoAmI==Main.myPlayer && RemoteMode!=p.GetModPlayer<LiberatorPlayer>().Mode)
        { Projectile.ai[2]=p.GetModPlayer<LiberatorPlayer>().Mode; Projectile.netUpdate=true; }
        // Local visual clock for draw and sheath. Remote players already receive mode in ai[2].
        if(lastMode!=RemoteMode)
        {
            elapsed=lastMode<0 && RemoteMode==0 ? 12 : 0;
            lastMode=RemoteMode;
        }
        else if(elapsed<30)elapsed++;
        if((RemoteMode!=0 || Kind!=LiberatorKind.Leizi && elapsed<12) && !LiberatorSlash.Exists(p))
        {
            float ready=LiberatorArt.ReadyArm(p,Kind,RemoteMode,elapsed);
            p.SetCompositeArmFront(true,Player.CompositeArmStretchAmount.Full,ready*p.gravDir-MathHelper.PiOver2);
        }
    }
    public override bool PreDraw(ref Color light)
    {
        Player p=Main.player[Projectile.owner];var st=p.GetModPlayer<LiberatorPlayer>();
        if(!LiberatorSlash.Exists(p))LiberatorArt.Held(p,Kind,RemoteMode,elapsed,light);
        if(p.whoAmI==Main.myPlayer)LiberatorArt.Readout(p,Kind,st);
        return false;
    }
}

public sealed class LiberatorSlash : ModProjectile
{
    public override string Texture=>"Terraria/Images/Projectile_1";
    private LiberatorKind Kind=>(LiberatorKind)(int)Projectile.ai[0];
    private int Mode=>(int)Projectile.ai[1];
    private int Token=>(int)Projectile.ai[2];
    private int Age=>(int)Projectile.localAI[0];
    internal static bool Exists(Player p)
    {
        foreach(Projectile q in Main.ActiveProjectiles)
            if(q.owner==p.whoAmI&&q.ModProjectile is LiberatorSlash)return true;
        return false;
    }
    public override void SetDefaults(){
        Projectile.width=14;Projectile.height=14;Projectile.timeLeft=135;
        Projectile.tileCollide=false;Projectile.ignoreWater=true;Projectile.netImportant=true;
    }
    public override bool? CanDamage()=>false;
    public override bool ShouldUpdatePosition()=>false;
    public override void AI()
    {
        Player p=Main.player[Projectile.owner];var st=p.GetModPlayer<LiberatorPlayer>();
        if(!p.active||p.dead||p.HeldItem.ModItem is not LiberatorWeapon w||w.Kind!=Kind||
           (Projectile.owner==Main.myPlayer&&!st.Owns(Token,Kind,Mode))){Projectile.Kill();return;}
        if(++Projectile.localAI[0]>LiberatorRules.Cadence(Kind,Mode)){Projectile.Kill();return;}
        Vector2 aim=Projectile.velocity.SafeNormalize(new(p.direction,0));
        if(MathF.Abs(aim.X)>.02f)p.ChangeDir(Math.Sign(aim.X));
        p.SetCompositeArmFront(true,Player.CompositeArmStretchAmount.Full,LiberatorArt.ArmDirection(p,Kind,Mode,Age,aim)*p.gravDir-MathHelper.PiOver2);
        Projectile.Center=p.MountedCenter;
        int first=LiberatorRules.Contact(Kind,Mode);
        bool second=Kind==LiberatorKind.Mlynar&&Mode==2&&Age==LiberatorRules.ReturnHit;
        if(Projectile.owner==Main.myPlayer&&(Age==first||second))Strike(p,st,aim,second);
        if(Age==first||second)LiberatorArt.SwingSound(Kind,Mode,Projectile.Center,second);
    }
    private void Strike(Player player,LiberatorPlayer st,Vector2 aim,bool second)
    {
        var root=player.MountedCenter;
        float reach=LiberatorRules.Reach(Kind,Mode);
        var picked=new List<NPC>(10);
        bool groundOnly=Kind==LiberatorKind.Leizi&&Mode<=2;
        bool wide=Kind==LiberatorKind.Mlynar&&Mode==3;
        var score=new List<(float Score,NPC N)>(18);
        foreach(NPC n in Main.ActiveNPCs)
        {
            if(!n.CanBeChasedBy(this)||!n.WithinRange(root,reach)||!Collision.CanHitLine(root,4,4,n.Center,5,5))continue;
            Vector2 off=n.Center-root;
            float dir=Vector2.Dot(off.SafeNormalize(aim),aim);
            if(groundOnly&&(!LiberatorGround.Supported(n)||!LiberatorGround.Reachable(player.Bottom,n.Bottom)))continue;
            if(!(Kind==LiberatorKind.Leizi&&Mode==1)&&dir<(wide?-.3f:.22f)&&off.LengthSquared()>56*56)continue;
            score.Add((off.LengthSquared()*(1.39f-.39f*dir),n));
        }
        int cap=LiberatorRules.Targets(Kind,Mode,st.FullSkill);
        if(Kind==LiberatorKind.Leizi&&Mode==1)
        {
            // One target per distinct left/middle/right ground lane. No duplicate targets between lanes.
            foreach(int lane in new[]{0,1,-1})
                foreach(var entry in score.OrderBy(a=>a.Score))
                {
                    float dx=entry.N.Center.X-root.X;
                    if((lane==0?MathF.Abs(dx)>65:MathF.Abs(dx)<=65||Math.Sign(dx)!=lane)||picked.Contains(entry.N))continue;
                    picked.Add(entry.N);break;
                }
        }
        else if(Kind==LiberatorKind.Leizi&&Mode==3)
        {
            var n=score.OrderBy(a=>a.Score).Select(a=>a.N).FirstOrDefault();
            Vector2 center=n?.Center??root+aim*Math.Min(reach,240f);
            foreach(NPC v in Main.ActiveNPCs)
                if(v.CanBeChasedBy(this)&&v.WithinRange(center,122f)&&Collision.CanHitLine(center,4,4,v.Center,5,5))
                    if(picked.Count<cap)picked.Add(v);
            if(LiberatorGround.Find(center,28,132,out Vector2 tile))
            {
                int pulse=Math.Max(1,(int)(Projectile.damage*st.Trait(Kind,Mode)*.70f));
                int serial=unchecked((int)(Main.GameUpdateCount&0xFFFFu));
                for(int lane=0;lane<4;lane++)
                    Projectile.NewProjectile(Projectile.GetSource_FromThis(),tile,new Vector2(lane%2==0?3.8f:-3.8f,0),
                        ModContent.ProjectileType<LiberatorCurrent>(),pulse,0,Projectile.owner,lane,Token,serial);
            }
        }
        else foreach(var entry in score.OrderBy(a=>a.Score).Take(cap))picked.Add(entry.N);
        int hit=Math.Max(1,(int)MathF.Round(Projectile.damage*st.Trait(Kind,Mode)*LiberatorRules.Multiplier(Kind,Mode,st.Rank)));
        foreach(NPC npc in picked)
            Projectile.NewProjectile(Projectile.GetSource_FromThis(),npc.Center,Vector2.Zero,
                ModContent.ProjectileType<LiberatorContact>(),hit,Projectile.knockBack,Projectile.owner,npc.whoAmI,(int)Kind*4+Mode,Token);
    }
    public override bool PreDraw(ref Color light)
    {
        Player p=Main.player[Projectile.owner];
        LiberatorArt.Slash(p,Kind,Mode,Age,Projectile.velocity.SafeNormalize(new(p.direction,0)),light);
        return false;
    }
}

public sealed class LiberatorContact : ModProjectile
{
    public override string Texture=>"Terraria/Images/Projectile_1";
    private int Target=>(int)Projectile.ai[0];
    private LiberatorKind Kind=>(LiberatorKind)((int)Projectile.ai[1]/4);
    private int Mode=>(int)Projectile.ai[1]%4;
    public override void SetDefaults(){
        Projectile.width=30;Projectile.height=30;Projectile.timeLeft=13;Projectile.penetrate=-1;
        Projectile.friendly=true;Projectile.DamageType=DamageClass.Melee;Projectile.tileCollide=false;
        Projectile.ignoreWater=true;Projectile.usesLocalNPCImmunity=true;Projectile.localNPCHitCooldown=-1;
    }
    public override bool ShouldUpdatePosition()=>false;
    public override bool? CanCutTiles()=>false;
    public override bool? CanHitNPC(NPC target)=>target.whoAmI==Target ? null : false;
    public override bool? CanDamage()=>Projectile.timeLeft>=10 && Valid()?null:false;
    private bool Valid()
    {
        var owner=Main.player[Projectile.owner];
        return owner.active&&!owner.dead&&owner.HeldItem.ModItem is LiberatorWeapon w&&w.Kind==Kind
            &&(Projectile.owner!=Main.myPlayer||owner.GetModPlayer<LiberatorPlayer>().Owns((int)Projectile.ai[2],Kind,Mode));
    }
    public override void AI()
    {
        if(!Valid()){Projectile.Kill();return;}
        if((uint)Target<Main.maxNPCs&&Main.npc[Target].active)Projectile.Center=Main.npc[Target].Center;
    }
    public override void OnHitNPC(NPC npc,NPC.HitInfo hit,int damageDone)
    {
        var st=Main.player[Projectile.owner].GetModPlayer<LiberatorPlayer>();
        if(Projectile.owner==Main.myPlayer&&st.Owns((int)Projectile.ai[2],Kind,Mode))
        {
            if(npc.life<=0&&npc.lifeMax>5&&npc.type!=NPCID.TargetDummy)st.CountKill();
            if(Kind==LiberatorKind.Leizi&&Mode==2)st.Thunder();
        }
        if(!Main.dedServ)LiberatorArt.HitSound(Kind,Mode,npc.Center);
    }
    public override bool PreDraw(ref Color light)
    {
        LiberatorArt.Contact(Kind,Mode,Projectile.Center,13-Projectile.timeLeft);
        return false;
    }
}

public sealed class LiberatorCurrent : ModProjectile
{
    public override string Texture=>"Terraria/Images/Projectile_1";
    private int Lane=>(int)Projectile.ai[0];
    private int Token=>(int)Projectile.ai[1];
    private int Serial=>(int)Projectile.ai[2];
    private int age,turn;
    private Vector2 last;
    public override void SetDefaults(){
        Projectile.width=26;Projectile.height=20;Projectile.timeLeft=45;Projectile.penetrate=-1;
        Projectile.friendly=true;Projectile.DamageType=DamageClass.Magic;Projectile.tileCollide=false;
        Projectile.ignoreWater=true;Projectile.usesLocalNPCImmunity=true;Projectile.localNPCHitCooldown=36;
    }
    public override bool ShouldUpdatePosition()=>false;
    public override bool? CanCutTiles()=>false;
    private bool Valid()
    {
        var p=Main.player[Projectile.owner];
        return p.active&&!p.dead&&p.HeldItem.ModItem is LeiziThunderbringerBlade&&
            (Projectile.owner!=Main.myPlayer||p.GetModPlayer<LiberatorPlayer>().Owns(Token,LiberatorKind.Leizi,3));
    }
    public override bool? CanDamage()=>Valid()&&age>2 ? null : false;
    public override bool? CanHitNPC(NPC target)=>
        target.GetGlobalNPC<LiberatorCurrentImmunity>().Allowed(Projectile.owner,Serial) ? null : false;
    public override void AI()
    {
        if(!Valid()){Projectile.Kill();return;}
        age++;
        last=Projectile.Center;
        float nx=Projectile.velocity.X;
        Vector2 search=last+new Vector2(nx,(Lane>=2&&age<9)?-11f:0);
        bool grounded=LiberatorGround.Find(search,Lane>=2?29:19,27,out Vector2 floor);
        bool blocks=!grounded||Collision.SolidCollision(floor-new Vector2(4,8),8,6);
        var owner=Main.player[Projectile.owner];
        bool hitsUser=age>9&&Vector2.DistanceSquared(owner.Bottom,search)<18f*18f;
        if(blocks||hitsUser)
        {
            if(turn++>0){Projectile.Kill();return;}
            Projectile.velocity.X=-nx;
            LiberatorArt.Wisp(last,LiberatorKind.Leizi,4,1f);
        }
        else Projectile.Center=floor;
    }
    public override void OnHitNPC(NPC target,NPC.HitInfo hit,int damageDone)
    {
        target.GetGlobalNPC<LiberatorCurrentImmunity>().Stamp(Projectile.owner,Serial);
        if(!target.boss&&target.realLife<0&&Projectile.owner==Main.myPlayer&&Main.rand.NextFloat()<.15f)
            global::ArknightsMod.Content.Buffs.OperatorStunNPC.TryApply(target,180);
        if(!Main.dedServ)LiberatorArt.Snd(target.Center,"p_atk_lzxqlkl_ls",.45f);
    }
    public override bool PreDraw(ref Color light)
    {
        LiberatorArt.Current(Projectile.Center,last,age,Lane);
        return false;
    }
}
public sealed class LiberatorCurrentImmunity : GlobalNPC
{
    public override bool InstancePerEntity=>true;
    private readonly Dictionary<(int,int),uint> until=new();
    internal bool Allowed(int owner,int serial)=>!until.TryGetValue((owner,serial),out var stop)||Main.GameUpdateCount>=stop;
    internal void Stamp(int owner,int serial)
    {
        if(until.Count>32)
            foreach(var entry in until.Where(x=>Main.GameUpdateCount>=x.Value).ToArray())until.Remove(entry.Key);
        until[(owner,serial)]=Main.GameUpdateCount+36u;
    }
}
