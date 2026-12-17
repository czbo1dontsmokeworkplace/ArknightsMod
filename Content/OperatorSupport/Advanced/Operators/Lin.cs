using System;
using Microsoft.Xna.Framework;

namespace ArknightsMod.Content.OperatorSupport;

internal sealed partial class AdvancedPerformance
{
    private string LinAction() => mode == 2 ? (series % 3) switch { 0 => "Skill_3_Attack_A", 1 => "Skill_3_Attack_B", _ => "Skill_3_Attack_C" } : "Skill_1_Loop";
}

internal sealed partial class AdvancedEffects
{
    private void LinAura(Vector2 center, Vector2 up, float t, float energy)
    {
        Drift(center-up*28,Stamp.Diamond,7,108,111,10,11,Accent,.63f);
        Filament(center,47*scale,19*scale,t*1.29f,3.8f,.41f,MainColor,.52f);
    }

    private void LinRelease(Vector2 center, Vector2 muzzle, float s, float a, float f, float k)
    {
        Paint(Stamp.Diamond,muzzle,24,24,s*1.57f,Color.White,.55f*f,true);
        Filament(center,32+46*s,21+48*s,s*3,4.8f,.37f,MainColor,.69f*f);
    }

    private void LinImpact(Vector2 at, float s, float u, float f, float fade, float seed, float size, float k, Color c, Color b)
    {
        Paint(Stamp.Glass,at,size,size,s,Color.White,f,true);
        for(int i=0;i<7;i++)
        {
            float angle=i*.8976f+seed;
            Paint(Stamp.Prism,at+Unit(angle)*size*.31f,34,17,angle+MathF.PI,Color.White,f,true);
        }
    }
}
