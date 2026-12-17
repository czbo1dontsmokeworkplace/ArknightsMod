using System;
using Microsoft.Xna.Framework;

namespace ArknightsMod.Content.OperatorSupport;

internal sealed partial class AdvancedPerformance
{
    private string RosmontisAction() => mode switch
    {
        2 => "Skill_2",
        _ => series % 2 == 0 ? "Attack_A" : "Attack_B",
    };
}

internal sealed partial class AdvancedEffects
{
    private void RosmontisAura(Vector2 center, Vector2 up, float t, float energy)
    {
        var basePoint=center-up*21;
        for(int j=-1;j<=1;j+=2)
        {
            var p=basePoint+new Vector2(j*36*scale,0);
            Drift(p,Stamp.Chips,5,21,89,11,3*j,Accent,.29f+Surge*.49f);
            Line(p,p+up*(29+13*Sin(t+j)),.8f,MainColor,.35f*energy);
        }
    }

    private void RosmontisRelease(Vector2 center, Vector2 muzzle, float s, float a, float f, float k)
    {
        for(int i=-1;i<=1;i++)
        {
            var p=center+new Vector2(21*i,-22-46*s);
            Line(p,p+new Vector2(0,-26*f),1.2f,Accent,.7f*f);
            Paint(Stamp.Chips,p,13,23,-1.57f,MainColor,f);
        }
    }

    private void RosmontisImpact(Vector2 at, float s, float u, float f, float fade, float seed, float size, float k, Color c, Color b)
    {
        Paint(Stamp.Crack,at,size*1.25f,size*.49f,0,Ink,f,true);
        Paint(Stamp.Ripple,at,size*1.35f,size*.26f,0,c,f);
        Paint(Stamp.Shock,at-Vector2.UnitY*size*.29f,size,size*1.1f,-1.57f,c,.85f*f);
        for(int i=-3;i<=3;i++)
        {
            var r=at+new Vector2(i*17*u*k,-(33+35*MathF.Abs(Sin(i+seed)))*Sin(s*3.14f)*k);
            Paint(Stamp.Stone,r,10+3*Sin(i),9+5*Sin(i),i+5*s,Color.White,f,true);
            Line(r,r+Vector2.UnitY*31,1.8f,c,fade);
        }
        Paint(Stamp.Slab,at,68*k,49*k,0,Color.White,f,true);
    }
}
