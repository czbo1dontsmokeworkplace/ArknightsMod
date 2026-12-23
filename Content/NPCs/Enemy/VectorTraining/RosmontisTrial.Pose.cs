using System;
using ArknightsMod.Content.OperatorSupport;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;

namespace ArknightsMod.Content.NPCs.Enemy.VectorTraining;

public sealed partial class RosmontisTrial
{
    private AdvancedRig rig;
    private float lean;
    private int Facing => NPC.direction == -1 ? -1 : 1;

    private (string clip, float frame) Pose()
    {
        int t = Time;
        if (Action == Move.Deploy) return ("Start", Math.Clamp(t * .375f, 0, 29));
        if (Action == Move.Leap && t >= Drop)
            return ("Start", Math.Clamp(7 + (t - Impact) * .46f, 2, 29));
        if (Action == Move.Shift || Action == Move.Mark || Action == Move.Barrage)
            return ("Skill_3_Loop", t * .5f);
        if (Action is Move.Twin or Move.Fault or Move.Wall)
            return ("Skill_2", Math.Min(93, t * .54f));
        if (Action == Move.Throw) return (t / 44 % 2 == 0 ? "Attack_A" : "Attack_B", (t % 44) * 1.43f);
        if (Action == Move.Press) return ("Attack_B", Math.Min(62, t * .58f));
        return ("Idle", (float)(Main.GameUpdateCount % 360) / 2f);
    }

    public void PrepareActor(int cell)
    {
        if (!Active) return;
        rig ??= new AdvancedRig("Rosmontis");
        var (name, frame) = Pose();
        var clip = rig.Find(name);
        float size = RigHeight / AdvancedOperatorDispatcher.Data(AdvancedOperatorDispatcher.Rosmontis).Height;
        var scale = new Vector2(Facing * size, size);
        lean = Action == Move.Leap && Time < Lift ? Smooth(Time / (float)Lift) * .085f : 0;
        if (Action != Move.Advance)
        {
            rig.Prepare(cell, clip, frame, scale, lean * Facing);
            return;
        }

        // Only modify the two leg chains in this instance of the existing idle mesh.
        // The lower boot stays planted through the support half of the stride.
        Span<Vector2> offsets = stackalloc Vector2[340];
        offsets.Clear();
        var shape = clip.Frames[(int)frame % clip.Frames.Length].Shape;
        if (shape == clip.Frames[0].Shape && shape.UV.Length >= 340)
        {
            for (int leg = 0; leg < 2; leg++)
            {
                float angle = stride + leg * MathHelper.Pi;
                float lift = Math.Max(0, MathF.Cos(angle));
                Vector2 step = new(11f * MathF.Sin(angle) * Facing, -9f * lift);
                // Boot, toe and thigh layers of the front rig, in draw order.
                int first = 316 + 12 * leg;
                offsets.Slice(first, 8).Fill(step);
                offsets.Slice(first + 8, 4).Fill(step * .48f);
            }
        }
        rig.Prepare(cell, clip, frame, scale, .021f * Facing, offsets);
    }

    public override bool PreDraw(SpriteBatch sb, Vector2 screenPos, Color drawColor)
    {
        if (!Active || rig == null) return false;
        Vector2 at = NPC.Bottom - screenPos;
        float dip = 0;
        if (Action == Move.Advance) dip = -MathF.Abs(MathF.Sin(stride)) * 3;
        if (Action == Move.Leap && Time < Lift) dip = 11 * Smooth(Time / (float)Lift);
        if (!Air)
        {
            for (int j = 0; j < 6; j++)
            {
                Vector2 half = new(102 - 9*j,0);
                VectorOrdnance.Line(sb, at-half, at+half, 3+j*2, Color.Black * .10f);
            }
        }
        rig.Draw(at + new Vector2(0, dip - 2), Color.Lerp(drawColor, Color.White, .85f));
        return false;
    }
}
