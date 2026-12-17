using System;
using System.Collections.Generic;
using ArknightsMod.Common.VisualEffects;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.Graphics.Renderers;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.Sniper.BowAmmoPorts;

// Native equivalents of RR StarblightSootArrowPROJ/Spark and DivineGeodeArrowPROJ/EXP.
// Source textures are bundled here, so neither RR nor Calamity is loaded at runtime.
internal static class ConvertedArrowArt
{
    internal const string Root = "ArknightsMod/Content/Projectiles/Sniper/BowAmmoPorts/Art/";
    internal static readonly Color[] Soot =
    [
        new(206, 175, 108), new(142, 176, 101),
        new(231, 225, 183), new(171, 126, 72)
    ];
    internal static readonly Color Geode = new(189, 183, 107);
    internal static Color RandomSoot() => Soot[Main.rand.Next(Soot.Length)];
    internal static void DrawSprite(Projectile p,Texture2D tex,Color color)
    {
        tex=EffectAlphaMasks.ForAlphaBlend(tex);
        Vector2 pivot=tex.Size()*.5f;
        for(int i=p.oldPos.Length-1;i>=1;i--)
        {
            if(p.oldPos[i]==Vector2.Zero)continue;
            // RR uses Calamity afterimage mode 1: compounded opacity, current rotation.
            float alpha=1f;
            for(int k=1;k<=i;k++) alpha*=(p.oldPos.Length-k)/(p.oldPos.Length*1.5f);
            Main.EntitySpriteDraw(tex,p.oldPos[i]+p.Size*.5f-Main.screenPosition+new Vector2(0,p.gfxOffY),null,
                color*alpha,p.rotation,pivot,p.scale,SpriteEffects.None);
        }
        Main.EntitySpriteDraw(tex,p.Center-Main.screenPosition,null,color,p.rotation,pivot,p.scale,SpriteEffects.None);
    }
    internal static Dust Mote(Vector2 at, Vector2 velocity, Color color, float scale, int id=DustID.TintableDustLighted)
    {
        Dust d=Dust.NewDustPerfect(at,id,velocity,0,color,scale);
        d.noGravity=true;return d;
    }
}

public abstract class ConvertedArcherArrow : ModProjectile
{
    public override void SetStaticDefaults()
    {
        ProjectileID.Sets.TrailCacheLength[Type]=10;
        ProjectileID.Sets.TrailingMode[Type]=1;
    }
    public override void SetDefaults()
    {
        Projectile.width=11; Projectile.height=24;
        Projectile.friendly=true; Projectile.tileCollide=true;
        Projectile.DamageType=DamageClass.Ranged; Projectile.arrow=true; Projectile.noDropItem=true;
        Projectile.penetrate=1; Projectile.ignoreWater=true; Projectile.extraUpdates=1;
        Projectile.timeLeft=600; Projectile.usesLocalNPCImmunity=true; Projectile.localNPCHitCooldown=14;
    }
    public override bool PreDraw(ref Color lightColor)
    {
        ConvertedArrowArt.DrawSprite(Projectile,TextureAssets.Projectile[Type].Value,Color.Lerp(lightColor,Color.White,.47f));
        return false;
    }
    protected void UpdateHeading()=>Projectile.rotation=Projectile.velocity.ToRotation()+MathHelper.PiOver2+MathHelper.Pi;
}

public sealed class MeteorSootArrow : ConvertedArcherArrow
{
    public override string Texture=>ConvertedArrowArt.Root+"SootArrow";
    public override void AI()
    {
        UpdateHeading();
        if (!Main.dedServ) Lighting.AddLight(Projectile.Center,.03f,.15f,.075f);
    }
    public override void OnHitNPC(NPC target,NPC.HitInfo hit,int damageDone)
    {
        if (!Main.dedServ && !Projectile.GetGlobalProjectile<ArcherWake>().IsEmerald)
            OperatorStroke.Flash(target.Hitbox.ClosestPointInRect(Projectile.Center),Color.Goldenrod,12);
    }
}

public sealed class ArchettoGeodeArrow : ConvertedArcherArrow
{
    private bool impacted;
    public override string Texture=>ConvertedArrowArt.Root+"GeodeArrow";
    public override void AI()
    {
        UpdateHeading();
        if(Main.dedServ)return;
        Lighting.AddLight(Projectile.Center,ConvertedArrowArt.Geode.ToVector3()*.55f);
        if(Projectile.localAI[0]==0f)
            for(int n=0;n<6;n++)
                ConvertedArrowArt.Mote(Projectile.Center,Projectile.velocity.RotatedByRandom(.4f)*Main.rand.NextFloat(.3f,1.6f),
                    ConvertedArrowArt.Geode,Main.rand.NextFloat(1.6f,2.5f),DustID.GoldFlame);
        if(Projectile.numUpdates%3==0)
        {
            float size=1.2f+MathHelper.Clamp(Projectile.localAI[0]*.005f,0f,2f);
            GeodeSparks.Emit(Projectile.Center,Projectile.velocity,size);
        }
        Projectile.localAI[0]++;
    }
    private void Impact(Vector2 velocity)
    {
        if(impacted || Main.myPlayer!=Projectile.owner)return;
        impacted=true;
        Projectile.NewProjectile(Projectile.GetSource_FromThis(),Projectile.Center,Vector2.Zero,
            ModContent.ProjectileType<ArchettoGeodeBlast>(),Math.Max(1,(int)(Projectile.damage*.40f)),
            Projectile.knockBack,Projectile.owner,velocity.X,velocity.Y);
    }
    public override void OnHitNPC(NPC target,NPC.HitInfo hit,int damageDone)=>Impact(Projectile.velocity);
    public override bool OnTileCollide(Vector2 oldVelocity)
    {
        if(!Main.dedServ)
        {
            Collision.HitTiles(Projectile.position,Projectile.velocity,Projectile.width,Projectile.height);
            SoundEngine.PlaySound(SoundID.Dig,Projectile.position);
        }
        Impact(oldVelocity);
        return true;
    }
}

public sealed class ArchettoGeodeBlast : ModProjectile
{
    private const int Life=30, HitFrames=2;
    private int Age=>Life-Projectile.timeLeft;
    public override string Texture=>ConvertedArrowArt.Root+"GeodeSpark";
    public override void SetStaticDefaults()=>ProjectileID.Sets.DrawScreenCheckFluff[Type]=170;
    public override void SetDefaults()
    {
        Projectile.width=Projectile.height=150; Projectile.friendly=true; Projectile.tileCollide=false;
        Projectile.penetrate=-1; Projectile.timeLeft=Life; Projectile.DamageType=DamageClass.Ranged;
        Projectile.usesLocalNPCImmunity=true; Projectile.localNPCHitCooldown=15;
    }
    public override bool ShouldUpdatePosition()=>false;
    public override bool? CanDamage()=>Age<HitFrames?null:false;
    public override void AI()
    {
        if(Main.dedServ)return;
        Lighting.AddLight(Projectile.Center,Color.Khaki.ToVector3()*MathHelper.Clamp(1f-Age/(float)Life,0,1f));
        if(Projectile.localAI[0]++!=0f)return;
        SoundEngine.PlaySound(SoundID.Item14,Projectile.Center);
        Vector2 incoming = new Vector2(Projectile.ai[0], Projectile.ai[1]).SafeNormalize(Vector2.UnitX);
        for (int i = 0; i < 10; i++)
        {
            Vector2 velocity = incoming.RotatedByRandom(1.4f) * Main.rand.NextFloat(1.5f, 5f);
            ConvertedArrowArt.Mote(Projectile.Center, velocity, Color.LightYellow,
                Main.rand.NextFloat(.65f, 1.1f), DustID.GoldFlame);
        }
    }
    public override bool PreDraw(ref Color lightColor)
    {
        Texture2D tex = EffectAlphaMasks.ForAlphaBlend(TextureAssets.Projectile[Type].Value);
        Vector2 center = Projectile.Center - Main.screenPosition;
        float angle = new Vector2(Projectile.ai[0], Projectile.ai[1]).ToRotation();
        float fade = 1f - Age / (float)Life;
        float spread = 1f - fade * fade * fade;
        // Directional crystal fragments follow the incoming arrow. The 150 px damage area
        // and its two hit frames remain independent of the short-lived optical flash.
        void Glint(Vector2 at, float tilt, Vector2 size, Color color) =>
            Main.EntitySpriteDraw(tex, at, null, color, tilt, tex.Size() * .5f, size, SpriteEffects.None);
        var gold = new Color(255, 193, 82, 0);
        var white = new Color(255, 249, 207, 0);
        Glint(center, angle + MathHelper.PiOver2, new Vector2(1.2f, 2.15f) * fade, gold * (fade * fade));
        Glint(center, angle, new Vector2(.66f, 1.48f) * fade, white * (fade * fade));
        for (int i = 0; i < 9; i++)
        {
            float tilt = angle + (i - 4) * .42f + .13f * MathF.Sin(7f * i + Projectile.identity);
            float distance = MathHelper.Lerp(10f, i % 2 == 0 ? 57f : 35f, spread);
            Vector2 at = center + tilt.ToRotationVector2() * distance;
            Glint(at, tilt + MathHelper.PiOver2, new Vector2(.35f, .95f) * fade, (i % 2 == 0 ? gold : white) * fade);
        }
        return false;
    }
}

internal sealed class GeodeSparks : ModSystem
{
    private const int Limit=1024;
    private static readonly List<Spark> Active=new();
    private struct Spark{internal Vector2 Position,Velocity;internal float Size;internal int Age;}
    internal static void Emit(Vector2 position,Vector2 velocity,float scale)
    {
        if(Main.dedServ||Active.Count>=Limit)return;
        Active.Add(new Spark{Position=position,Velocity=velocity,Size=scale});
    }
    public override void PostUpdateEverything()
    {
        if(Main.dedServ)return;
        for(int i=Active.Count-1;i>=0;i--)
        {
            Spark s=Active[i];
            if(++s.Age>=7){Active[i]=Active[^1];Active.RemoveAt(Active.Count-1);continue;}
            s.Size*=.95f;s.Velocity*=.95f;s.Position+=s.Velocity;
            Active[i]=s;
        }
    }
    public override void PostDrawTiles()
    {
        if(Main.dedServ||Active.Count==0)return;
        Texture2D tex=ModContent.Request<Texture2D>(ConvertedArrowArt.Root+"GeodeSpark",AssetRequestMode.ImmediateLoad).Value;
        var batch=Main.spriteBatch;
        batch.Begin(SpriteSortMode.Deferred,BlendState.Additive,Main.DefaultSamplerState,
            DepthStencilState.None,RasterizerState.CullNone,null,Main.GameViewMatrix.TransformationMatrix);
        foreach(Spark s in Active)
        {
            float fade=1f-MathF.Pow(s.Age/7f,3f);
            Vector2 scale=new Vector2(.5f,1.6f)*s.Size;
            Color col=ConvertedArrowArt.Geode*fade;
            Vector2 at=s.Position-Main.screenPosition;float theta=s.Velocity.ToRotation()+MathHelper.PiOver2;
            batch.Draw(tex,at,null,col,theta,tex.Size()*.5f,scale,SpriteEffects.None,0);
            batch.Draw(tex,at,null,col,theta,tex.Size()*.5f,scale*new Vector2(.45f,1f),SpriteEffects.None,0);
        }
        batch.End();
    }
    public override void OnWorldUnload()=>Active.Clear();
    public override void Unload()=>Active.Clear();
}
