using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Items.Weapons.Supporter.Pramanix;

// A basic chime is a single travelling hit. Domain and skill damage stay independent.
public sealed class BellChime : ModProjectile
{
    public override string Texture => "Terraria/Images/MagicPixel";
    private static readonly Color Ice=new(139,223,255);
    private int Age=>(int)Projectile.localAI[0];
    private bool Echo=>Projectile.ai[0]!=0;
    public override void SetDefaults()
    {
        Projectile.width=Projectile.height=14;
        Projectile.timeLeft=45;
        Projectile.penetrate=1;
        Projectile.friendly=true;
        Projectile.DamageType=DamageClass.Magic;
        Projectile.usesLocalNPCImmunity=true;
        Projectile.localNPCHitCooldown=-1;
    }
    public override bool ShouldUpdatePosition()=>!Echo;
    public override bool? CanDamage()=>Echo?false:null;
    public override void AI()
    {
        Projectile.localAI[0]++;
        if(Echo)
        {
            Projectile.friendly=false;Projectile.tileCollide=false;
            if(Age>15)Projectile.Kill();
            return;
        }
        var player=Main.player[Projectile.owner];
        if(!player.active || player.dead){Projectile.Kill();return;}
        Projectile.rotation=Projectile.velocity.ToRotation();
        if(Age<=14&&player.HeldItem.ModItem is SaintBell)
            player.SetCompositeArmFront(true,Player.CompositeArmStretchAmount.Full,Arm(player));
        Lighting.AddLight(Projectile.Center,.11f,.26f,.38f);
    }
    private float Arm(Player p)=>Projectile.rotation*p.gravDir-MathHelper.PiOver2+
        .51f*MathF.Sin(Age*.38f)*p.direction;
    public override void OnKill(int timeLeft)
    {
        if(Echo||timeLeft<=0||Projectile.owner!=Main.myPlayer)return;
        Projectile.NewProjectile(Projectile.GetSource_FromThis(),Projectile.Center,Vector2.Zero,Type,0,0,Projectile.owner,1);
    }
    public override bool PreDraw(ref Color lightColor)
    {
        Vector2 at=Projectile.Center;
        if(Echo)
        {
            float f=1-Age/16f;
            for(int i=0;i<6;i++)
            {
                float a=i*MathHelper.Pi/3;
                Vector2 ray=a.ToRotationVector2();
                CombatLight.Beam(at+ray*Age,at+ray*(Age+16),3,Ice,f);
                CombatLight.Glint(at+ray*(Age+15),a,11,Ice,f);
            }
            return false;
        }
        Player p=Main.player[Projectile.owner];
        if(Age<=14&&p.HeldItem.ModItem is SaintBell)
        {
            float a=Arm(p);
            Vector2 hand=p.GetFrontHandPosition(Player.CompositeArmStretchAmount.Full,a);
            var tex=TextureAssets.Item[p.HeldItem.type].Value;
            Main.EntitySpriteDraw(tex,hand-Main.screenPosition,null,Color.White,
                a+MathHelper.PiOver2+.6f,tex.Size()*new Vector2(.7f,.25f),.71f,SpriteEffects.None);
        }
        float angle=Projectile.rotation;
        Vector2 axis=angle.ToRotationVector2();
        CombatLight.Beam(at-axis*Math.Min(63,Age*14),at,6,Ice,.6f);
        for(int j=0;j<2;j++)CombatLight.Arc(at-axis*(j*13+4),angle,9,15-j*3,-1.24f,2.48f,3,Ice,.9f,10);
        CombatLight.Glint(at,Age*.12f,22,Ice,.88f);
        return false;
    }
}
