using System;
using Microsoft.Xna.Framework;

namespace ArknightsMod.Content.OperatorSupport;

internal sealed partial class AdvancedPerformance
{
    private string CarnelianAction() => mode == 2 ? "Skill_2_Loop" : "Skill_Loop";
}

internal sealed partial class AdvancedEffects
{
    private void CarnelianAura(Vector2 center, Vector2 up, float t, float energy)
    {
        var floor=center-up*30*scale;
        Drift(floor,Stamp.Chips,12,111,67,7,-17,Accent,.38f+.44f*Surge);
        Filament(floor,39*scale,4*scale,t*2,4.4f,-.02f,MainColor,.52f);
    }

    private void CarnelianRelease(Vector2 center, Vector2 muzzle, float s, float a, float f, float k)
    {
        Filament(center,26+52*s,21+36*s,s*3,5,.14f,MainColor,f);
        Drift(center+Vector2.UnitY*(gravity*26),Stamp.Chips,10,114,92,11,-32,Accent,f);
    }

    private void CarnelianImpact(Vector2 at, float s, float u, float f, float fade, float seed, float size, float k, Color c, Color b)
    {
        for(int i=0;i<6;i++)
        {
            float r=seed+i*1.047f;
            Paint(Stamp.Smoke,at+Unit(r)*size*.32f,75,59,r,c,.68f*f,true);
            Paint(Stamp.Spur,at+Unit(r)*size*.36f,89,43,r,b,f);
        }
    }
}
