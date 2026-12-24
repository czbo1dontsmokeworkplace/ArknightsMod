using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ModLoader;
using Terraria.DataStructures;
using ArknightsMod.Content.Projectiles.Caster.Gitano;
using ArknightsMod.Content.Projectiles.Caster.Skyfire;
using ArknightsMod.Content.Projectiles.Caster.Leonhardt;

namespace ArknightsMod.Content.Projectiles.Caster.SpreadArts;

// ai[0] = 1 Gitano, 2 Leonhardt, 3 Skyfire. No flying projectile or contact hit.
public sealed class DelayedArts : ModProjectile
{
    public override string Texture => "Terraria/Images/MagicPixel";
    public override void SetDefaults()
    {
        Projectile.width=Projectile.height=2;
        Projectile.tileCollide=false;
        Projectile.timeLeft=30;
        Projectile.DamageType=DamageClass.Magic;
    }
    public override bool? CanDamage()=>false;
    public override bool ShouldUpdatePosition()=>false;
    internal static void Place(Player player,IEntitySource source,int kind,int damage,float kb)
    {
        Vector2 point=Vector2.Clamp(Main.MouseWorld,new Vector2(16),new Vector2(Main.maxTilesX*16-16,Main.maxTilesY*16-16));
        int id=Projectile.NewProjectile(source,point,Vector2.Zero,ModContent.ProjectileType<DelayedArts>(),
            damage,kb,player.whoAmI,kind);
        if(Main.projectile.IndexInRange(id))Main.projectile[id].CritChance=player.GetWeaponCrit(player.HeldItem);
    }
    // ai[2] is set only by the delayed normal cast. Independent skill bursts use their own damage.
    internal static int AfterfieldDamage(Projectile burst, float ratio)
        => Math.Max(1, (int)((burst.ai[2] > 0 ? burst.ai[2] : burst.damage) * ratio));

    public override void OnKill(int timeLeft)
    {
        if(timeLeft>0 || !Main.player[Projectile.owner].active) return;
        int kind=(int)Projectile.ai[0];
        if(!Main.dedServ && kind!=2)
            SoundEngine.PlaySound(kind==1?Terraria.ID.SoundID.Item27:Terraria.ID.SoundID.DD2_ExplosiveTrapExplode,Projectile.Center);
        if(Projectile.owner!=Main.myPlayer)return;
        int type=kind switch {1=>ModContent.ProjectileType<GitanoBurst>(),2=>ModContent.ProjectileType<LeonhardtDetonation>(),_=>ModContent.ProjectileType<SkyfireImpact>()};
        // The burst uses the shot damage. Only its afterfield keeps the old scaling and rounding.
        float fieldScale = kind switch { 1 => .7f, 2 => 1.65f, _ => 1.4f };
        int fieldBase = Math.Max(1, (int)(Projectile.damage * fieldScale));
        int id = Projectile.NewProjectile(Projectile.GetSource_Death(), Projectile.Center, Vector2.Zero, type,
            Projectile.damage, Projectile.knockBack, Projectile.owner, kind == 2 ? 1 : 0, ai2: fieldBase);
        if(Main.projectile.IndexInRange(id))Main.projectile[id].CritChance=Projectile.CritChance;
    }
    public override bool PreDraw(ref Color lightColor)
    {
        float f=Projectile.timeLeft/30f;
        Color tint=Projectile.ai[0] switch {1=>ArtsPulse.Azure,2=>ArtsPulse.Gold,_=>ArtsPulse.Flame};
        ArtsPulse.Mask("RuptureRing",Projectile.Center,new Vector2(32+110*f),f,tint,1-.6f*f);
        ArtsPulse.Mask("StarCore",Projectile.Center,new Vector2(55-45*f),-f,tint,1-f);
        return false;
    }

    internal static void Panel(Vector2 c,float age)
    {
        float t=Math.Clamp(age/24,0,1),fade=1-t;
        Color ink=ArtsPulse.Mint;
        Vector2 a=c-new Vector2(240,160),b=c+new Vector2(240,160);
        Vector2 tr=new(b.X,a.Y),bl=new(a.X,b.Y);
        ArtsPulse.Line(a,tr,3,ink,fade); ArtsPulse.Line(tr,b,3,ink,fade);
        ArtsPulse.Line(b,bl,3,ink,fade); ArtsPulse.Line(bl,a,3,ink,fade);
        StrikeLight.Halo(c,375,ink,fade*.4f);
        for(int corner=-1;corner<=1;corner+=2)
            for(int side=-1;side<=1;side+=2)
                StrikeLight.Star(c+new Vector2(240*corner,160*side),31,t,ink,fade);
        for(int i=0;i<36;i++)
        {
            float x=(i*137%431)-215;
            float progress=Math.Clamp(1.4f*t-(i%4)*.08f,0,1);
            Vector2 vel=new(MathF.Sin(i)*50,-(170+i*37%177));
            Vector2 root=c+new Vector2(x,124-(i*73%170));
            Vector2 pos=root+vel*progress+Vector2.UnitY*progress*progress*66;
            Color tint=Color.Lerp(ArtsPulse.Gold,ArtsPulse.Mint,progress);
            StrikeLight.Ray(pos-vel*.18f,vel.ToRotation(),vel.Length()*.53f,5,tint,fade);
            StrikeLight.Ring(root,17+15*progress,0,.35f,tint,fade);
            StrikeLight.Star(pos,19,i,tint,fade);
            if(progress>.54f)
                for(int j=0;j<5;j++)
                {
                    Vector2 ray=(j*1.25664f+i).ToRotationVector2();
                    ArtsPulse.Line(pos+ray*(progress-.54f)*52,pos+ray*(progress-.54f)*87,2,tint,fade);
                }
        }
    }
}
