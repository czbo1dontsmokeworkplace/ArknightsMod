using System;
using Terraria;
using Microsoft.Xna.Framework;

namespace ArknightsMod.Content.OperatorSupport;

internal sealed partial class AdvancedPerformance
{
    private string EntelechiaAction() => mode switch { 1 => "Skill_1", 2 => "Skill_2_Loop", 3 => series % 2 == 0 ? "Skill_3_Loop_A" : "Skill_3_Loop_B", _ => "Attack" };
}

internal sealed partial class AdvancedEffects
{
    private void EntelechiaAura(Vector2 center, Vector2 up, float t, float energy)
    {
        for(int i=0;i<3;i++){
            float u=i*2.094f+t*.8f;
            var p=center+new Vector2(47*scale*Sin(u),-6+31*Sin(u*2));
            Paint(Stamp.Candle,p,8,26,.08f*Sin(u),Color.White,.54f+.4f*Surge,true);
        }
        Drift(center-up*29,Stamp.Ash,6,83,84,9,-19,MainColor,.7f);
    }

    private void EntelechiaRelease(Vector2 center, Vector2 muzzle, float s, float a, float f, float k)
    {
        Edge(center,42*scale,4.05f,s,MainColor);
        Paint(Stamp.BloodRibbon,muzzle,66,15,a+.19f,Color.White,.7f*f,true);
        Spray(muzzle,shot,s,7,55,Accent);
    }

    private void EntelechiaImpact(Vector2 at, float s, float u, float f, float fade, float seed, float size, float k, Color c, Color b)
    {
        Paint(Stamp.Gash,at,size*.69f,size*.57f,seed+u,Color.White,.84f*f,true);
        for(int i=0;i<5;i++){
            Vector2 v=Unit(seed+i*1.2566f);
            Paint(Stamp.BloodRibbon,at+v*(9+39*u),31,7,v.ToRotation(),Color.White,.73f*f,true);
        }
    }
}
