using System;
using Microsoft.Xna.Framework;

namespace ArknightsMod.Content.OperatorSupport;

internal sealed partial class AdvancedPerformance
{
    private string NecrassAction() => mode switch { 1 => "Skill_1", 2 => "Skill_2_Loop", 3 => "Skill_3_Loop", _ => "Attack" };
}

internal sealed partial class AdvancedEffects
{
    private void NecrassAura(Vector2 center, Vector2 up, float t, float energy)
    {
        Drift(center-up*13,Stamp.Smoke,5,101,86,25,-25,Ink,.32f,true);
        Drift(center-up*28,Stamp.Glint,9,87,95,8,-19,MainColor,.6f);
        if(mode>0)Filament(center,48*scale,12*scale,-t*2.1f,4.13f,-.43f,MainColor,.8f);
    }

    private void NecrassRelease(Vector2 center, Vector2 muzzle, float s, float a, float f, float k)
    {
        Filament(muzzle,12+22*s,8+14*s,s*4,4.8f,.4f,Accent,.81f*f);
        Spray(muzzle,shot,s,8,61,MainColor);
    }

    private void NecrassImpact(Vector2 at, float s, float u, float f, float fade, float seed, float size, float k, Color c, Color b)
    {
        Paint(Stamp.Smoke,at,size,size,seed,Ink,f,true);
        for(int i=0;i<3;i++) Filament(at,19+31*u,16+24*u,seed+2*i+s*3,1.64f,.1f*i,c,f);
    }
}
