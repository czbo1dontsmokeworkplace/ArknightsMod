using System;
using Microsoft.Xna.Framework;

namespace ArknightsMod.Content.OperatorSupport;

internal sealed partial class AdvancedPerformance
{
    private string TragodiaAction() => mode switch
    {
        2 => series % 2 == 0 ? "Skill_2_Loop_1" : "Skill_2_Loop_2",
        1 => "Skill_1",
        _ => series % 2 == 0 ? "Attack_1" : "Attack_2",
    };
}

internal sealed partial class AdvancedEffects
{
    private void TragodiaAura(Vector2 center, Vector2 up, float t, float energy)
    {
        Drift(center-up*23,Stamp.Note,5,116,90,15,-21,Color.White,.45f+.47f*Surge,true);
        Filament(center,54*scale,14*scale,t*1.17f,3.7f,.32f,MainColor,.39f+.4f*Surge);
    }

    private void TragodiaRelease(Vector2 center, Vector2 muzzle, float s, float a, float f, float k)
    {
        for(int i=0;i<3;i++) {
            Vector2 p=muzzle+shot*(i*12+47*s)+new Vector2(0,Sin(s*5+i*2)*12);
            Paint(Stamp.Note,p,14,18,.22f*Sin(s*7+i),Color.White,.84f*f,true,i);
        }
        Filament(center,58*scale,23*scale,s*4,4,-.25f,Accent,f);
    }

    private void TragodiaImpact(Vector2 at, float s, float u, float f, float fade, float seed, float size, float k, Color c, Color b)
    {
        if (mode == 3)
        {
            var tip = at - Vector2.UnitY * (158 * u);
            Line(at, tip, 2.2f, c, .83f * f);
            Paint(Stamp.Spark, tip, 27, 33, seed, Color.White, .88f * f);
            for (int strand = 0; strand < 3; strand++)
            {
                var last = at;
                for (int j = 1; j <= 14; j++)
                {
                    float along = j / 14f;
                    float phase = strand * 2.0944f + along * 6.28f + s * 3;
                    var point = Vector2.Lerp(at, tip, along)
                        + Vector2.UnitX * (Sin(phase) * 37 * Sin(along * 3.14f));
                    Line(last, point, 1.8f, strand == 1 ? b : c, f);
                    if (j == 9) Paint(Stamp.Note, point, 18, 20, .22f, Color.White, f, true, strand);
                    last = point;
                }
            }
            Paint(Stamp.Ripple, at, size * 1.24f, size * .41f, 0, c, f);
        }
        Paint(Stamp.Curtain,at,size,size*1.22f,0,c,.83f*f);
        Paint(Stamp.Pipe,at,size,size,0,b,f);
        Paint(Stamp.Staff,at,size*1.26f,size,.18f*Sin(seed),Color.White,f);
        for(int i=0;i<6;i++)
        {
            var r=at+Unit(seed+i*1.047f+s)*size*.4f;
            Paint(Stamp.Note,r,24*f,24*f,s+i*.2f,Color.White,f,true,i%4);
        }
    }
}
