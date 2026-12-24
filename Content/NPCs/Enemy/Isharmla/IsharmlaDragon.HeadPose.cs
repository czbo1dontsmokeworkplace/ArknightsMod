using System;
using Microsoft.Xna.Framework;

namespace ArknightsMod.Content.NPCs.Enemy.Isharmla;

// A visual pose only. It follows the synchronized attack phase without touching
// the collision state, the committed fan lanes, or the final ray's aim.
public sealed partial class IsharmlaDragon
{
    private void UpdateHeadPose()
    {
        float lower = -.035f, breath = 0f;
        if (Dying == 0 && Boss is { Transition: 0 } boss && boss.Stage is not (TideStage.LastSong or TideStage.Finale))
        {
            float open = 0f;
            if (Pattern == (int)TideMotion.AtomicBreath && boss.Stage == TideStage.LastTide)
            {
                int fireAge = LocalTimer - FinalBreathStart;
                if (fireAge >= 0 && LocalTimer < FinalBreathEnd)
                {
                    open = .52f + MathF.Sin(fireAge * .18f) * .023f;
                    breath = .83f + MathF.Sin(fireAge * .26f) * .12f;
                }
                else if (LocalTimer >= FinalBreathGatherStart && fireAge < 0)
                {
                    open = Jaw;
                    breath = .32f * IsharmlaRules.Smooth((Charge - .48f) / .52f);
                }
            }
            else if (FanPattern)
            {
                int fireAge = LocalTimer - FanBurstFire;
                int live = fanUsesSouls ? SoulSalvoCount * SoulSalvoInterval : IsharmlaFanPulse.GlowTicks;
                if (fireAge >= 0 && fireAge < live)
                {
                    float release = 1f - IsharmlaRules.Smooth((fireAge - live + 11) / 11f);
                    open = (.45f + MathF.Sin(fireAge * .41f) * .032f) * release;
                    breath = (.88f + MathF.Sin(fireAge * .45f) * .11f) * release;
                }
                else if (fireAge < 0 && LocalTimer >= FanBurstAim)
                {
                    open = Jaw;
                    breath = .27f * IsharmlaRules.Smooth((Charge - .5f) / .5f);
                }
            }
            else if (PassPattern && SweepDirection.LengthSquared() > .5f)
            {
                // Open on the telegraph, clamp down once as contact begins,
                // then settle rather than holding a gaping jaw through the pass.
                int beat = PassBeat;
                if (beat >= PassLock && beat < PassLaunch + 17)
                    open = .46f * IsharmlaRules.Smooth((beat - PassLock) / 27f) *
                        (1f - IsharmlaRules.Smooth((beat - PassLaunch - 3) / 10f));
            }
            else
                open = ContactActive ? .27f + Charge * .1f : Charge * .21f;
            lower += Math.Clamp(open * .80f, 0f, .46f);
        }

        HeadJawPose = MathHelper.Lerp(HeadJawPose, lower, lower < HeadJawPose ? .31f : .23f);
        HeadBreathPose = MathHelper.Lerp(HeadBreathPose, Math.Clamp(breath, 0f, 1f), breath > HeadBreathPose ? .34f : .23f);
        if (HeadBreathPose < .001f) HeadBreathPose = 0f;
    }
}
