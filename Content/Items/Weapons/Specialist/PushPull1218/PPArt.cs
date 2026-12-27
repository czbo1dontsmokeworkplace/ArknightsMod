using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Items.Weapons.Specialist.PushPull1218;

internal static class PPArt
{
    private const string Base="ArknightsMod/Assets/Weapons1218/PushPull/";
    private const string SoundPath="ArknightsMod/Sounds/Weapons1218/";
    private static readonly string[] Keys={"panda","forcer","weedy","slchan","snsant","glady"};
    internal static Color ColorFor(int route,bool heavy=false) => route switch
    {
        0=> heavy ? new Color(255,201,122) : new Color(218,196,156),
        1=> heavy ? new Color(251,230,165) : new Color(236,221,199),
        2=> heavy ? new Color(144,246,255) : new Color(97,215,215),
        3=> heavy ? new Color(166,224,255) : new Color(228,233,248),
        4=> heavy ? new Color(252,225,103) : new Color(221,194,117),
        _=> heavy ? new Color(107,190,254) : new Color(150,218,244)
    };
    internal static void Audio(string cue,Vector2 pos,SoundStyle fallback,float scale=1)
    {
        if(Main.dedServ)return;
        string path=SoundPath+cue;
        SoundStyle style=ModContent.HasAsset(path)
            ? new SoundStyle(path){Volume=.69f*scale,PitchVariance=.055f,MaxInstances=4}
            : fallback with {Volume=fallback.Volume*.55f*scale,MaxInstances=4};
        SoundEngine.PlaySound(style,pos);
    }
    internal static void Light(Vector2 world,int route,float amount=1f)
    {
        if(!Main.dedServ) Lighting.AddLight(world,ColorFor(route).ToVector3()*amount);
    }
    internal static void Sparks(Vector2 pos,Color col,int count,float speed=3.4f)
    {
        if (!Terraria.Main.dedServ)
            Terraria.Dust.NewDustPerfect(pos, Terraria.ID.DustID.MagicMirror, null, 100, default, 0.85f);
    }
    internal static void Line(Vector2 worldFrom,Vector2 worldTo,Color color,float thickness)
    {
        Vector2 d=worldTo-worldFrom;
        float length = d.Length();
        if(!float.IsFinite(length) || length<.31f || length>970f || !float.IsFinite(thickness) || thickness<=0f)return;
        thickness=Math.Min(12f,thickness);
        Main.EntitySpriteDraw(TextureAssets.MagicPixel.Value,worldFrom-Main.screenPosition,new Rectangle(0,0,1,1), color,
            d.ToRotation(),new Vector2(0,.5f),new Vector2(length,thickness),SpriteEffects.None,0);
    }
    internal static void Arc(Vector2 c,float a,float r,float squash,float phase,float span,Color col,float w,int pieces=16)
    {
        if(!float.IsFinite(r) || !float.IsFinite(squash) || r<=.01f)return;
        r=Math.Min(220,r); squash=Math.Clamp(squash,.12f,1.2f);
        pieces=Math.Clamp(pieces,4,32);
        Vector2 v(float t)=>c+new Vector2(MathF.Cos(t)*r,MathF.Sin(t)*r*squash).RotatedBy(a);
        var p=v(phase);
        for(int i=1;i<=pieces;i++)
        {
            var q=v(phase+span*i/pieces);
            Line(p,q,col,w);p=q;
        }
    }
    internal static void Tex(string kind,int route,Vector2 pos,float angle,float width,Color color,float opacity=1f)
    {
        if (!float.IsFinite(width) || width<=0f || !float.IsFinite(opacity) || opacity<=0f) return;
        width=Math.Min(width,260f);
        // Guard combined energy when a water jet, secondary ring and hit-spark overlap.
        opacity=Math.Min(opacity,color.A==0?.75f:1f);
        string path=Base+Keys[Math.Clamp(route,0,5)]+"_"+kind;
        if(!ModContent.HasAsset(path))return;
        Texture2D tex=ModContent.Request<Texture2D>(path,AssetRequestMode.ImmediateLoad).Value;
        if(tex.Width<=0||tex.Height<=0)return;
        Main.EntitySpriteDraw(tex,pos-Main.screenPosition,null,color*opacity,angle,tex.Size()*.5f,width/Math.Max(tex.Width,tex.Height),SpriteEffects.None,0);
    }
    internal static void Spawn(Projectile p,Vector2 at,Vector2 axis,int route,int effect,float radius)
    {
        if(p.owner!=Main.myPlayer)return;
        Projectile.NewProjectile(p.GetSource_FromThis(),at,axis,ModContent.ProjectileType<PPFx>(),0,0,p.owner,route,effect,radius);
    }
}
public sealed class PPFx:ModProjectile
{
    public override string Texture=>"Terraria/Images/Projectile_"+ProjectileID.Bullet;
    public override void SetDefaults()
    {
        Projectile.width=Projectile.height=2;Projectile.timeLeft=30;Projectile.tileCollide=false;Projectile.ignoreWater=true;
    }
    public override bool? CanDamage()=>false;
    public override bool ShouldUpdatePosition()=>false;
    public override void AI()
    {
        int route=(int)Projectile.ai[0], style=(int)Projectile.ai[1];
        int age=30-Projectile.timeLeft;
        PPArt.Light(Projectile.Center,route,Math.Max(0,(18-age)/24f));
        if (age==1)PPArt.Sparks(Projectile.Center,PPArt.ColorFor(route,style>=2), style>=2?13:style==1?7:5,
            style>=2?4.8f:2.6f);
    }
    public override bool PreDraw(ref Microsoft.Xna.Framework.Color lightColor) => false;
}
