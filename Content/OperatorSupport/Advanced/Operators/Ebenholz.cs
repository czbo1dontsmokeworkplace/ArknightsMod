using System;
using Microsoft.Xna.Framework;

namespace ArknightsMod.Content.OperatorSupport;

internal sealed partial class AdvancedPerformance
{
    private string EbenholzAction() => mode switch
    {
        3 when empowered => "Skill_3_Charge",
        3 => (series % 3) switch { 0 => "Skill_3_A", 1 => "Skill_3_B", _ => "Skill_3_C" },
        1 => empowered ? "Skill_1_Charge" : "Skill_1_Loop",
        _ => empowered ? "Attack_Charge" : "Attack",
    };
}

internal sealed partial class AdvancedEffects
{
    private void EbenholzAura(Vector2 center, Vector2 up, float t, float energy)
    {
        Filament(center,42*scale,17*scale,-2*t,3.41f,-.45f,Accent,.42f+.46f*Surge);
        for(int i=0;i<3;i++)
        {
            float a=t*1.38f+i*2.0944f;
            var p=center+new Vector2(42*scale*MathF.Cos(a),-24+17*Sin(a));
            Crystal(p,4+1.5f*Sin(a),a*.5f,Accent);
        }
    }

    private void EbenholzRelease(Vector2 center, Vector2 muzzle, float s, float a, float f, float k)
    {
        for(int i=0;i<3;i++)Crystal(muzzle+Unit(a+i*2.094f+s)*22*s,6*f,a+s,Accent);
        Line(muzzle-shot*4,muzzle+shot*33,1.05f,Accent,f);
        Spray(muzzle,shot,s,6,37,MainColor);
    }

    private void EbenholzImpact(Vector2 at, float s, float u, float f, float fade, float seed, float size, float k, Color c, Color b)
    {
        for(int i=0;i<4;i++){
            float angle=seed+i*1.5708f;
            var p=at+Unit(angle)*size*.26f;
            Crystal(p,8*f+1,angle+s,b);
            Line(p,p-Unit(angle)*13,1.35f,c,.81f*fade);
        }
    }
}
