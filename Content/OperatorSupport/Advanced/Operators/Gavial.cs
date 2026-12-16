using System;
using Microsoft.Xna.Framework;

namespace ArknightsMod.Content.OperatorSupport;

internal sealed partial class AdvancedPerformance
{
    private string GavialAction() => mode switch { 1 => "Skill_1", 2 => downward ? "Skill_2_Loop_Down" : "Skill_2_Loop", 3 => "Skill_3", _ => "Attack" };
}

internal sealed partial class AdvancedEffects
{
    private void GavialAura(Vector2 center, Vector2 up, float t, float energy)
    {
        Drift(center-up*22,Stamp.Ash,9,82,74,10,-17,MainColor,.29f+.5f*Surge);
    }

    private void GavialRelease(Vector2 center, Vector2 muzzle, float s, float a, float f, float k)
    {
        Edge(center,37*scale,3.6f,s,MainColor);
        Spray(muzzle,shot,s,13,72,Accent);
    }

    private void GavialImpact(Vector2 at, float s, float u, float f, float fade, float seed, float size, float k, Color c, Color b)
    {
        Paint(Stamp.Crack,at,size,size*.6f,seed,Ink,f,true);
        for(int i=0;i<8;i++)Paint(Stamp.Tooth,at+Unit(seed+i*.7854f)*size*.35f,17,19,i+s,c,f);
    }
}
