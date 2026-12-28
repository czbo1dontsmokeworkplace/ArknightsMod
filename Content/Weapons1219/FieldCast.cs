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


// The held graphic and the projectile share a pose. The release beat is sampled
// from each operator's front Attack track at 30 game ticks per source second.
public sealed class FieldCast : ModProjectile
{
    public override string Texture=>"Terraria/Images/Item_"+ItemID.ThrowingKnife;
    int Family=>(int)Projectile.ai[0];
    int Mode=>(int)Projectile.ai[1];
    int Rank=>(int)Projectile.ai[2];
    int Age=>(int)Projectile.localAI[0];
    int Beat=>Family switch
    {
        0=>Mode==2?24:Mode==1?(int)MathF.Round(15/(1+Ranks.Stat(0,1,Rank,"atk"))):15,
        1=>8,2=>9,3=>10,4=>16,5=>Mode==2 && Age>=17?17:Mode==2 && Age>=6?6:0,_=>Mode==2?6:12
    };
    Vector2 hand;
    Player.CompositeArmStretchAmount reach;
    float angle;
    int facing;
    public override void SetDefaults()
    {
        Projectile.width=Projectile.height=8; Projectile.timeLeft=80;Projectile.tileCollide=false;
        Projectile.ignoreWater=true; Projectile.penetrate=-1;
    }
    public override bool? CanDamage()=>false;
    public override bool ShouldUpdatePosition()=>false;
    public override void AI()
    {
        Player p=Main.player[Projectile.owner];
        if(!p.active || p.dead || p.CCed || p.HeldItem.ModItem is not FieldWeapon held || held.Family!=Family)
        {Projectile.Kill();return;}
        bool throwing=held.Trapper;
        int elapsed=Age-Beat;
        if(elapsed>=(Family==5 && Mode==2?15:throwing?13:Family==6 && Mode==2?11:21))
        {Projectile.Kill();return;}
        Vector2 dir=Projectile.velocity.SafeNormalize(Vector2.UnitX*p.direction);
        facing=dir.X<0?-1:1;
        p.ChangeDir(facing);
        p.heldProj=Projectile.whoAmI;
        float windup=MathHelper.SmoothStep(0,1,Math.Clamp(-elapsed/(float)Math.Max(1,Beat),0,1));
        float returnT=MathHelper.SmoothStep(0,1,Math.Clamp((elapsed-5)/(throwing?8f:16f),0,1));
        float recoil=elapsed<=0?0:MathF.Sin(Math.Min(1,elapsed/10f)*MathHelper.Pi)*MathF.Exp(-elapsed*.14f);
        float tilt=Family switch
        {
            0=>.28f*windup-.32f*recoil+.22f*returnT,
            1 or 2 or 3=>-.95f*windup+.5f*recoil+.58f*returnT,
            4=>.21f*windup-.32f*recoil+.24f*returnT,
            5=>-.47f*recoil+.33f*returnT,
            _=>-1.32f*windup+.51f*recoil+.62f*returnT
        };
        angle=dir.ToRotation()+facing*tilt*p.gravDir;
        float arm=angle*p.gravDir-MathHelper.PiOver2;
        reach=!throwing && Family!=0 && (windup>.64f || recoil>.34f)
            ? Player.CompositeArmStretchAmount.ThreeQuarters : Player.CompositeArmStretchAmount.Full;
        p.SetCompositeArmFront(true,reach,arm);
        if(!throwing)p.SetCompositeArmBack(true,Player.CompositeArmStretchAmount.ThreeQuarters,arm+facing*.36f);
        hand=p.GetFrontHandPosition(reach,arm);
        Projectile.Center=hand;
        if(elapsed==0)Release(p,dir);
        Projectile.localAI[0]++;
    }
    private void Release(Player player,Vector2 dir)
    {
        Vector2 at=hand+dir*(Family switch {4=>30,5=>18,6=>32,0=>12,_=>3});
        if(!Main.dedServ)
        {
            FieldDraw.Burst(at,Family,17,1);
            var sound=Family switch {0=>SoundID.Item92,4=>SoundID.Item11,5=>SoundID.Item95,6=>SoundID.Item8,_=>SoundID.Item1};
            SoundEngine.PlaySound(sound with {Volume=.52f},at);
        }
        if(Projectile.owner!=Main.myPlayer)return;
        Vector2 aim=player.MountedCenter+Projectile.velocity;
        bool flying=player.GetModPlayer<SkyFlight>().Flying;
        int count=(Family,Mode) switch
        {
            (4,2)=>flying?3:2,(6,1)=>2,(6,2)=>(int)Ranks.Stat(6,2,Rank,"max_target"),
            (6,3)=>flying?4:3,_=>1
        };
        Span<int> selected=stackalloc int[5];
        for(int i=0;i<count;i++)
        {
            Vector2 target=aim;
            if(count>1)
            {
                float best=310*310;
                int next=-1;
                foreach(var n in Main.ActiveNPCs)
                {
                    if(!n.noGravity && (Family==4 && i>=2 || Family==6 && Mode==3 && i>=3))continue;
                    if(!FieldDraw.Hostile(n) || selected[..i].Contains(n.whoAmI) || !n.WithinRange(at,940))continue;
                    float d=n.DistanceSQ(aim);
                    // Reserve flying targets for the additional aerial slot.
                    if(n.noGravity && (Family==4 && i<2 || Family==6 && Mode==3 && i<3))d+=1000;
                    if(d>=best)continue;
                    best=d; next=n.whoAmI; target=n.Center;
                }
                if(next<0 && i>0)break;
                selected[i]=next;
            }
            Vector2 delta=target-at;
            if(delta.LengthSquared()<1)delta=dir*2;
            float speed=Family switch {0=>14,1=>16,2=>18,3=>19,4=>24,5=>17,_=>15};
            int steps=Math.Clamp((int)MathF.Ceiling(delta.Length()/speed),1,66);
            Vector2 velocity=Family==0 ? delta/steps-new Vector2(0,.26f*(steps-1)):delta.SafeNormalize(dir)*speed;
            int damage=Family==0 && Mode==2?(int)(Projectile.damage*Ranks.Stat(0,2,Rank,"atk_scale")):Projectile.damage;
            int payload=Rank+100*(Family==0?steps:count>1?selected[i]+1:0);
            Projectile.NewProjectile(Projectile.GetSource_FromThis(),at,velocity,ModContent.ProjectileType<FieldShot>(),
                damage,Projectile.knockBack,Projectile.owner,Family,Mode,payload);
        }
    }
    public override bool PreDraw(ref Color lightColor)
    {
        var p=Main.player[Projectile.owner];
        if(facing==0 || p.heldProj!=Projectile.whoAmI || p.HeldItem.ModItem is not FieldWeapon w || w.Family!=Family)return false;
        Vector2 hand=p.GetFrontHandPosition(reach,angle*p.gravDir-MathHelper.PiOver2);
        int after=Age-1-Beat;
        if(w.Trapper && after>=0)return false;
        Texture2D texture=TextureAssets.Item[p.HeldItem.type].Value;
        bool flip=facing*p.gravDir<0;
        float size=Family switch {0=>30,4=>46,5=>32,6=>41,_=>15};
        var pivot=Family switch {4 or 5=>new Vector2(.22f,.63f),2 or 6=>new Vector2(.16f,.84f),_=>new Vector2(.5f,.5f)};
        float offset=Family is 2 or 6?MathHelper.PiOver4:0;
        if(flip)pivot.Y=1-pivot.Y;
        Main.EntitySpriteDraw(texture,hand-Main.screenPosition,null,Color.Lerp(lightColor,Color.White,.55f),
            angle+offset*facing*p.gravDir,texture.Size()*pivot,size/Math.Max(texture.Width,texture.Height),
            flip?SpriteEffects.FlipVertically:SpriteEffects.None);
        if(after is >=0 and <6)
            CombatLight.Glint(hand+angle.ToRotationVector2()*(size*.65f),angle,38,FieldDraw.Hue(Family),1-after/6f);
        return false;
    }
}
