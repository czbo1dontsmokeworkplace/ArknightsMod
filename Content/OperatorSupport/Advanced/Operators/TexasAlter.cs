using System;
using Microsoft.Xna.Framework;

namespace ArknightsMod.Content.OperatorSupport;

internal sealed partial class AdvancedPerformance
{
    private string TexasAlterAction() => (series % 3) switch { 0 => "Skill_3_Loop", 1 => "Attack", _ => "Skill_2_Loop" };
}

internal sealed partial class AdvancedEffects
{
    private void TexasAlterAura(Vector2 center, Vector2 up, float t, float energy)
    {
        Drift(center-up*29,Stamp.Ash,7,95,92,8,-14,Accent,.66f);
        if(Surge>.2f)Filament(center,42*scale,18*scale,-3*t,3.3f,-.21f,MainColor,.74f*Surge);
    }

    private void TexasAlterRelease(Vector2 center, Vector2 muzzle, float s, float a, float f, float k)
    {
        Edge(center,39*scale,3.71f,s,MainColor);
        Paint(Stamp.Slash,muzzle,84,57,a+(s-.5f)*2,Ink,f*.75f,true);
    }

    private void TexasAlterImpact(Vector2 at, float s, float u, float f, float fade, float seed, float size, float k, Color c, Color b)
    {
        for(int i=-2;i<=2;i++)
        {
            float q=Math.Clamp(s*2.4f-.13f*(i+2),0,1);
            var r=at+new Vector2(i*26,-86*(1-Out(q))+7);
            Paint(Stamp.Sword,r,73,55,1.69f,Color.White,f,true);
            Line(r,r-new Vector2(-6,63),1.55f,i%2==0?c:b,.78f*f);
            Paint(Stamp.Star,r+Vector2.UnitY*26,21,35,0,Color.White,f);
        }
        Paint(Stamp.Ripple,at,size,size*.32f,0,c,f);
    }
}
