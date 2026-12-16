using System;
using Microsoft.Xna.Framework;

namespace ArknightsMod.Content.OperatorSupport;

internal sealed partial class AdvancedPerformance
{
    private string NianAction() => mode == 1 ? "Skill_1_Loop" : mode >= 2 ? "Skill_2_Loop" : "Attack_Loop";
}

internal sealed partial class AdvancedEffects
{
    private void NianAura(Vector2 center, Vector2 up, float t, float energy)
    {
        var kiln=center-up*28*scale;
        Drift(kiln,Stamp.Ash,14,116,107,8,-19,MainColor,.64f);
        if(mode>0) Filament(kiln,48*scale,6*scale,t*2.1f,4.6f,0,Accent,.63f);
    }

    private void NianRelease(Vector2 center, Vector2 muzzle, float s, float a, float f, float k)
    {
        Edge(center,34*scale,3.73f,s,MainColor);
        Spray(muzzle,shot,s,9,57,Accent);
    }

    private void NianImpact(Vector2 at, float s, float u, float f, float fade, float seed, float size, float k, Color c, Color b)
    {
        Filament(at,16+36*u,11+26*u,seed+s*3,4.6f,.16f,c,.76f*f);
        Spray(at,-Vector2.UnitY,s,10,71,b);
    }
}
