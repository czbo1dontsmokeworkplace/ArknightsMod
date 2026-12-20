using System;
using System.Collections.Generic;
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

public sealed class PPPose : ModProjectile
{
    private int Route=>(int)Projectile.ai[0];
    private int Action=>(int)Projectile.ai[1];
    private int Age=>(int)Projectile.localAI[0];
    private readonly static string[] Start={"p_atk_tekken_n","p_atk_fgun_h","p_atk_watercannon_n","p_atk_chain_n","p_atk_ropelauncher_n","p_atk_seasword_n"};
    public override string Texture=>"Terraria/Images/Projectile_"+ProjectileID.Bullet;
    public override void SetDefaults()
    { Projectile.width=Projectile.height=12;Projectile.ignoreWater=true;Projectile.tileCollide=false;Projectile.timeLeft=64; }
    public override bool ShouldUpdatePosition()=>false;
    public override bool? CanDamage()=>false;
    private bool BarrelStrike=>Route==2 && Action is 0 or 6;
    private Player.CompositeArmStretchAmount Reach(int hit,int end)
    {
        // Draw back, drive straight through the hit beat and settle at the shoulder.
        if(BarrelStrike)
        {
            int t=Age-hit;
            if(t is >=-10 and <=-5)return Player.CompositeArmStretchAmount.Quarter;
            return t is >=-2 and <=3 ? Player.CompositeArmStretchAmount.Full
                : Player.CompositeArmStretchAmount.ThreeQuarters;
        }
        if(Route is 1 or 2 or 4)
        {
            // Brace before firing, compress the elbow on recoil, then extend again.
            int elapsed=Age-hit;
            return elapsed is >=1 and <=5 || Age<hit/2
                ? Player.CompositeArmStretchAmount.ThreeQuarters : Player.CompositeArmStretchAmount.Full;
        }
        if(Age<hit*.48f)return Player.CompositeArmStretchAmount.Quarter;
        if(Age<hit*.79f || Age>MathHelper.Lerp(hit,end,.56f))return Player.CompositeArmStretchAmount.ThreeQuarters;
        return Player.CompositeArmStretchAmount.Full;
    }
    // Grip is measured on the unflipped artwork. The bore is on its centre line.
    private (float width,Vector2 grip) Geometry => Route switch
    {
        0 => (19,new(.44f,.64f)),
        1 => (57,new(.28f,.67f)),
        2 => (61,new(.36f,.69f)),
        3 => (35,new(.16f,.51f)),
        4 => (53,new(.28f,.6f)),
        _ => (87,new(.36f,.51f))
    };
    private (Vector2 hand,Vector2 tip,float rotation) Pose(Player p)
    {
        var (hit,end)=PPWeapon.Timings(Route,Action);
        float wind=MathHelper.SmoothStep(0,1,Math.Clamp(Age/(float)Math.Max(1,hit),0,1));
        float down=MathHelper.SmoothStep(0,1,Math.Clamp((Age-hit)/(float)Math.Max(1,end-hit),0,1));
        Vector2 aim=Projectile.velocity.SafeNormalize(new Vector2(p.direction,0));
        float snap=Math.Clamp((Age-hit)/(Action==5?14f:10f),0,1);
        float kick=MathF.Sin(snap*MathHelper.Pi)*(1-.55f*snap);
        // Each stance shares the contact frame with Attack(), not an independent animation clock.
        float swing=Route switch
        {
            0=>-.55f*(1-wind)+.25f*down,
            1=>.12f*(1-wind)-kick*(Action==4?.22f:.13f),
            2 when BarrelStrike=>.09f*(1-wind)-MathF.Sin(wind*MathHelper.Pi)*(Action==6?.23f:.16f)
                +.08f*kick+.09f*down,
            2=>.13f*(1-wind)-kick*(Action==5?.23f:.15f)+.045f*down,
            3 when Action==0=>-.34f*(1-wind)+.19f*down,
            4=>-.16f*(1-wind)-.11f*kick,
            5=>-.11f*(1-wind)+.07f*down,
            _=>-.17f*(1-wind)+.13f*down
        };
        Vector2 axis=aim.RotatedBy(swing*p.direction*p.gravDir);
        float arm=axis.ToRotation()*p.gravDir-MathHelper.PiOver2;
        Vector2 hand=p.GetFrontHandPosition(Reach(hit,end),arm);
        var (width,grip)=Geometry;
        Vector2 tip=hand+axis*(width*(1-grip.X));
        if(Route is 1 or 2 or 4)
        {
            Vector2 normal=new Vector2(-axis.Y,axis.X)*p.direction*p.gravDir;
            float aspect=Route==2?30f/132:Route==1?35f/99:31f/106;
            tip+=normal*((.5f-grip.Y)*width*aspect);
        }
        return (hand,tip,arm);
    }
    public override void AI()
    {
        Player p=Main.player[Projectile.owner];
        if(!p.active||p.dead||p.HeldItem.ModItem is not PPWeapon w||w.Route!=Route){Projectile.Kill();return;}
        var (hit,end)=PPWeapon.Timings(Route,Action);
        Projectile.localAI[0]++;
        Vector2 aim=Projectile.velocity.SafeNormalize(new Vector2(p.direction,0));
        if(Math.Abs(aim.X)>.09f)p.ChangeDir(Math.Sign(aim.X));
        var (hand,tip,arm)=Pose(p);
        Projectile.Center=hand;
        p.heldProj=Projectile.whoAmI;
        p.itemTime=Math.Max(2,p.itemTime);
        p.itemAnimation=Math.Max(2,p.itemAnimation);
        p.SetCompositeArmFront(true,Reach(hit,end),arm);
        if(Route is 1 or 2 or 4 or 5)
            p.SetCompositeArmBack(true,Player.CompositeArmStretchAmount.Full,arm+.13f*p.direction);
        if(Age==hit-5)PPArt.Light(hand,Route,.65f);
        if(Age==hit)
        {
            string sound=(Route,Action) switch
            {
                (0,4)=>"p_skill_flash",(2,5)=>"p_skill_bigwatercannon",(2,8)=>"p_atk_watercannon_s",
                (2,6)=>"p_atk_watercannon_h",(3,1 or 4 or 7)=>"p_atk_cowboy_h",
                (4,4)=>"p_atk_ropelauncher_s",(4,7)=>"p_atk_ropelauncher_h",
                (5,5 or 6 or 7)=>"p_atk_seasword_h",(5,9)=>"p_atk_seasword_d",_=>Start[Route],
            };
            PPArt.Audio(sound,hand,SoundID.Item1);
            if(Projectile.owner==Main.myPlayer) Attack(p,w,aim,hand,Route is 1 or 2 ? PPCombat.Clear(p.MountedCenter,tip) : hand);
        }
        if(Age>=end)Projectile.Kill();
    }
    private void Attack(Player p,PPWeapon w,Vector2 aim,Vector2 hand,Vector2 muzzle)
    {
        int mode=Action;
        Vector2 origin=p.MountedCenter;
        Vector2 cursor=PPCombat.Clear(origin,origin+aim*Math.Min(w.EnemyReach,Projectile.ai[2]));
        Vector2 center=origin+aim*45;
        var col=PPArt.ColorFor(Route,mode>=4);
        switch(Route)
        {
            case 0:
                if(mode==4)
                {
                    var line=PPCombat.Line(origin,aim,Math.Min(w.EnemyReach,Math.Max(245,Projectile.ai[2])),23,1);
                    Vector2 focal=line.Count>0?line[0].Center:PPCombat.Clear(origin,origin+aim*77);
                    PPArt.Spawn(Projectile,focal,aim,0,2,line.Count>0?104:52);
                    // Brief visual reach, no player teleport or arbitrary position edits.
                    foreach(var n in PPCombat.Pick(focal,focal,98,8))
                        PPCombat.Damage(Projectile,n,2.5f,142,aim,slow:300);
                    if(line.Count>0)PPArt.Audio("p_imp_tekken_h",focal,SoundID.Item14);
                }
                else
                {
                    bool hard=mode==1||mode==7, boost=mode>=6;
                    int reach=hard?140:94;float push=hard?100:65;
                    var hits=PPCombat.Pick(origin,origin+aim*60,reach,hard?6:4,aim,hard?.44f:.66f);
                    PPArt.Spawn(Projectile,hand,aim,0,0,hard?136:82);
                    foreach(var n in hits)
                    {
                        PPCombat.Damage(Projectile,n,hard?1.3f:1f,push+(boost?30:0),aim,slow:boost?300:0);
                        PPArt.Spawn(Projectile,n.Center,aim,0,1,boost?62:36);
                    }
                    if(hits.Count>0)PPArt.Audio(boost?"p_imp_tekken_h":"p_imp_tekken_n",hits[0].Center,SoundID.Item1);
                }
                break;
            case 1:
                {
                    bool grand=mode==4, narrow=mode==1||mode==7, boost=mode>=6;
                    int reach=grand?252:narrow?185:130;
                    var hits=PPCombat.Pick(origin,origin+aim*82,reach,grand?13:narrow?5:6,
                        aim,grand?-.56f:narrow?.84f:.46f);
                    PPArt.Spawn(Projectile,muzzle,aim,1,grand?2:0,reach);
                    foreach(var n in hits)
                    {
                        PPCombat.Damage(Projectile,n,grand?1.5f:narrow?1.15f:.8f,grand?163:narrow?104:66,aim,
                           stun:grand?150:0,wall:grand?240:boost?120:0,brushed:grand?150:0);
                        PPArt.Spawn(Projectile,n.Center,aim,1,1,grand?90:45);
                    }
                    if(hits.Count>0)PPArt.Audio(grand?"p_imp_fgun_s":boost?"p_imp_fgun_h":"p_imp_fgun_n",hits[0].Center,SoundID.Item36);
                    break;
                }
            case 2:
                if(mode is 5 or 8)
                {
                    PPWaterShot.Spawn(Projectile,muzzle,aim,mode==5?3.5f:3f,mode==5?2:1);
                    if(mode==5)
                       foreach(Projectile q in Main.ActiveProjectiles)
                          if(q.owner==Projectile.owner&&q.ModProjectile is PPDevice device && Vector2.DistanceSquared(origin,q.Center)<=230*230)
                          {
                              Vector2 pivot=device.Bore;
                              if(Collision.SolidCollision(pivot-new Vector2(3),6,6))continue;
                              Vector2 qaim=(cursor-pivot).SafeNormalize(aim);
                              Vector2 bore=device.AimAt(qaim);
                              PPWaterShot.Spawn(Projectile,bore,qaim,1.5f,3);
                              PPArt.Spawn(Projectile,bore,qaim,2,0,62);
                              break;
                          }
                    PPArt.Spawn(Projectile,muzzle,aim,2,mode==5?2:0,mode==5?105:72);
                }
                else
                {
                    var hits=PPCombat.Pick(origin,center,121,5,aim,.48f);
                    PPArt.Spawn(Projectile,muzzle,aim,2,0,103);
                    foreach(var n in hits)
                    {
                        PPCombat.Damage(Projectile,n,mode==6?1.5f:1f,mode==6?100:50,aim,stun:mode==6?72:0);
                        PPArt.Spawn(Projectile,n.Center,aim,2,1,40);
                    }
                    if(hits.Count>0)PPArt.Audio(mode==6?"p_imp_watercannon_h":"p_imp_watercannon_n",hits[0].Center,SoundID.Item21);
                }
                break;
            case 3:
                if(mode==0) Poke(p,origin,aim,104,5,1f,col);
                else
                {
                    int cap=mode==4?3:1;
                    var targets=PPCombat.Pick(origin,cursor,w.EnemyReach,cap,aim,.33f);
                    if(targets.Count==0)PPHook.Spawn(Projectile,hand,aim,Route,mode,-1);
                    foreach(var n in targets)
                        PPHook.Spawn(Projectile,hand,(n.Center-hand).SafeNormalize(aim),Route,mode,n.whoAmI);
                    PPArt.Spawn(Projectile,hand,aim,3,0,50);
                }
                break;
            case 4:
                if(mode==0)Poke(p,origin,aim,102,4,1f,col);
                else
                {
                    if(Vector2.DistanceSquared(origin,cursor)<16*16)cursor=PPCombat.Clear(origin,origin+aim*110);
                    PPZone.Spawn(Projectile,hand,cursor,Route,mode);
                    PPArt.Spawn(Projectile,hand,aim,4,0,60);
                }
                break;
            case 5:
                if(mode==5)
                   PPZone.Spawn(Projectile,hand,cursor,Route,mode);
                else if(mode is 1 or 6 or 7 or 9)
                {
                    int cap=mode==9?2:1;
                    var targets=PPCombat.Pick(origin,cursor,mode==9?w.EnemyReach:w.EnemyReach-125,cap,aim,.18f,mode==9);
                    if(targets.Count==0)
                    {
                        if(mode==6)Poke(p,origin,aim,142,3,2.1f,col);
                        else PPHook.Spawn(Projectile,hand,aim,Route,mode,-1);
                    }
                    foreach(var n in targets)
                        PPHook.Spawn(Projectile,hand,(n.Center-hand).SafeNormalize(aim),Route,mode,n.whoAmI);
                    PPArt.Spawn(Projectile,hand,aim,5,0,mode==9?124:76);
                }
                else Poke(p,origin,aim,152,5,1f,col);
                break;
        }
    }
    private void Poke(Player p,Vector2 origin,Vector2 aim,float reach,int cap,float scale,Color color)
    {
        var hits=PPCombat.Line(origin,aim,reach,25,cap);
        PPArt.Spawn(Projectile,Projectile.Center,aim,Route,0,reach*.75f);
        foreach(NPC n in hits)
        {
            PPCombat.Damage(Projectile,n,scale,0,aim);
            PPArt.Spawn(Projectile,n.Center,aim,Route,1,43);
        }
        if(hits.Count>0)PPArt.Sparks(hits[0].Center,color,8,2.1f);
    }
    public override bool PreDraw(ref Color lightColor)
    {
        Player p=Main.player[Projectile.owner];
        if(p.HeldItem.ModItem is not PPWeapon w || w.Route!=Route)return false;
        var (hand,tip,arm)=Pose(p);
        float a=(arm+MathHelper.PiOver2)*p.gravDir;
        int d=p.direction;
        Texture2D tex=ModContent.Request<Texture2D>(w.Texture,AssetRequestMode.ImmediateLoad).Value;
        var (baseWidth,anchor)=Geometry;
        Vector2 grip=tex.Size()*anchor;
        if(d*p.gravDir<0)grip.Y=tex.Height-grip.Y;
        Color c=Color.Lerp(lightColor,Color.White,.55f);
        Main.EntitySpriteDraw(tex,hand-Main.screenPosition,null,c,a,grip,baseWidth/Math.Max(1,tex.Width),
              d*p.gravDir<0?SpriteEffects.FlipVertically:SpriteEffects.None,0);
        var (hit,end)=PPWeapon.Timings(Route,Action);
        if(Age>=hit-8 && Age<hit)
        {
            float wind=(Age-hit+8)/8f;
            CombatLight.Spot(tip,17+19*wind,8+6*wind,a,PPArt.ColorFor(Route),wind*.64f);
            PPArt.Tex("sweep",Route,tip,a,28+wind*16,PPArt.ColorFor(Route,Action>=4) with {A=0},wind*.38f);
        }
        return false;
    }
}
