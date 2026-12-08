using System;
using Microsoft.Xna.Framework;
using Terraria;

namespace ArknightsMod.Content.NPCs.Enemy.FaustAndMephisto;

// All unspecified timings and support-unit numbers are tuning values, not additions to the move set.
internal static class DuoRules
{
    internal const int MephistoMasterLife = 3400, FaustMasterLife = 2500;
    internal const int HealInterval = 218, CommandWindup = 174, TurretInterval = 394;
    internal const int TurretShotInterval = 246, RetreatTicks = 83, RallyTicks = 115;
    internal const int DustDuration = 150, DustInterval = 15, DustDamage = 3;
    internal const int SupportCap = 6, BallistaCap = 2;
    internal const float EscapeRadius = 1900, WarningRadius = 1500;
    internal const int EscapeGrace = 180;
    internal static int ShotInterval(bool finalPhase) => finalPhase ? 105 : 152;
    internal static int TellStart(bool finalPhase) => ShotInterval(finalPhase) - 58;
    internal static int LockTick(bool finalPhase) => ShotInterval(finalPhase) - 30;
    internal static float TellPower(int tick, bool finalPhase)
    {
        int start = TellStart(finalPhase), lockTick = LockTick(finalPhase);
        if (tick < start || tick > ShotInterval(finalPhase)) return 0;
        if (tick >= lockTick) return MathHelper.Lerp(.88f, .58f, (tick - lockTick) / 30f);
        return MathHelper.Lerp(.17f, .72f, (tick - start) / (float)(lockTick - start));
    }
    internal static int Life(int master, bool expert, bool masterMode, float balance = 1) =>
        Math.Max(1, (int)(master * (masterMode ? 1f : expert ? .75f : .5f) * balance));
    internal static int Attack => Main.masterMode ? 102 : Main.expertMode ? 76 : 53;
    internal static float TurretMultiplier(int count) => 1f - Math.Clamp(count, 0, BallistaCap) * .14f;
    internal static bool StrongShot(int shot) => shot % 3 == 2;

    // Swept box intersection: return the first contact along a segment, including its starting point.
    // This also prevents fast arrows/medicine from tunnelling through a player between updates.
    internal static bool SegmentHit(Vector2 start, Vector2 end, Rectangle box, float padding, out float time)
    {
        Vector2 delta = end - start;
        float enter = 0, leave = 1;
        bool Axis(float origin, float motion, float low, float high)
        {
            if (Math.Abs(motion) < .0001f) return origin >= low && origin <= high;
            float a = (low - origin) / motion, b = (high - origin) / motion;
            if (a > b) (a, b) = (b, a);
            enter = Math.Max(enter, a); leave = Math.Min(leave, b);
            return enter <= leave;
        }
        bool result = Axis(start.X, delta.X, box.Left - padding, box.Right + padding) &&
                      Axis(start.Y, delta.Y, box.Top - padding, box.Bottom + padding);
        time = enter;
        return result;
    }
}
