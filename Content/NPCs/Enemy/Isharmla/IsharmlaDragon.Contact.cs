using System;
using Microsoft.Xna.Framework;

namespace ArknightsMod.Content.NPCs.Enemy.Isharmla;

public sealed partial class IsharmlaDragon
{
    private const int ArmTicks = 40, FadeIn = 40, ColorHold = 12, FadeOut = 20;
    private int solidity, fadeTicks, finaleCueStart = -1;
    private bool barrage, preparingPass;

    // Visual only. Portal visibility and contact arming stay independent of this fade.
    internal float BarrageOpacity => 1f - .4f * IsharmlaRules.Smooth(fadeTicks / (float)FadeIn);

    // Classify the entire move. A pass can fire shots or have a harmless
    // windup without granting a fade. Atomic breath stays in full color.
    private bool IsPureBarrage(bool mounted) => (TideMotion)Pattern switch
    {
        TideMotion.Breach => !mounted,
        TideMotion.AtomicBreath or TideMotion.Spiral => false,
        TideMotion.Broadside or TideMotion.Gate or TideMotion.Undertow or TideMotion.BreachDash => false,
        _ => true
    };

    private void BeginFinaleCue(int start)
    {
        if (!Authority || finaleCueStart == start) return;
        finaleCueStart = start;
        SweepDirection = Vector2.Zero;
        NPC.netUpdate = true;
    }

    private void BarrageFrame(int age, int duration)
    {
        // Restart from the local attack clock even on consecutive identical moves.
        // Contact stays off through both fades and the short full-color interval.
        barrage = true;
        int remaining = duration - age - 1;
        fadeTicks = Math.Clamp(Math.Min(age - ColorHold, remaining * FadeIn / FadeOut), 0, FadeIn);
    }

    private void UpdateContact()
    {
        bool solid = !barrage && (preparingPass || ContactActive);
        solidity = solid ? Math.Min(ArmTicks, solidity + 1) : 0;
        ContactActive &= solidity == ArmTicks;
        NPC.damage = ContactActive
            ? (Boss.Stage == TideStage.LastTide ? NPC.defDamage * 6 / 5 : NPC.defDamage)
            : 0;
    }
}
