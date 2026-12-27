using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles;

// World-space accents drawn in Terraria's existing projectile pass.
internal static class OperatorStroke
{
    internal static void Line(Vector2 a, Vector2 b, Color tint, float width, float strength=1f)
    {
        Vector2 d=b-a;
        if (strength<=0 || d.LengthSquared()<.01f) return;
        Main.EntitySpriteDraw(TextureAssets.MagicPixel.Value,a-Main.screenPosition,new Rectangle(0,0,1,1),
            new Color(tint.R,tint.G,tint.B,(byte)0)*strength,d.ToRotation(),new Vector2(0,.5f),
            new Vector2(d.Length(),width),SpriteEffects.None);
    }
    internal static void Ring(Vector2 center,float radius,Color color,float opacity,float squash=1)
    {
        var prev=center+Vector2.UnitX*radius;
        for(int i=1;i<=24;i++){
            var next=center+(i*MathHelper.TwoPi/24).ToRotationVector2()*new Vector2(radius,radius*squash);
            Line(prev,next,color,1.8f,opacity);prev=next;
        }
    }
    internal static void Flash(Vector2 center,Color tint,float length=26)
    {
        if(Main.dedServ)return;
        for(int j=0;j<4;j++){
            Vector2 v=(j*MathHelper.PiOver2+.43f).ToRotationVector2();
            for(int i=1;i<=4;i++){
                var d=Dust.NewDustPerfect(center+v*i*length*.21f,DustID.TintableDustLighted,v*(.8f+i*.32f),0,
                    Color.Lerp(Color.White,tint,i*.25f),1.75f-i*.26f);
                d.noGravity=true;d.fadeIn=0;
            }
        }
        Lighting.AddLight(center,tint.ToVector3()*.8f);
    }
    internal static void Prism(Vector2 from,Vector2 to,Color tint,float width,float power)
    {
        Vector2 normal=(to-from).SafeNormalize(Vector2.UnitX).RotatedBy(MathHelper.PiOver2)*width;
        var mid=Vector2.Lerp(from,to,.32f);
        Line(from,to,tint,width*2.7f,power*.13f);
        Line(from,mid+normal,tint,2,power);
        Line(mid+normal,to,tint,1.3f,power);
        Line(from,mid-normal,tint,1.5f,power);
        Line(mid-normal,to,tint,1.2f,power);
        Line(from,to,Color.White,1.4f,power);
    }
}

public sealed class OperatorAreaPulse : ModProjectile
{
    public override string Texture=>"Terraria/Images/MagicPixel";
    private bool Feather=>Projectile.ai[0]==1;
    private float Gravity => Projectile.ai[1] < 0 ? -1 : 1;
    public override void SetDefaults()
    {
        Projectile.width=160;Projectile.height=320;Projectile.timeLeft=26;
        Projectile.friendly=true;Projectile.penetrate=-1;Projectile.tileCollide=false;
        Projectile.ignoreWater=true;Projectile.DamageType=DamageClass.Melee;
        Projectile.usesLocalNPCImmunity=true;Projectile.localNPCHitCooldown=-1;
    }
    public override bool? CanDamage()=>Feather && Projectile.timeLeft>=23 ? null : false;
    public override void AI(){
        if(Main.dedServ||Projectile.timeLeft!=26)return;
        if(Feather)
            for(int i=0;i<42;i++){
                var at=Projectile.Center+new Vector2(Main.rand.NextFloat(-78,78),156*Gravity);
                var dust=Dust.NewDustPerfect(at,DustID.Smoke,new Vector2(Main.rand.NextFloat(-1,1),-Gravity*Main.rand.NextFloat(4,17)),10,Color.Black,1.5f);
                dust.noGravity=true;
            }
    }
    public override bool PreDraw(ref Color lightColor) => false;
}
