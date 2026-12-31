using System;
using Microsoft.Xna.Framework;
using Terraria;

namespace ArknightsMod.Content.NPCs.Enemy.Isharmla;

public sealed partial class IsharmlaDragon
{
    private const int FadeTicks = 30, SolidGrace = 10;
    private int solidity, barrageAge = -1, finaleCueStart = -1;
    private bool spectralBarrage, preparingPass;
    private readonly bool[] waitingForClear = new bool[Main.maxPlayers];

    // Portal seams can interrupt incoming hits. Fading for a barrage never does.
    internal float PortalVisibility => Spine.Initialized ? Spine.Visibility(0) : 1;
    internal float BodyOpacity => MathHelper.Lerp(.16f, 1f, IsharmlaRules.Smooth(solidity / (float)FadeTicks));

    private bool StartsWithBarrage(bool mounted) => (TideMotion)Pattern switch
    {
        TideMotion.Breach => !mounted,
        TideMotion.Broadside or TideMotion.Gate or TideMotion.Undertow or TideMotion.BreachDash => false,
        _ => true
    };

    // The score is fixed. Only the dragon's posture is rolled, once per
    // barrage on the authority. A client waiting for a new cue stays harmless.
    private void BeginFinaleCue(int start, bool barrage)
    {
        if (!Authority || finaleCueStart == start) return;
        finaleCueStart = start;
        spectralBarrage = barrage && Main.rand.NextBool();
        SweepDirection = Vector2.Zero;
        NPC.netUpdate = true;
    }

    private void BarrageFlight(ref Vector2 destination, ref float speed, ref float turn)
    {
        // Bank slowly through the authored waypoints. The solid alternative
        // gets one short approach to a snapshot, with no continuous pursuit.
        bool approach = !spectralBarrage && barrageAge is >= 30 and < 84;
        if (approach) destination = Aim;
        speed = Math.Min(speed, spectralBarrage ? 9f : approach ? 17f : 14f);
        turn = Math.Min(turn, spectralBarrage ? .013f : approach ? .033f : .022f);
    }

    private void UpdateContact()
    {
        bool barrage = barrageAge >= 0;
        bool solid = barrage ? !spectralBarrage : preparingPass || ContactActive;
        // Cut damage on the first fading tick. When returning to solid form,
        // spend ten ticks fully visible before enabling collision.
        solidity = solid ? Math.Min(FadeTicks + SolidGrace, solidity + 1)
            : Math.Max(0, Math.Min(FadeTicks, solidity) - 1);
        ContactActive = solid && solidity == FadeTicks + SolidGrace && (barrage || ContactActive);
        NPC.damage = ContactActive
            ? (Boss.Stage == TideStage.LastTide ? NPC.defDamage * 6 / 5 : NPC.defDamage)
            : 0;

        // Don't hit someone who was already inside the fading silhouette.
        // A warned dash has its own locked lane and arming rules.
        if (!barrage || !solid) return;
        foreach (Player player in Main.ActivePlayers)
        {
            int id = player.whoAmI;
            if (!ContactActive || waitingForClear[id])
                waitingForClear[id] = OverlapsFront(player);
        }
    }

    private bool OverlapsFront(Player player)
    {
        Rectangle area = player.Hitbox;
        area.Inflate(12, 12);
        if (area.Intersects(NPC.Hitbox)) return true;
        foreach (NPC part in Main.ActiveNPCs)
            if (part.ModNPC is IsharmlaSegment segment && segment.HeadIndex == NPC.whoAmI &&
                segment.Encounter == Encounter && segment.Order <= 3 && area.Intersects(part.Hitbox)) return true;
        return false;
    }

    internal bool CanTouch(Player player) => Contact && (barrageAge < 0 || !waitingForClear[player.whoAmI]);
}
