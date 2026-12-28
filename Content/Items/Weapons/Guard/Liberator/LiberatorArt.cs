using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Items.Weapons.Guard.Liberator;

internal static partial class LiberatorArt
{
    private const string ArtRoot="ArknightsMod/Content/Items/Weapons/Guard/Liberator/Art/";
    private const string SoundRoot="ArknightsMod/Sounds/Weapons1218/";
    internal static string Asset(string shortName)=>ArtRoot+shortName;
    internal static string Style(LiberatorKind k)=>k switch{LiberatorKind.Tequila=>"Tequila",LiberatorKind.Mlynar=>"Mlynar",_=>"Leizi"};
    internal static Color ColorOf(LiberatorKind k)=>k switch{LiberatorKind.Tequila=>new(253,195,82),LiberatorKind.Mlynar=>new(255,210,131),_=>new(172,217,255)};
    private static readonly Color Azure=new(102,182,250), Gold=new(255,185,59), White=new(255,248,218);
    private static Texture2D T(string key)=>ModContent.Request<Texture2D>(Asset(key),AssetRequestMode.ImmediateLoad).Value;
    private static Color Glow(Color color,float a)=>new Color(new Vector4(color.R/255f*a,color.G/255f*a,color.B/255f*a,0f));
    internal static void Snd(Vector2 where,string clip,float volume=.7f)
    {
        if(Main.dedServ)return;
        SoundEngine.PlaySound(new SoundStyle(SoundRoot+clip) {Volume=volume,MaxInstances=4,SoundLimitBehavior=SoundLimitBehavior.IgnoreNew },where);
    }
    private static void Img(string key,Vector2 point,Vector2 size,float angle,Color color,SpriteEffects fx=SpriteEffects.None)
    {
        if(Main.dedServ||size.X<=0||size.Y<=0)return;
        var t=T(key);
        Main.EntitySpriteDraw(t,point-Main.screenPosition,null,color,angle,t.Size()*.5f,size/t.Size(),fx);
    }
    private static void Ray(Vector2 a,Vector2 b,float width,Color color)
    {
        Vector2 d=b-a;if(d.LengthSquared()<.01f)return;
        Main.EntitySpriteDraw(TextureAssets.MagicPixel.Value,a-Main.screenPosition,new Rectangle(0,0,1,1),
            color,d.ToRotation(),new Vector2(0,.5f),new Vector2(d.Length(),width),SpriteEffects.None);
    }
    internal static void Wisp(Vector2 at,LiberatorKind k,int count,float speed)
    {
        if(Main.dedServ||!at.WithinRange(Main.screenPosition+new Vector2(Main.screenWidth/2,Main.screenHeight/2),Math.Max(Main.screenWidth,Main.screenHeight)))return;
        Color c=ColorOf(k);
        for(int i=0;i<count;i++)
        {
            Vector2 v=Main.rand.NextVector2CircularEdge(1,1)*(speed*(.42f+Main.rand.NextFloat()));
            var d=Dust.NewDustPerfect(at, k==LiberatorKind.Leizi?DustID.Electric:DustID.GoldFlame,v,155,c,Main.rand.NextFloat(.65f,1.15f));
            d.noGravity=true;
        }
    }
    internal static void Activate(Player p,LiberatorKind k,int mode,bool power)
    {
        if(Main.dedServ)return;
        if(k==LiberatorKind.Leizi)Snd(p.Center,mode==1?"p_skill_lzxqlkl_d":mode==2?"p_skill_lzxqlkl_h":"p_skill_lzxqlkl_s");
        else if(k==LiberatorKind.Tequila)Snd(p.Center,"p_skill_goldswordcold",.76f);
        if(k==LiberatorKind.Leizi)Wisp(p.Center,k,10,3);
    }
    internal static void SwingSound(LiberatorKind k,int mode,Vector2 at,bool doubleStrike)
    {
        if(k==LiberatorKind.Tequila){if(mode==2)Snd(at,"p_imp_goldsword_s",.44f);return;}
        if(k==LiberatorKind.Mlynar){if(mode==2||mode==3)Snd(at,mode==2?"p_imp_loyalsword_d":"p_imp_loyalsword_h",doubleStrike?.54f:.73f);return;}
        Snd(at,mode==1?"p_atk_lzxqlkl_d1":mode==2?"p_atk_lzxqlkl_h2":"p_atk_lzxqlkl_s");
    }
    internal static void HitSound(LiberatorKind k,int mode,Vector2 at)
    {
        if(k==LiberatorKind.Tequila)Snd(at,mode==1?"p_imp_goldsword_h":"p_imp_goldsword_s",.62f);
        else if(k==LiberatorKind.Mlynar){if(mode==1)Snd(at,"p_imp_loyalsword_n",.64f);}
        else Snd(at,mode==2?"p_imp_lzxqlkl_h":"p_imp_lzxqlkl_n",.58f);
    }
    private static void LeiziBlade(Vector2 origin,float direction,Color light)
    {
        var t=T("LeiziBlade");
        Main.EntitySpriteDraw(t,origin-Main.screenPosition,null,Color.Lerp(light,Color.White,.54f),
            direction-MathHelper.PiOver2,new Vector2(.49f,.11f)*t.Size(),.70f,SpriteEffects.None);
    }
    internal static void Held(Player p,LiberatorKind k,int mode,int elapsed,Color light)
    {
        if(k!=LiberatorKind.Leizi)
        {
            DrawStance(p,k,mode,elapsed,light);
            return;
        }
        float ready=ReadyArm(p,k,mode,elapsed);
        Vector2 pos=mode==0?p.MountedCenter+new Vector2(p.direction*8,3*p.gravDir):
            p.GetFrontHandPosition(Player.CompositeArmStretchAmount.Full,ready*p.gravDir-MathHelper.PiOver2);
        LeiziBlade(pos,mode==0?(MathHelper.PiOver2+1.23f*p.direction)*p.gravDir:ready,light);
        if(mode==0||Main.dedServ)return;
        var c=ColorOf(k);
        float u=(Main.GameUpdateCount%120)/120f;
        Img("Leizi_leizi2_09_Feather",p.Bottom-new Vector2(0,5),new(58,55),0,c*.48f);
        Img("Leizi_leizi2_01",p.Center+new Vector2(-16*p.direction,-27-MathF.Sin(u*6.28f)*5),new(16,22),0,White*.46f);
        Lighting.AddLight(p.Center,c.ToVector3()*.30f);
    }
    internal static void Readout(Player p,LiberatorKind k,LiberatorPlayer st)
    {
        if(Main.dedServ||Main.hideUI||Main.playerInventory)return;
        var shared=p.GetModPlayer<global::ArknightsMod.Players.WeaponPlayer>();
        if(shared.CurrentSkill==null)return;
        var z=p.Top-new Vector2(22,14);Color c=ColorOf(k);
        float f=st.Mode==0?st.Stance:st.SkillProgress;
        Ray(z,z+Vector2.UnitX*44,3,new Color(22,20,26)*.76f);
        Ray(z,z+Vector2.UnitX*(44*Math.Clamp(f,0,1)),2,c*.87f);
        if(st.Mode!=0)return;
        z.Y+=5;
        float max=Math.Max(1,shared.CurrentSkill.CurrentLevelData.MaxStack);
        float progress=(shared.StockCount+Math.Clamp(shared.SkillCharge/(float)Math.Max(1,shared.SkillChargeMax),0,1))/max;
        Ray(z,z+Vector2.UnitX*44,3,new Color(22,20,26)*.76f);
        Ray(z,z+Vector2.UnitX*(44*Math.Clamp(progress,0,1)),2,Azure*.85f);
        for(int i=1;i<max;i++)Ray(z+new Vector2(44*i/max,-2),z+new Vector2(44*i/max,2),1,White*.75f);
    }
    internal static float ArmDirection(Player p,LiberatorKind kind,int mode,int age,Vector2 aim)
    {
        if(kind!=LiberatorKind.Leizi)
            return SwingPose(p,kind,mode,age,aim).Arm;
        if(mode!=1)
        {
            int hit=LiberatorRules.Contact(kind,mode);
            float theta=MathHelper.Lerp(-.48f,-1.47f,Ease(0,hit-6,age));
            theta+=2.94f*Ease(hit-6,hit+6,age);
            return aim.ToRotation()+MathHelper.Lerp(theta,-.48f,Ease(hit+7,LiberatorRules.Cadence(kind,mode),age))*p.direction;
        }
        // Raise the hilt, plant the point on the contact beat, then take the blade to the side.
        float lift=MathHelper.SmoothStep(0,1,Math.Clamp(age/11f,0,1));
        float plant=MathHelper.SmoothStep(0,1,Math.Clamp((age-12)/6f,0,1));
        float withdraw=MathHelper.SmoothStep(0,1,Math.Clamp((age-21)/9f,0,1));
        float a=-.36f-.82f*lift+.83f*plant+.94f*withdraw;
        return new Vector2(MathF.Cos(a)*p.direction,MathF.Sin(a)*p.gravDir).ToRotation();
    }
    internal static void Slash(Player p,LiberatorKind kind,int mode,int age,Vector2 aim,Color light)
    {
        if(kind!=LiberatorKind.Leizi)
        {
            DrawSwordSwing(p,kind,mode,age,aim,light);
            return;
        }
        float theta=ArmDirection(p,kind,mode,age,aim);
        var hand=p.GetFrontHandPosition(Player.CompositeArmStretchAmount.Full,theta*p.gravDir-MathHelper.PiOver2);
        int first=LiberatorRules.Contact(kind,mode);
        int time=age-first;
        float fx=LiberatorRules.Reach(kind,mode);
        Color c=ColorOf(kind);
        float facing=p.direction;
        bool plant=mode==1;
        if(!plant && time is >=-4 and <=13)
        {
            float prog=Math.Clamp((time+5)/11f,0,1),power=MathF.Sin(Math.Clamp((time+5)/19f,0,1)*MathHelper.Pi);
            const float radi=62;
            float over=(prog-.5f)*2.52f;
            CombatLight.Arc(p.MountedCenter,aim.ToRotation(),radi,radi,-1.35f*facing,(1.35f+over)*facing,17,c,.49f*power);
            CombatLight.Arc(p.MountedCenter,aim.ToRotation(),radi,radi,-1.35f*facing,(1.35f+over)*facing,3,White,.89f*power);
        }
        if(plant)
        {
            float withdraw=MathHelper.SmoothStep(0,1,Math.Clamp((time-3)/9f,0,1));
            float blade=(MathHelper.PiOver2+.91f*withdraw*p.direction)*p.gravDir;
            LeiziBlade(hand,blade,light);
            if(time>=0)
            {
                Vector2 strike=new(hand.X,p.MountedCenter.Y+20*p.gravDir);
                float u=Math.Clamp(time/12f,0,1);
                CombatLight.Arc(strike,0,14+64*u,3+11*u,0,MathHelper.TwoPi,5,c,.87f*(1-u));
                CombatLight.Glint(strike,.05f,69,c,1-u);
            }
        }
        else LeiziBlade(hand,theta,light);
        if(time<0||time>24)return;
        float fade=MathF.Pow(1-time/24f,1.35f);
        float travel=1-fade;
        var axis=aim.RotatedBy(-.09f*p.direction);
        var center=p.MountedCenter+axis*fx*(.38f+travel*.34f);
        float width=fx*(.48f+.46f*travel);
        for(int j=-1;j<=1;j++)
        {
            var pos=p.MountedCenter+axis.RotatedBy(j*.21f)*width*(.54f+.16f*j);
            CombatLight.Spot(pos,39,8,axis.ToRotation()+j*.35f,Azure,.84f*fade);
        }
        Img("Leizi_leizi2_Weapon",center,new(fx*.67f,mode==3?137:93),axis.ToRotation(),Glow(Azure,fade*.35f));
        Img("Leizi_leizi2_02_Feather",center,new(fx*.76f,mode==3?84:57),axis.ToRotation(),Glow(White,fade*.46f));
        if(mode==1)foreach(int i in new[]{-1,0,1})
            Img("Leizi_leizi2_08",p.Bottom+new Vector2(i*58,0),new(40,31),i*.3f,Gold*(fade*.68f));
        if(mode==3) Img("Leizi_leizi2_09_Feather",center+Vector2.UnitY*15,new(136,126),axis.ToRotation(),Azure*(fade*.40f));
        Lighting.AddLight(center,c.ToVector3()*(fade*.43f));
    }
    internal static void Contact(LiberatorKind k,int m,Vector2 pos,int age)
    {
        float a=Math.Clamp(1-age/13f,0,1);
        if(k!=LiberatorKind.Leizi)
        {
            SwordHit(k,m,pos,age);
            return;
        }
        CombatLight.Glint(pos,1.32f,37+age*2,ColorOf(k),a);
        Img("Leizi_leizi2_08",pos,new(37+age*6,36+age*4),age*.035f,Gold*(a*.93f));
        if(m==2)
        {
            var top=pos-Vector2.UnitY*(120+age*2);
            Thunder(top,pos,a);
        }
        else if(m==3) Img("Leizi_leizi2_06",pos,new(70,55),age*.07f,Azure*(a*.56f));
    }
    private static void Thunder(Vector2 top,Vector2 impact,float fade)
    {
        // Render-only points derived from impact, stable across frames; no RNG/combat side effects.
        // Taper the top so the bolt does not read as a vertical rectangular post.
        float phase=impact.X*.069f+impact.Y*.031f;
        Vector2 prior=top;
        const int segments=8;
        for(int i=1;i<=segments;i++)
        {
            float u=i/(float)segments;
            Vector2 next=Vector2.Lerp(top,impact,u);
            if(i<segments)next.X+=(MathF.Sin(phase+i*3.34f)*9f+MathF.Sin(phase+i*1.27f)*5f)*MathF.Sin(u*MathHelper.Pi);
            float power=fade*(.20f+.80f*u);
            Ray(prior,next,5.7f,Glow(Azure,power*.24f));
            Ray(prior,next,1.5f,Glow(new Color(231,245,255),power*.68f));
            if(i==4||i==6)
            {
                Vector2 split=Vector2.Lerp(prior,next,.55f);
                Vector2 tip=split+new Vector2((i==4?1:-1)*(10+MathF.Sin(phase)*3),13);
                Ray(split,tip,1f,Glow(Azure,power*.46f));
            }
            prior=next;
        }
    }
    internal static void Current(Vector2 p,Vector2 last,int age,int lane)
    {
        var c=lane>=2?Gold:Azure;
        Vector2 mid=Vector2.Lerp(last,p,.55f)+new Vector2(0,MathF.Sin(age*1.3f+lane)*2);
        Ray(last,mid,2.8f,Glow(c,.35f));
        Ray(mid,p,3.0f,Glow(c,.55f));
        Ray(mid,p,1f,Glow(White,.63f));
        Img("Leizi_leizi2_02_Feather",p,new(42,18),0,c*.69f);
        if(age%8<=3)Img("Leizi_leizi2_08",p,new(26,21),lane*.4f,White*.51f);
        Lighting.AddLight(p,c.ToVector3()*.40f);
    }
}
