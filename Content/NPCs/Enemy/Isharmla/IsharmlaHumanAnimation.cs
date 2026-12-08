using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;

namespace ArknightsMod.Content.NPCs.Enemy.Isharmla;

// Isharmla3-Sheet: 110×102 cells. Five empty separator/final slots are excluded
// from the repacked atlas; each retained source cell is otherwise pixel-identical.
internal static class IsharmlaHumanAnimation
{
    internal const int FrameCount = 132, Width = 110, Height = 102, Pad = 3, Columns = 12;
    private static readonly Vector2 Pivot = new(52f, 41f);
    internal const float Scale = 1.18f; // 78px neutral artwork ≃ 92px in the encounter.

    internal static Rectangle FrameBounds(int frame)
    {
        frame = Math.Clamp(frame, 0, FrameCount - 1);
        return new Rectangle(frame % Columns * (Width + 2 * Pad) + Pad, frame / Columns * (Height + 2 * Pad) + Pad, Width, Height);
    }

    private static int Loop(int low, int high, int ticks, int hold) =>
        low + (Math.Max(0, ticks) / hold) % (high - low + 1);

    private static int Run(int low, int high, int age, int duration)
        => low + (int)Math.Clamp((long)age * (high - low + 1) / Math.Max(1, duration), 0, high - low);

    internal static int SingerFrame(Isharmla boss, int trailAge = 0)
    {
        if (boss.Transition > 0)
            return Run(49, 64, 85 - boss.Transition, 85);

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
            return Run(49, 64, boss.Timer, 135);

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

    internal static void EmitAsh(Isharmla boss)
    {
        Texture2D sheet = IsharmlaVisuals.Art("IsharmlaHumanAnimation");
        bool mirrored = boss.NPC.spriteDirection < 0;
        Vector2 center = boss.NPC.Center;
        float rotation = FlightAngle(boss.Lean);
        IsharmlaDeathAsh.Emit(sheet, FrameBounds(SingerFrame(boss)), Scale, boss.NPC.velocity, point =>
        {
            point -= Pivot;
            if (mirrored) point.X = -point.X;
            return center + (point * Scale).RotatedBy(rotation);
        });
    }

    private static float FlightAngle(float lean) => MathHelper.Clamp(lean * .28f, -.11f, .11f);

    internal static void Draw(SpriteBatch batch, Vector2 world, Vector2 screen, int frame, int facing, float lean, Color color)
    {
        Texture2D sheet = IsharmlaVisuals.Art("IsharmlaHumanAnimation");
        var flip = facing < 0 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
        Vector2 pivot = facing < 0 ? new Vector2(Width - Pivot.X, Pivot.Y) : Pivot;
        // The new frames carry the pose themselves; only a slight residual flight angle remains.
        batch.Draw(sheet, world - screen, FrameBounds(frame), color,
            FlightAngle(lean), pivot, Scale, flip, 0f);
    }
}
