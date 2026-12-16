using System;
using Microsoft.Xna.Framework;

namespace ArknightsMod.Content.OperatorSupport;

internal sealed partial class AdvancedPerformance
{
    private string FiammettaAction() => mode >= 3 ? "Skill_Loop" : mode == 2 ? "Skill_2_Loop" : "Attack";
}

internal sealed partial class AdvancedEffects
{
    private void FiammettaAura(Vector2 center, Vector2 up, float t, float energy)
    {
        Vector2 tail=center-new Vector2(side*23,14)*scale;
        Drift(tail-up*35,Stamp.Ash,11,49,87,8,-34,Accent,.35f+.58f*Surge);
        if(Surge>.06f)
        {
            Filament(tail,26*scale,14*scale,t*2.3f,3.7f,.87f,MainColor,.73f*Surge);
            Drift(tail,Stamp.PetalFire,4,25,56,15,-24,Color.White,.79f*Surge,true);
        }
    }

    private void FiammettaRelease(Vector2 center, Vector2 muzzle, float s, float a, float f, float k)
    {
        var flash=muzzle+shot*(9+16*s);
        Paint(Stamp.Torch,flash,54*k,21,a,Color.White,.92f*f,true);
        Paint(Stamp.Bird,muzzle+shot*(22+55*s),71,52,a,Color.White,.73f*f,true);
        Spray(muzzle,shot,s,14,103,Accent);
    }

    private void FiammettaImpact(Vector2 at, float s, float u, float f, float fade, float seed, float size, float k, Color c, Color b)
    {
        Paint(Stamp.Pyre,at-new Vector2(0,23*u),size*.65f,size*.63f,0,Color.White,.81f*f,true);
        Paint(Stamp.Wing,at-new Vector2(0,33*u),size*.86f,size*.64f,-.04f,Color.White,.7f*f,true);
        Spray(at,-Vector2.UnitY,s,12,89,b);
    }
}
