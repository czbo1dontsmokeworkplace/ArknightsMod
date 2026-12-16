using Microsoft.Xna.Framework;

namespace ArknightsMod.Content.Projectiles.Guard.Reaper;

// The author's Lost and Found hand animation only. Values are blade angles at 30 Hz.
internal static class ReaperMotion
{
    internal readonly record struct Clip(float Duration, float Event, float[] BladeAxis);
    internal static float At(Clip c, float progress)
    {
        float i = MathHelper.Clamp(progress,0f,1f)*(c.BladeAxis.Length-1);
        int a = System.Math.Min(c.BladeAxis.Length-2,(int)i);
        return MathHelper.Lerp(c.BladeAxis[a],c.BladeAxis[a+1],i-a);
    }
    internal static readonly Clip[] Clips =
    [
        new(1.33333f, 0.53330f, // Attack
            [-2.66459f, -2.65141f, -2.58833f, -2.49193f, -2.37366f, -2.24620f, -2.35364f, -2.48893f, -2.64457f, -2.79018f, -2.88431f, -2.91711f, -2.94208f, -2.86030f, -0.18700f, 0.45165f, 1.76298f, 3.21897f, 4.16352f, 4.80614f, 5.18900f, 5.33617f, 5.41965f, 5.45309f, 5.12433f, 4.66202f, 4.29383f, 3.90432f, 3.62895f, 3.45126f, 3.24432f, 3.30048f, 3.30819f, 3.32575f, 3.35535f, 3.40517f, 3.46159f, 3.51536f, 3.56456f, 3.59549f, 3.62128f]),
        new(1.33333f, 0.50000f, // Skill_1
            [-2.66459f, -2.65141f, -2.58833f, -2.49193f, -2.37366f, -2.24620f, -2.35364f, -2.48893f, -2.64457f, -2.79018f, -2.88431f, -2.91711f, -2.94208f, -2.86030f, -0.18700f, 0.55126f, 1.92908f, 4.74439f, 5.28160f, 5.47863f, 5.59342f, 5.49820f, 5.46335f, 5.45309f, 4.71173f, 3.83683f, 3.37482f, 2.89151f, 2.24188f, 1.49393f, -0.25584f, -0.74741f, -1.19270f, -1.56720f, -1.87939f, -2.12707f, -2.32547f, -2.47701f, -2.57360f, -2.64143f, -2.66146f]),
        new(0.33333f, -1.00000f, // Skill_2_Start
            [-2.66459f, -2.66088f, -2.62954f, -2.75325f, -3.36046f, -4.06296f, -4.75833f, -5.45089f, -6.09171f, -6.60879f, -6.85916f]),
        new(0.66667f, 0.20000f, // Skill_2_Attack
            [-0.57597f, -0.67648f, -0.81631f, -0.96367f, -1.09675f, -1.18178f, 0.41119f, 1.92507f, 2.39030f, 2.84000f, 2.84449f, 2.72387f, 2.55122f, 2.43943f, 2.27185f, 1.95118f, 1.56191f, 1.11818f, 0.37232f, -0.25274f, -0.57597f]),
        new(0.33333f, -1.00000f, // Skill_2_End
            [-0.57597f, -0.21293f, 0.46345f, 1.22070f, 1.90757f, 2.29593f, 2.95229f, 3.43215f, 3.52189f, 3.57738f, 3.61859f]),
    ];
}
