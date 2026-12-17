using System;
using Terraria;
using Microsoft.Xna.Framework;

namespace ArknightsMod.Content.OperatorSupport;

internal sealed partial class AdvancedPerformance
{
    // Called by the native follow-up during AI. Render through the actor's
    // normal sprite pass, never directly from the damage callback.
    internal void Followup(Vector2 point)
    {
        Vector2 exit = Socket(active,active == null ? 0 : Contact(active),facing);
        // Inside the extended lance, an enemy can be behind its tip. Keep the
        // blast pointing away from the wielder and the impact on the enemy.
        Vector2 direction = point - exit;
        if (direction.X * facing <= 0)
            direction = new Vector2(facing * Math.Max(24, Math.Abs(point.X - body.Center.X)), point.Y - exit.Y);
        fx.Fire(exit, direction.SafeNormalize(new Vector2(facing, 0)), true);
    }

    private string BagpipeAction() => mode == 2 ? "Skill" : mode == 3 ? (downward ? "Skill_2_Loop_Down" : "Skill_2_Loop") : downward ? "Attack_Loop_Down" : "Attack_Loop";
}

internal sealed partial class AdvancedEffects
{
    private void BagpipeAura(Vector2 center, Vector2 up, float t, float energy)
    {
        Drift(center-up*27,Stamp.Ash,6,79,77,8,-21,Accent,.32f+.44f*Surge);
    }

    private void BagpipeRelease(Vector2 center, Vector2 muzzle, float s, float a, float f, float k)
    {
        Spray(muzzle,shot,s,11,75,Accent);
        Paint(Stamp.Exhaust,muzzle-shot*9,32,21,a-1.57f,Color.White,.66f*f);
    }

    private void BagpipeImpact(Vector2 at, float s, float u, float f, float fade, float seed, float size, float k, Color c, Color b)
    {
        Paint(Stamp.Muzzle,at,size,size,seed,Color.White,f);
        for(int i=0;i<4;i++) Paint(Stamp.Cartridge,at+Unit(seed+i*1.57f)*size*.34f,11,17,i+6*s,Color.White,f,true);
    }
}
