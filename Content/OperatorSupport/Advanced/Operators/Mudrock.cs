using System;
using Microsoft.Xna.Framework;

namespace ArknightsMod.Content.OperatorSupport;

internal sealed partial class AdvancedPerformance
{
    private string MudrockAction() => mode == 1 ? "Skill_1" : mode >= 2 ? "Skill_2_Attack" : "Attack";
}

internal sealed partial class AdvancedEffects
{
    private void MudrockAura(Vector2 center, Vector2 up, float t, float energy)
    {
        var ground=center-up*31*scale;
        for(int i=0;i<5;i++){
            float a=t*.9f+i*1.257f;
            var p=ground+new Vector2(36*scale*Sin(a),-9+6*Sin(2*a));
            Paint(Stamp.Stone,p,8+i%3*3,8+i%2*4,a,Color.White,.65f,true);
        }
        Drift(ground,Stamp.Chips,6,122,49,7,-7,Accent,.49f);
    }

    private void MudrockRelease(Vector2 center, Vector2 muzzle, float s, float a, float f, float k)
    {
        Edge(center,38*scale,3.76f,s,Accent);
        Paint(Stamp.Crack,muzzle,92,28,0,Ink,.75f*f,true);
    }

    private void MudrockImpact(Vector2 at, float s, float u, float f, float fade, float seed, float size, float k, Color c, Color b)
    {
        Paint(Stamp.Crack,at,size*1.25f,size*.72f,0,Ink,f,true);
        for(int i=-4;i<=4;i++)
        {
            float h=Sin(3.14159f*s)*(66+26*Sin(seed+i));
            Paint(Stamp.Stone,at+new Vector2(i*17*u,-h),19,21,i+s*7,Color.White,f,true);
        }
        Paint(Stamp.Slab,at,size,size*.63f,0,Color.White,f,true);
    }
}
