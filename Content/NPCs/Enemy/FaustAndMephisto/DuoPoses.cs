using System;
using ArknightsMod.Content.OperatorSupport;
using Microsoft.Xna.Framework;

namespace ArknightsMod.Content.NPCs.Enemy.FaustAndMephisto;

// Render the authored poses against the existing fight clocks. Strike and socket
// come from OnAttack and Muzzle, so a delayed cast can hold just before release.
public sealed partial class Faust
{
    private const float PoseScale = .157f;
    private const int RelocationTick = -21;
    private bool AfterHeavy => Shot > 0 && Shot % 3 == 0;
    private bool Recovering => Shot > 0 && NPC.ai[2] < (AfterHeavy ? RelocationTick : 32);
    private AdvancedRig rig;
    private Vector2 socket;

    public void PrepareActor(int cell)
    {
        rig ??= new AdvancedRig("Faust");
        int tick = (int)NPC.ai[2], start = DuoRules.TellStart(FinalPhase);
        bool wind = !Retreating && tick >= start;
        string clip = "Idle";
        float frame = (float)(NPC.frameCounter * .5);
        if (FinalPhase && Shot == 0 && tick < 0)
        {
            clip = "Skill_2";
            frame = Math.Max(0, (42 + tick) * 49f / 42);
        }
        else if (wind || Recovering)
        {
            clip = (wind ? DuoRules.StrongShot(Shot) : AfterHeavy) ? "Skill_1" : "Attack";
            var attack = rig.Find(clip);
            float progress = AfterHeavy ? (tick + 43) / 22f : (tick + 14) / 46f;
            frame = wind ? attack.Strike * Math.Clamp((tick - start) / 58f, 0, 1)
                : MathHelper.Lerp(attack.Strike, attack.Frames.Length - 1, Math.Clamp(progress, 0, 1));
        }
        Vector2 scale = new(NPC.direction * PoseScale, PoseScale);
        var pose = rig.Find(clip);
        socket = NPC.Bottom + pose.Anchor(frame % pose.Frames.Length) * scale;
        rig.Prepare(cell, pose, frame, scale, 0);
    }
}

public sealed partial class Mephisto
{
    private const float PoseScale = .154f;
    private AdvancedRig rig;
    private Vector2 socket;
    private bool commanded;

    public void PrepareActor(int cell)
    {
        rig ??= new AdvancedRig("Mephisto");
        float tick = NPC.ai[1];
        bool walking = Math.Abs(NPC.velocity.X) > .35f;
        string clip = walking ? "Move" : "Idle";
        float frame = (float)(NPC.frameCounter * .5);
        if (Retreating)
        {
            clip = "Die";
            frame = Math.Min(1, tick / DuoRules.RetreatTicks) * (rig.Find(clip).Frames.Length - 1);
        }
        else if (tick >= DuoRules.CommandWindup || commanded && tick < 65)
        {
            clip = "Attack";
            var attack = rig.Find(clip);
            frame = tick >= DuoRules.CommandWindup
                ? (attack.Strike - 1) * Math.Min(1, (tick - DuoRules.CommandWindup) / (DuoRules.HealInterval - DuoRules.CommandWindup))
                : MathHelper.Lerp(attack.Strike, attack.Frames.Length - 1, tick / 65);
        }
        Vector2 scale = new(NPC.direction * PoseScale, PoseScale);
        var pose = rig.Find(clip);
        socket = NPC.Bottom + pose.Anchor(frame % pose.Frames.Length) * scale;
        rig.Prepare(cell, pose, frame, scale, 0);
    }
}
