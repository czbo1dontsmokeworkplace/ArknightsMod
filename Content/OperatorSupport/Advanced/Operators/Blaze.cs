using System;
using Microsoft.Xna.Framework;

namespace ArknightsMod.Content.OperatorSupport;

internal sealed partial class AdvancedPerformance
{
    private string BlazeAction() => mode >= 2 ? (downward ? "Skill_2_Loop_Down" : "Skill_2_Loop") : mode == 1 ? "Skill_1" : downward ? "Attack_Down" : "Attack";
}

internal sealed partial class AdvancedEffects
{
    private void BlazeAura(Vector2 center, Vector2 up, float t, float energy)
    {
        Drift(center-up*25,Stamp.Ash,9,83,80,8,-23,MainColor,.41f+.46f*Surge);
        if(mode==3)Drift(center-up*23,Stamp.PetalFire,5,87,88,16,-18,Color.White,.76f,true);
    }

    private void BlazeRelease(Vector2 center, Vector2 muzzle, float s, float a, float f, float k)
    {
        Spray(muzzle,shot,s,13,64,Accent);
        Paint(Stamp.Thermal,muzzle,67,18,a,Color.White,.75f*f,true);
    }

    private void BlazeImpact(Vector2 at, float s, float u, float f, float fade, float seed, float size, float k, Color c, Color b)
    {
        Paint(Stamp.Thermal,at,size*.61f,22,seed,Color.White,.78f*f,true);
        Spray(at,Unit(seed),s,13,69,b);
    }
}
