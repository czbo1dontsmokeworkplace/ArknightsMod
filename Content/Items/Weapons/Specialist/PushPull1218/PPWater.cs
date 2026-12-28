using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Items.Weapons.Specialist.PushPull1218;

public sealed class PPDevice:ModProjectile
{
    private int age;
    internal Vector2 AimAt(Vector2 aim)
    {
        Projectile.ai[0]=aim.ToRotation();
        Projectile.ai[1]=12;
        Projectile.netUpdate=true;
        return PPCombat.Clear(Bore,Bore+aim*21);
    }
    internal Vector2 Bore=>Projectile.Center-Vector2.UnitY*8;
    public override string Texture=>"ArknightsMod/Assets/Weapons1218/PushPull/WeedyNitrogenCannon";
    public override void SetDefaults()
    {
        Projectile.width=36;Projectile.height=27;Projectile.tileCollide=false;Projectile.ignoreWater=true;Projectile.timeLeft=900;
    }
    public override bool ShouldUpdatePosition()=>false;
    public override bool? CanDamage()=>false;
    internal static bool Ground(Player p,Vector2 point,out Vector2 center)
    {
        center=default;
        if(Vector2.DistanceSquared(point,p.MountedCenter)>435*435)return false;
        for(int dy=0;dy<94;dy+=4)
        {
            Vector2 q=point+new Vector2(0,dy);
            Vector2 box=q-new Vector2(18,28);
            if(!WorldGen.InWorld((int)(q.X/16),(int)(q.Y/16),10))return false;
            if(Collision.SolidCollision(box,36,27))continue;
            if(!Collision.SolidCollision(q-new Vector2(15,1),30,4))continue;
            if(!Collision.CanHitLine(p.MountedCenter,1,1,q-new Vector2(0,15),1,1))continue;
            center=q-new Vector2(0,14);return true;
        }
        return false;
    }
    internal static void Place(Player p,IEntitySource source,Vector2 wants,int damage)
    {
        if(!Ground(p,wants,out Vector2 center))return;
        foreach(var old in Main.ActiveProjectiles)
           if(old.owner==p.whoAmI && old.ModProjectile is PPDevice)old.Kill();
        int i=Projectile.NewProjectile(source,center,Vector2.Zero,ModContent.ProjectileType<PPDevice>(),
           Math.Max(1,(int)(damage*.48f)),0,p.whoAmI);
        if(Main.projectile.IndexInRange(i))Main.projectile[i].CritChance=p.GetWeaponCrit(p.HeldItem);
        PPArt.Audio("p_atk_watercannon_s",center,SoundID.Item21,.75f);
        PPArt.Sparks(center,new Color(118,227,211),8,2.7f);
    }
    public override void AI()
    {
        Player p=Main.player[Projectile.owner];
        if(!p.active||p.dead||Vector2.DistanceSquared(p.Center,Projectile.Center)>1800*1800){Projectile.Kill();return;}
        if (!Collision.SolidCollision(Projectile.Center+new Vector2(-13,13),26,5)){Projectile.Kill();return;}
        age++;
        if(Projectile.ai[1]>0)Projectile.ai[1]--;
        if (age%66==25 && p.HeldItem.ModItem is WeedyNitrogenCannon && Projectile.owner==Main.myPlayer)
        {
            // The base sits against a solid tile. Aim from the bore above that tile.
            Vector2 pivot=Bore;
            if(Collision.SolidCollision(pivot-new Vector2(3),6,6))return;
            var target=PPCombat.Pick(pivot,p.Center,420,1);
            if(target.Count>0)
            {
                var aim=(target[0].Center-pivot).SafeNormalize(Vector2.UnitX);
                Vector2 muzzle=AimAt(aim);
                PPWaterShot.Spawn(Projectile,muzzle,aim,1f,0);
                PPArt.Spawn(Projectile,muzzle,aim,2,0,49);
                PPArt.Audio("p_atk_watercannon_s",muzzle,SoundID.Item21,.69f);
            }
        }
        if(age%13==0)PPArt.Light(Projectile.Center,2,.35f);
    }
    public override bool PreDraw(ref Color color)
    {
        Texture2D t=ModContent.Request<Texture2D>(Texture).Value;
        float angle=Projectile.ai[0];
        Vector2 axis=angle.ToRotationVector2();
        float recoil=MathF.Sin(MathHelper.Pi*Projectile.ai[1]/12);
        Vector2 at=Bore-axis*(recoil*3);
        PPArt.Line(Projectile.Center+new Vector2(-14,12),Projectile.Center+new Vector2(14,12),new Color(74,79,90),4);
        PPArt.Line(Projectile.Center+new Vector2(-11,10),Projectile.Center+new Vector2(-3,-5),new Color(102,138,146),3);
        PPArt.Line(Projectile.Center+new Vector2(11,10),Projectile.Center+new Vector2(3,-5),new Color(102,138,146),3);
        PPArt.Line(Projectile.Center+new Vector2(0,10),Bore,new Color(65,77,88),7);
        Main.EntitySpriteDraw(t,at-Main.screenPosition,null,Color.Lerp(color,Color.White,.52f),angle,t.Size()*.5f,
           42f/t.Width,axis.X<0?SpriteEffects.FlipVertically:SpriteEffects.None,0);
        PPArt.Tex("burst",2,Projectile.Center,Main.GlobalTimeWrappedHourly,9,new Color(113,248,247,0),.35f);
        return false;
    }
}
public sealed class PPWaterShot:ModProjectile
{
    private int Mode=>(int)Projectile.ai[0];
    private bool burst;
    public override string Texture=>"Terraria/Images/Projectile_"+ProjectileID.WaterBolt;
    public override void SetDefaults()
    {
        Projectile.width=Projectile.height=16;Projectile.tileCollide=false;Projectile.ignoreWater=true;Projectile.timeLeft=55;
    }
    public override bool ShouldUpdatePosition()=>false;
    public override bool? CanDamage()=>false;
    internal static void Spawn(Projectile src,Vector2 pos,Vector2 aim,float scale,int mode)
    {
        int i=Projectile.NewProjectile(src.GetSource_FromThis(),pos,aim*(mode>=2?21f:16f),
           ModContent.ProjectileType<PPWaterShot>(),Math.Max(1,(int)(src.damage*scale)),0,src.owner,mode);
        if(Main.projectile.IndexInRange(i))Main.projectile[i].CritChance=src.CritChance;
    }
    public override void AI()
    {
        bool large=Mode>=2;
        Vector2 at=Projectile.Center;
        Vector2 next=PPCombat.Clear(at,at+Projectile.velocity);
        Vector2 aim=Projectile.velocity.SafeNormalize(Vector2.UnitX);
        Projectile.Center=next;
        PPArt.Light(next,2,large?.61f:.33f);
        if(!Main.dedServ && Projectile.timeLeft%3==0)PPArt.Sparks(at,PPArt.ColorFor(2,large),large?3:1,.85f);
        if(Projectile.owner!=Main.myPlayer)return;
        float radius=large?23:15;
        var hits=PPCombat.Pick(at,next,Projectile.velocity.Length()+radius,1,aim,-.35f);
        bool impact=Vector2.DistanceSquared(at+Projectile.velocity,next)>5f;
        if(hits.Count>0)
        {
           var n=hits[0];
           if(Vector2.DistanceSquared(n.Center,next)<(radius+Math.Min(36,n.width*.38f))*(radius+Math.Min(36,n.width*.38f)))impact=true;
        }
        if(impact || Projectile.timeLeft<=1)
        {
            if(impact || Mode!=0)Detonate(next,aim,large);
            Projectile.Kill();
        }
    }
    private void Detonate(Vector2 at,Vector2 aim,bool large)
    {
        if(burst)return;burst=true;Projectile.netUpdate=true;
        float reach=Mode switch {0=>61,1=>112,2=>154,_=>138};
        foreach(NPC n in PPCombat.Pick(at,at,reach,large?12:7))
           PPCombat.Damage(Projectile,n,1f,Mode switch {0=>47,1=>80,2=>165,_=>119},aim, frost:Mode==2,arts:large);
        PPArt.Spawn(Projectile,at,aim,2,large?2:1,reach);
        PPArt.Audio(large?"p_imp_bigwatercannon":"p_imp_watercannon_s",at,SoundID.Item21,Mode==3?.64f:.92f);
    }
    public override bool PreDraw(ref Color color)
    {
        bool large=Mode>=2;
        Vector2 q=Projectile.Center, dir=Projectile.velocity.SafeNormalize(Vector2.UnitX);
        Color c=PPArt.ColorFor(2,large); c.A=0;
        float a=dir.ToRotation();
        for(int i=0;i<4;i++)
        {
            Vector2 p=q-dir*i*(large?17:11);
            PPArt.Line(p-dir*12,p,c*(1-i/4f)*.29f,(large?15:8)*(1-i/4f));
            PPArt.Tex("sweep",2,p,a,large?68-i*10:42-i*7,c,(1-i/4f)*.53f);
        }
        PPArt.Arc(q,a+MathHelper.PiOver2,large?29:17,.53f,-.72f,1.42f,new Color(192,255,248,0)*.82f,large?3.2f:2.2f);
        return false;
    }
}
