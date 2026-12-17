using System;
using Microsoft.Xna.Framework;

namespace ArknightsMod.Content.OperatorSupport;

internal sealed partial class AdvancedPerformance
{
    private string TyphonAction() => mode == 3 ? "Skill_3_Loop" : mode == 2 ? "Skill_2_2_Loop" : downward ? "Attack_Down_Loop" : "Attack_Loop";
}

internal sealed partial class AdvancedEffects
{
    private void TyphonAura(Vector2 center, Vector2 up, float t, float energy)
    {
        Drift(center-up*28,Stamp.Star,6,112,101,6,-11,Accent,.7f);
        if(mode==3)Filament(center,45*scale,22*scale,t,3.7f,-.41f,MainColor,.64f);
    }

    private void TyphonRelease(Vector2 center, Vector2 muzzle, float s, float a, float f, float k)
    {
        Line(muzzle,muzzle+shot*(27+58*s),2.2f,Accent,f);
        Spray(muzzle,shot,s,6,69,MainColor);
    }

    private void TyphonImpact(Vector2 at, float s, float u, float f, float fade, float seed, float size, float k, Color c, Color b)
    {
        Paint(Stamp.Scope,at,size,size,seed-u,Color.White,f,true);
        Paint(Stamp.Hunt,at,93*f,93*f,0,Color.White,f,true);
        for(int i=-2;i<=2;i++) Paint(Stamp.Spike,at+Unit(i*1.26f+seed)*size*.33f,37,24,i*1.26f+seed,Color.White,f,true);
    }
}
