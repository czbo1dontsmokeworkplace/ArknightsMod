using Microsoft.Xna.Framework;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.Sniper.Artillery;

// The launch velocity and gravity are fixed on release. No live cursor or sky transfer.
public abstract class GrenadeFlight : ModProjectile
{
    public override string Texture => $"Terraria/Images/Projectile_{ProjectileID.RocketI}";
    protected abstract Color Edge { get; }
    protected abstract void Explode(int damage);
    public override void SetStaticDefaults()
    {
        ProjectileID.Sets.TrailCacheLength[Type]=14;
        ProjectileID.Sets.TrailingMode[Type]=2;
    }
    public override void SetDefaults()
    {
        Projectile.width=Projectile.height=14;
        Projectile.timeLeft=180;
        Projectile.ignoreWater=true;
        Projectile.tileCollide=false;
        Projectile.DamageType=DamageClass.Ranged;
    }
    public override bool? CanDamage()=>false;
    public override void AI()
    {
        Projectile.velocity.Y+=Projectile.ai[0];
        Projectile.rotation=Projectile.velocity.ToRotation()+MathHelper.PiOver2;
        if (Projectile.owner==Main.myPlayer)
        {
            // Angle is fixed on release. Use the launch distance as a fuse, never a horizontal detonation plane.
            if (Projectile.ai[1]>0 && ++Projectile.localAI[0]>=Projectile.ai[1] && Projectile.velocity.Y*Projectile.ai[0]>=0) {Projectile.Kill();return;}
            foreach(NPC npc in Main.ActiveNPCs)
            {
                if(!npc.CanBeChasedBy(Projectile)) continue;
                float hit=0;
                if(!Projectile.Hitbox.Intersects(npc.Hitbox) && !Collision.CheckAABBvLineCollision(npc.position,npc.Size,
                    Projectile.Center,Projectile.Center+Projectile.velocity,14,ref hit)) continue;
                Projectile.Kill(); return;
            }
        }
        if(!Main.dedServ) ArtilleryFlightVisuals.Emit(Projectile,Edge,Color.LightGoldenrodYellow);
    }
    public override void OnKill(int timeLeft)
    {
        if(Projectile.owner==Main.myPlayer)
            Explode(System.Math.Max(1,(int)System.MathF.Round(Projectile.damage*(Projectile.velocity.Y*Projectile.ai[0]>0?1.25f:1f))));
    }
    public override bool PreDraw(ref Color lightColor)
    {
        ArtilleryFlightVisuals.Draw(Projectile,Edge,Color.LightGoldenrodYellow,18);
        for(int i=1;i<Projectile.oldPos.Length;i++)
        {
            Vector2 prev=Projectile.oldPos[i-1], next=Projectile.oldPos[i];
            if(prev==Vector2.Zero || next==Vector2.Zero) break;
            float fade=1-i/(float)Projectile.oldPos.Length;
            ArtsPulse.Line(prev+Projectile.Size*.5f,next+Projectile.Size*.5f,7*fade,Edge,fade*.73f,true);
            ArtsPulse.Line(prev+Projectile.Size*.5f,next+Projectile.Size*.5f,2*fade,Color.LightGoldenrodYellow,fade);
        }
        StrikeLight.Halo(Projectile.Center,43,Edge,.9f);
        var texture=TextureAssets.Projectile[ProjectileID.RocketI].Value;
        Main.EntitySpriteDraw(texture,Projectile.Center-Main.screenPosition,null,lightColor,Projectile.rotation,texture.Size()/2,1f,0);
        return false;
    }
}
