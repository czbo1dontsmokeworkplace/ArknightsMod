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
        if(Main.dedServ)return;
        for(int i=0;i<count;i++)
        {
            Vector2 v=Main.rand.NextVector2CircularEdge(speed,speed)*Main.rand.NextFloat(.48f,1.22f);
            Dust d=Dust.NewDustPerfect(pos+Main.rand.NextVector2Circular(5,5),DustID.WhiteTorch,v,155,col,Main.rand.NextFloat(.65f,1.15f));
            d.noGravity=true;d.fadeIn=.5f;
        }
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
    public override bool PreDraw(ref Color lightColor)
    {
        int route=(int)Projectile.ai[0],style=(int)Projectile.ai[1];
        float r=Math.Clamp(Projectile.ai[2],8,180),f=1-Projectile.timeLeft/30f, a=Projectile.velocity.ToRotation();
        float dim=(1-f)*(1-f),exp=MathHelper.SmoothStep(0,1,f);
        Vector2 axis=Projectile.velocity.SafeNormalize(Vector2.UnitX),at=Projectile.Center;
        Color c=PPArt.ColorFor(route,style>=2); c.A=0;
        Color w=new Color(252,246,235,0);
        float phase=1-dim;
        if(style!=0)
        {
            float size=(style==2?1.28f:1f)*Math.Clamp(r*.62f,20,65);
            Vector2 side=new(-axis.Y,axis.X);
            switch(route)
            {
                case 0:
                    for(int i=0;i<2;i++)
                        CombatLight.Arc(at+axis*(phase*size-i*8),a,size*.28f,size*(.42f+phase),-1.46f,2.92f,7-i*3,c,dim*.88f);
                    break;
                case 1:
                    for(int j=-2;j<=2;j++)
                    {
                        Vector2 ray=axis.RotatedBy(j*.22f);
                        CombatLight.Beam(at+ray*phase*18,at+ray*size*(1.1f+phase),j==0?6:3,c,dim*.82f);
                    }
                    break;
                case 2:
                    for(int j=-3;j<=3;j++)
                    {
                        float depth=size*(.4f+.88f*phase);
                        Vector2 drop=at+axis*(depth*MathF.Cos(j*.43f))+side*(j*depth*.41f)+Vector2.UnitY*phase*phase*12;
                        CombatLight.Spot(drop,17,5,a+j*.41f,Color.Cyan,dim*.84f);
                    }
                    break;
                case 3:
                    for(int j=0;j<3;j++)
                        CombatLight.Arc(at,a+j*2.0944f,size*(.7f+phase),size*.46f,-1.2f,2.2f,4,c,dim*.72f);
                    break;
                case 4:
                    for(int j=-1;j<=1;j+=2)
                    {
                        Vector2 corner=at+side*j*size*.64f;
                        CombatLight.Beam(at-axis*size*.5f,corner,3,c,dim);
                        CombatLight.Beam(corner,at+axis*size*.5f,3,Color.White,dim);
                    }
                    break;
                case 5:
                    CombatLight.Arc(at,a+.53f,size*(.65f+phase),size*.6f,phase*4,4.8f,10,c,dim*.74f);
                    break;
            }
            CombatLight.Glint(at,a+.35f,size*.95f,c,dim*.85f);
        }
        if(style==0)
        {
            Vector2 crest=at+axis*r*(.12f+.39f*exp);
            PPArt.Tex("sweep",route,crest,a,r*(.46f+.62f*exp),c,dim*.79f);
            if(route==0)
            {
                PPArt.Arc(at,a,r*(.37f+.58f*exp),.76f,-.65f,1.3f,c*dim*.65f,2.9f);
                PPArt.Arc(at+axis*7,a,r*(.29f+.48f*exp),.68f,-.53f,1.04f,w*dim*.54f,1.45f);
            }
            else if(route==1)
            {
                for(int i=-2;i<=2;i++)
                {
                    Vector2 dir=axis.RotatedBy(i*.20f);
                    PPArt.Line(at+dir*r*.09f,at+dir*r*(.34f+.37f*exp),i==0?w*dim*.92f:c*dim*.52f, i==0?2.9f:1.5f);
                }
            }
            else
            {
                PPArt.Arc(at,a,r*(.4f+.43f*exp),route>=3?.45f:.62f,-.75f,1.45f,c*dim*.85f,2.15f);
                PPArt.Line(at+axis*5,crest+axis*r*.15f,w*dim*.4f,1.65f);
            }
        }
        else
        {
            float size=r*(.42f+.63f*exp);
            if (route==0)
            {
                // Keep the native hit-glint local, then grow only transparent directional petals.
                PPArt.Tex("burst",0,at,a,size*.26f,PPArt.ColorFor(0,true),dim*.40f);
                int petals=style==2?7:4;
                for(int j=0;j<petals;j++)
                {
                    float heading=a+MathHelper.Lerp(-1.38f,1.38f,j/(float)(petals-1));
                    Vector2 ray=heading.ToRotationVector2();
                    float r0=size*(.22f+.13f*exp),r1=size*(.36f+.26f*exp);
                    PPArt.Line(at+ray*r0,at+ray*r1,c*(dim*.56f),style==2?2.8f:1.5f);
                    PPArt.Line(at+ray*(r0+2f),at+ray*MathHelper.Lerp(r0,r1,.76f),w*(dim*.52f),1.1f);
                }
            }
            else
            {
                PPArt.Tex("burst",route,at,a+.25f*exp,size*(style==2?1.25f:1f),c,dim*.82f);
            }
            if(route==2)PPArt.Arc(at,a,size*.62f,.57f,-.4f,MathHelper.TwoPi,c*dim*.47f,style==2?2.8f:1.55f);
            if(style==2 && route==0)
            {
                PPArt.Arc(at+axis*6,a,size*.77f,.57f,.4f,MathHelper.TwoPi,w*dim*.59f,1.45f);
                for(int i=0;i<5;i++)
                {
                    Vector2 d=(MathHelper.TwoPi*i/5f+a).ToRotationVector2();
                    PPArt.Line(at+d*size*.2f,at+d*size*.65f,w*dim*.33f,1);
                }
            }
        }
        return false;
    }
}
