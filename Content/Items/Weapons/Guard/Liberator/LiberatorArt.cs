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
    internal static void Snd(Vector2 where,string clip,float volume=.7f)
    {
        if(Main.dedServ)return;
        SoundEngine.PlaySound(new SoundStyle(SoundRoot+clip) {Volume=volume,MaxInstances=4,SoundLimitBehavior=SoundLimitBehavior.IgnoreNew },where);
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
        Wisp(p.Center,k,power ? 10 : 6,2.4f);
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
        bool plant=mode==1;
        if(plant)
        {
            float withdraw=MathHelper.SmoothStep(0,1,Math.Clamp((time-3)/9f,0,1));
            float blade=(MathHelper.PiOver2+.91f*withdraw*p.direction)*p.gravDir;
            LeiziBlade(hand,blade,light);

        }
        else LeiziBlade(hand,theta,light);
    }
}
