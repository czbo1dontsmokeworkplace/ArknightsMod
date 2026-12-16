using System;
using Microsoft.Xna.Framework;

namespace ArknightsMod.Content.OperatorSupport;

internal sealed partial class AdvancedPerformance
{
    private string ReedAction() => mode == 3 ? "Skill_3_Attack" : mode == 2 ? "Skill_2" : "Attack";
}

internal sealed partial class AdvancedEffects
{
    private void ReedAura(Vector2 center, Vector2 up, float t, float energy)
    {
        Drift(center-up*29,Stamp.PetalFire,6,87,90,13,-30,Color.White,.52f+.4f*Surge,true);
        if(mode==3) Filament(center,49*scale,21*scale,t*1.45f,3.85f,.31f,Accent,.71f);
    }

    private void ReedRelease(Vector2 center, Vector2 muzzle, float s, float a, float f, float k)
    {
        Paint(Stamp.Lily,muzzle,82,82,s*2,Color.White,f,true);
        Paint(Stamp.Comet,muzzle+shot*57*s,91,57,a,Color.White,f);
    }

    private void ReedImpact(Vector2 at, float s, float u, float f, float fade, float seed, float size, float k, Color c, Color b)
    {
        Paint(Stamp.Lily,at,size,size,seed+s,Color.White,f,true);
        for(int i=0;i<6;i++) Paint(Stamp.PetalFire,at+Unit(seed+i*1.047f)*size*.42f,20,31,s,Color.White,f,true);
    }
}
