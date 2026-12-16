using System;
using Microsoft.Xna.Framework;

namespace ArknightsMod.Content.OperatorSupport;

internal sealed partial class AdvancedPerformance
{
    private string ChenAction() => mode switch { 1 => "Skill", 2 => "Skill_2", 3 => "Skill_3", _ => "Attack" };
}

internal sealed partial class AdvancedEffects
{
    private void ChenAura(Vector2 center, Vector2 up, float t, float energy)
    {
        Drift(center-up*24,Stamp.Ash,7,76,84,9,-21,MainColor,.6f);
        if(mode==3)Paint(Stamp.Dragon,center+up*17,84*scale,64*scale,.18f*Sin(t),Color.White,.64f*Surge,true);
    }

    private void ChenRelease(Vector2 center, Vector2 muzzle, float s, float a, float f, float k)
    {
        Edge(center,42*scale,3.9f,s,MainColor);
        Line(muzzle-shot*41,muzzle+shot*65,1.7f,Accent,f);
    }

    private void ChenImpact(Vector2 at, float s, float u, float f, float fade, float seed, float size, float k, Color c, Color b)
    {
        for(int i=0;i<4;i++)
        {
            var d=Unit(i*1.37f+seed);
            Line(at-d*76,at+d*76,2,i%2==0?c:b,fade);
        }
        Paint(Stamp.Dragon,at,size*1.2f,size*.7f,s,Color.White,f,true);
    }
}
