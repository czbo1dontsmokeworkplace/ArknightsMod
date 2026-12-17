using System;
using Microsoft.Xna.Framework;

namespace ArknightsMod.Content.OperatorSupport;

internal sealed partial class AdvancedPerformance
{
    private string WisadelAction() => mode switch
    {
        3 => downward ? "Skill_Down_3_Loop" : "Skill_3_Loop",
        _ when series % 4 == 0 => "Skill_2_Overload_Loop",
        _ when series % 4 == 1 => "Skill_2_Loop",
        _ when downward => (series % 3) switch { 0 => "Attack_Down_A", 1 => "Attack_Down_B", _ => "Attack_Down_C" },
        _ => (series % 3) switch { 0 => "Attack_A", 1 => "Attack_B", _ => "Attack_C" },
    };
}

internal sealed partial class AdvancedEffects
{
    private void WisadelAura(Vector2 center, Vector2 up, float t, float energy)
    {
        Vector2 back=center-new Vector2(side*26,0)*scale;
        Drift(back-up*22,Stamp.Ember,7,39,82,17,-18,Color.White,.27f+.53f*Surge,true);
        if(mode==3) Filament(center,49*scale,13*scale,t*1.5f,3.85f,-.39f,MainColor,.34f+.35f*Breath);
    }

    private void WisadelRelease(Vector2 center, Vector2 muzzle, float s, float a, float f, float k)
    {
        Paint(Stamp.Flash,muzzle+shot*16,55*k,26,a,MainColor,f);
        Paint(Stamp.Fire,muzzle+shot*(13+23*s),72*k,28,a,Accent,f*f);
        Spray(muzzle,shot,s,12,94*k,MainColor);
    }

    private void WisadelImpact(Vector2 at, float s, float u, float f, float fade, float seed, float size, float k, Color c, Color b)
    {
        Paint(Stamp.Crack,at,size*1.19f,size,seed,Ink,f,true);
        Paint(Stamp.Corona,at,size,size,seed+s,c,.91f*f);
        Paint(Stamp.Flash,at,size*.76f,size*.52f,seed, b,fade);
        for(int i=0;i<7;i++)
        {
            float a=i*.8976f+seed;
            var r=at+Unit(a)*size*.34f;
            Paint(Stamp.Smoke,r,57,56,a,Ink,.63f*f,true);
            Paint(Stamp.Spur,r,75*k,42*k,a+.37f,i%2==0?c:b,fade);
            Paint(Stamp.Rock,at+Unit(a)*u*95*k,18*f,18*f,a+6*s,Color.White,f,true,i%4);
        }
        Paint(Stamp.Ash,at,size*1.42f,size*1.42f,-seed,Accent,.8f*f);
    }
}
