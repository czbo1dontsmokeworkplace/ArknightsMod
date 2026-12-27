using ArknightsMod.Common.Particle;
using ArknightsMod.Common.Particle.T;
using Microsoft.Xna.Framework;
using Terraria;

namespace ArknightsMod.Content.Projectiles.Sniper.Exusiai;

internal static class VectorVisualEffects
{
    private static ulong budgetFrame;
    private static int emitted;
    private static bool Visible(Vector2 p) => !Main.dedServ&&p.X>Main.screenPosition.X-180&&p.Y>Main.screenPosition.Y-180
        &&p.X<Main.screenPosition.X+Main.screenWidth+180&&p.Y<Main.screenPosition.Y+Main.screenHeight+180;
    private static void Emit(Vector2 at,Vector2 velocity,Color color,int variant,float size,int life,float rotation=0,float gravity=0,float opacity=1,float spin=0)
    {
        if(!Visible(at))return;
        if(budgetFrame!=Main.GameUpdateCount){budgetFrame=Main.GameUpdateCount;emitted=0;}
        if(emitted>=240||ParticleManager.activeParticles.Count>=1800)return;
        emitted++;
        new T_Vector_Material(at,velocity,color,variant,size,life,rotation,gravity,opacity,spin).Spawn();
    }
    internal static void Flight(Vector2 at,Vector2 velocity,int sample)
{ if (sample % 6 == 0) global::ArknightsMod.Content.Projectiles.ClassicWeaponVisuals.DustAt(at, VectorArt.RoundColor, 1); }
    internal static void Contact(Vector2 at,Vector2 reverse,bool wall)
{ global::ArknightsMod.Content.Projectiles.ClassicWeaponVisuals.DustAt(at, VectorArt.RoundColor, wall ? 4 : 3); }
    internal static void Wings(Player owner,int mode,VectorWingPose pose)
    {
        Vector2 center = owner.MountedCenter + Vector2.UnitY * owner.gfxOffY;
        if(pose.Pieces==null||!Visible(center))return;
        foreach(var p in pose.Pieces)if(p.Active&&p.FadePower>.02f) {
            bool flash=p.Time==12 && p.Index==0&&!p.Retiring;
            for(int side=-1;side<=1;side+=2) {
                Vector2 root = center + pose.World((side > 0 ? p.Front : p.Back) - pose.Center);
                Vector2 tip=VectorArt.WingTip(center,side,p,pose);
                if(flash)Emit(root,(tip-root).SafeNormalize(Vector2.UnitX)*2,new Color(255,222,144),1,14,14,opacity:p.FadePower);
                if(p.Index!=0&&p.Index!=6)continue;
                if(Main.GameUpdateCount%8==0)Emit(tip,new Vector2(side*.35f,-.25f),new Color(255,225,162),2,
                    Main.rand.NextFloat(9,14),Main.rand.Next(24,36),Main.rand.NextFloat(MathHelper.TwoPi),.014f,p.FadePower,side*.035f);
                if(p.MotionGlow>.3f&&Main.GameUpdateCount%2==0) {
                    Emit(tip,owner.velocity*Main.rand.NextFloat(-.5f,-.2f),new Color(255,181,67),0,22,12,
                        (tip-root).ToRotation(),opacity:p.FadePower*p.MotionGlow*.65f);
                    Emit(root,new Vector2(0,-.5f),new Color(255,190,95),3,6,18,opacity:p.FadePower*p.MotionGlow*.7f);
                }
            }
        }
    }
}
