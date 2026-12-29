using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;

namespace ArknightsMod.Content.NPCs.Enemy.Isharmla;

// Isharmla3-Sheet: 110×102 cells. Five empty separator/final slots are excluded
// from the repacked atlas; each retained source cell is otherwise pixel-identical.
internal static class IsharmlaHumanAnimation
{
    private const int GroundFrames = 132, Width = 110, Height = 102, Pad = 3, Columns = 12;
    private static readonly Vector2 Pivot = new(52f, 41f);
    // Isharmla5-Sheet, zero-based cells 136..158. Keep the full canvas so the
    // upward motion survives. The ground atlas trimmed 24 px left and 26 px above.
    private const int FlightWidth = 152, FlightHeight = 144, FlightColumns = 8;
    private const int TurnFrames = 18, HoverFrames = 5;
    private static readonly Vector2 FlightPivot = Pivot + new Vector2(24, 26);
    internal const float Scale = 1f; // Draw the human form at the atlas's native pixel size.

    internal static bool InFlight(int frame) => frame >= GroundFrames;
    internal static bool Turning(int frame) => InFlight(frame) && frame < GroundFrames + TurnFrames;

    internal static Rectangle FrameBounds(int frame)
    {
        if (InFlight(frame))
        {
            int cell = Math.Min(frame - GroundFrames, TurnFrames + HoverFrames - 1);
            return new Rectangle(cell % FlightColumns * FlightWidth, cell / FlightColumns * FlightHeight, FlightWidth, FlightHeight);
        }
        frame = Math.Max(0, frame);
        return new Rectangle(frame % Columns * (Width + 2 * Pad) + Pad, frame / Columns * (Height + 2 * Pad) + Pad, Width, Height);
    }

    private static int Loop(int low, int high, int ticks, int hold) =>
        low + (Math.Max(0, ticks) / hold) % (high - low + 1);

    private static int Run(int low, int high, int age, int duration)
        => low + (int)Math.Clamp((long)age * (high - low + 1) / Math.Max(1, duration), 0, high - low);

    internal static int SingerFrame(Isharmla boss, int trailAge = 0)
    {
        if (boss.Stage == TideStage.Leviathan)
        {
            // Transition counts down, then Timer starts at zero. Use one clock
            // across that boundary, including for clients joining mid-animation.
            int age = IsharmlaRules.ArrivalWarning + (boss.Transition > 0 ? -boss.Transition : boss.Timer);
            if (age < IsharmlaRules.TakeoffTicks)
                return GroundFrames + Run(0, TurnFrames - 1, age, IsharmlaRules.TakeoffTicks);
            int beat = (age - IsharmlaRules.TakeoffTicks) / 7 % (2 * (HoverFrames - 1));
            return GroundFrames + TurnFrames + HoverFrames - 1 - Math.Abs(beat - (HoverFrames - 1));
        }

        if (boss.Transition > 0)
            return Run(49, 64, 85 - boss.Transition, 85);

        if (boss.Stage == TideStage.Cantor && boss.ShoreCastAge is >= 0 and < Isharmla.ShoreCastLength)
            return Run(18, 64, boss.ShoreCastAge, Isharmla.ShoreCastLength);

        if (boss.Dashing)
            return MainDashFrame(boss.StepBeat - Isharmla.SoloDashStart - trailAge);

        if (boss.SoloDashWarning)
            return MainDashFrame(boss.StepBeat - Isharmla.SoloDashStart);

        if (boss.Attack == 2 && boss.Stage is TideStage.Cantor or TideStage.LastSong)
        {
            int age = boss.StepBeat - Isharmla.SoloDashStart;
            if (age >= Isharmla.SoloDashDuration && age < Isharmla.SoloDashDuration + 15)
                return MainDashFrame(age);
        }

        if (boss.Stage == TideStage.Finale)
        {
            int elapsed = IsharmlaFinale.Elapsed(boss);
            if (elapsed < IsharmlaFinale.DissolveTicks) return Run(49, 64, elapsed, IsharmlaFinale.DissolveTicks);
            if (boss.Timer < IsharmlaFinale.Coda + 540) return Loop(88, 108, elapsed, 6);
            int fade = boss.Timer - (IsharmlaRules.FinaleTime - 150);
            return fade < 0 ? Loop(18, 64, elapsed, 5) : Run(49, 64, fade, 140);
        }

        if (boss.Gesture > .055f)
            return Loop(18, 64, boss.Cast, 5);

        if (boss.Mounted)
            return Loop(88, 108, boss.Timer, 6);

        return Loop(0, 17, boss.Timer, 7);
    }

    internal static int MainDashFrame(int age) => age switch
    {
        < 0 => Run(65, 68, age + Isharmla.SoloDashStart - Isharmla.SoloDashLock,
            Isharmla.SoloDashStart - Isharmla.SoloDashLock),
        < Isharmla.SoloDashDuration => Run(69, 83, age, Isharmla.SoloDashDuration),
        _ => Run(84, 87, age - Isharmla.SoloDashDuration, 15)
    };

    internal static int EchoFrame(int age, int warning) => age switch
    {
        < 0 => Run(109, 112, age + warning, warning),
        < Isharmla.SoloDashDuration => Run(113, 120, age, Isharmla.SoloDashDuration),
        _ => Run(121, 131, age - Isharmla.SoloDashDuration, 18)
    };

    private static float FlightAngle(float lean) => MathHelper.Clamp(lean * .28f, -.11f, .11f);

    internal static void Draw(SpriteBatch batch, Vector2 world, Vector2 screen, int frame, int facing, float lean, Color color)
    {
        bool flying = InFlight(frame);
        Texture2D sheet = IsharmlaVisuals.Art(flying ? "IsharmlaTakeoff" : "IsharmlaHumanAnimation");
        Rectangle source = FrameBounds(frame);
        var flip = facing < 0 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
        Vector2 pivot = flying ? FlightPivot : Pivot;
        if (facing < 0) pivot.X = source.Width - pivot.X;
        // The new frames carry the pose themselves; only a slight residual flight angle remains.
        batch.Draw(sheet, world - screen, source, color,
            FlightAngle(lean), pivot, Scale, flip, 0f);
    }
}
