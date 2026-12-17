using System;
using Terraria;
using Microsoft.Xna.Framework;

namespace ArknightsMod.Content.OperatorSupport;

internal sealed partial class AdvancedPerformance
{
    private string OblivionisAction() => mode switch { 1 => "Skill_1", 2 => "Skill_2_Loop_A", 3 => "Skill_2_Loop_B", 4 => "Skill_3_Loop", _ => "Combat" };
}

internal sealed partial class AdvancedEffects
{
    private void OblivionisAura(Vector2 center, Vector2 up, float t, float energy)
    {
        Drift(center-up*15,Stamp.Gem,5,105,88,15,-7,Color.White,.6f,true);
        Filament(center,43*scale,14*scale,t,4.42f,-.28f,MainColor,.57f);
    }

    private void OblivionisRelease(Vector2 center, Vector2 muzzle, float s, float a, float f, float k)
    {
        for(int i=-1;i<=1;i++){
            Vector2 n=shot.RotatedBy(1.571f);
            Vector2 p=muzzle+n*(i*5)+shot*(s*58);
            Line(p-shot*28,p,1.1f,Accent,.84f*f);
            Paint(Stamp.Note,p,11,13,a*.11f,Color.White,f,true,i+1);
        }
    }

    private void OblivionisImpact(Vector2 at, float s, float u, float f, float fade, float seed, float size, float k, Color c, Color b)
    {
        Paint(Stamp.Wave,at,size*1.17f,size,-.3f,c,f);
        Paint(Stamp.Gem,at,size*.6f,size*.75f,s,Color.White,f);
        for(int i=0;i<8;i++)
        {
            float a=seed+i*.7854f;
            Paint(Stamp.Crystal,at+Unit(a)*u*68,24*f,24*f,a+4*s,Color.White,f,true,i%4);
        }
    }
}
