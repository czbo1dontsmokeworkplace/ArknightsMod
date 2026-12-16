using System;
using Microsoft.Xna.Framework;

namespace ArknightsMod.Content.OperatorSupport;

internal sealed partial class AdvancedPerformance
{
    private string UlpianusAction() => mode switch { 1 => "Skill_1_Begin", 2 => "Skill_2_Loop", 3 => "Skill_3_Loop", _ => "Attack" };
}

internal sealed partial class AdvancedEffects
{
    private void UlpianusAura(Vector2 center, Vector2 up, float t, float energy)
    {
        var sea=center-up*30*scale;
        Filament(sea,52*scale,6*scale,t*1.8f,4.8f,0,MainColor,.57f);
        Drift(sea,Stamp.Chips,7,112,51,8,-20,Accent,.66f);
    }

    private void UlpianusRelease(Vector2 center, Vector2 muzzle, float s, float a, float f, float k)
    {
        Edge(center,46*scale,3.2f,s,Accent);
        Spray(muzzle,shot,s,9,61,MainColor);
    }

    private void UlpianusImpact(Vector2 at, float s, float u, float f, float fade, float seed, float size, float k, Color c, Color b)
    {
        Paint(Stamp.Ripple,at,size*1.19f,size*.37f,0,b,.71f*f);
        for(int i=-2;i<=2;i++)Paint(Stamp.Chips,at+new Vector2(i*19*u,-38*u),24,35,i*.3f,c,.85f*f);
    }
}
