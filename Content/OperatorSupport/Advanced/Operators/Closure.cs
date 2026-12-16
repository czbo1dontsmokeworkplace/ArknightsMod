using System;
using Terraria;
using Microsoft.Xna.Framework;

namespace ArknightsMod.Content.OperatorSupport;

internal sealed partial class AdvancedPerformance
{
    private string ClosureAction() => mode switch
    {
        3 => downward ? "Skill_Down_3_Loop" : "Skill_3_Loop",
        2 => downward ? "Skill_Down_2_Loop" : "Skill_2_Loop",
        _ => downward ? "Attack_Down_Loop" : "Attack_Loop",
    };
}

internal sealed partial class AdvancedEffects
{
    private void ClosureAura(Vector2 center, Vector2 up, float t, float energy)
    {
        var relay=center+new Vector2(-side*34*scale,-29*scale);
        for(int i=0;i<5;i++)
        {
            float u=(i*.2f+t*.74f)%1f;
            var p=relay+new Vector2(-side*13*u,-12+i*5);
            Line(p,p+new Vector2(side*(3+8*u),0),.85f,MainColor,.63f*Sin(u*MathF.PI));
        }
        Drift(relay,Stamp.Glint,4,27,29,6,11,Accent,.38f);
    }

    private void ClosureRelease(Vector2 center, Vector2 muzzle, float s, float a, float f, float k)
    {
        var n=shot.RotatedBy(MathHelper.PiOver2);
        for(int i=-1;i<=1;i++)
        {
            var point=muzzle+shot*(5+45*s)+n*(i*(2+9*s));
            Line(point-shot*18,point,1.45f,i==0?Accent:MainColor,.82f*f);
        }
        Spray(muzzle,shot,s,6,55,Accent);
    }

    private void ClosureImpact(Vector2 at, float s, float u, float f, float fade, float seed, float size, float k, Color c, Color b)
    {
        for(int i=0;i<6;i++){
            var v=Unit(i*1.0472f+seed);
            var p=at+v*(7+u*24);
            Line(p-v*6,p+v*5,1.4f,c,f);
            Paint(Stamp.Spark,p,11,7,v.ToRotation(),b,.75f*fade);
        }
    }
}
