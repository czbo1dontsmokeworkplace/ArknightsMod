using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;

namespace ArknightsMod.Content.NPCs.Enemy.Isharmla;

public sealed partial class Isharmla
{
    internal const int CovenantStyleStart = 240, NetsPerPhase = 4, Groups = 3;
    internal const int FirstTell = 6, TellStep = 14;
    internal const int BeamDuration = 204, CovenantTail = 18, WaterRise = 6;
    private int lastCovenantCue = -1, lastWarning = -1;
    internal static int Tell(int n) => FirstTell + n * TellStep;
    internal static int Fire(int n) => Tell(n) + 62;
    internal static readonly int PhaseTicks = Fire(NetsPerPhase - 1) + BeamDuration + 14;
    internal static readonly int CovenantNetTicks = Groups * PhaseTicks;

    private void RunCovenantNet(Player player)
    {
        NPC.dontTakeDamage = true;
        NPC.damage = 0;
        NPC.velocity = Vector2.Zero;
        bool last = Stage == TideStage.LastNet;
        if (Timer >= CovenantNetTicks)
        {
            if (Authority)
            {
                if (last) ChangeStage(TideStage.Finale, 90, player);
                else ChangeStage(TideStage.LastTide, 0, player);
            }
            return;
        }
        int group = Timer / PhaseTicks, beat = Timer % PhaseTicks;
        if (beat < FirstTell || (beat - FirstTell) % TellStep != 0) return;
        int net = (beat - FirstTell) / TellStep;
        if (net >= NetsPerPhase) return;
        int cue = group * NetsPerPhase + net;
        int audioId = cue + (last ? Groups * NetsPerPhase : 0);
        if (!Main.dedServ && audioId > lastWarning)
        {
            lastWarning = audioId;
            SoundEngine.PlaySound(SoundID.Item15 with { Pitch = -.55f + .15f * net, Volume = .62f, MaxInstances = 3 },
                Main.LocalPlayer.Center);
        }
        if (!Authority) return;

        // One short sidestep per group. All four banks reference this world point,
        // even if the target moves, dies or another player becomes the nearest.
        if (net == 0)
        {
            int side = player.Center.X < 400 ? 1 : player.Center.X > Main.maxTilesX * 16f - 400 ? -1 :
                ((group + Encounter + (last ? 1 : 0)) & 1) == 0 ? 1 : -1;
            PhraseAnchor = player.Center + Vector2.UnitX * (138 * side);
            NPC.netUpdate = true;
        }
        // Parallel streams give a continuous, slanted safe route. On the
        // final reprise the streams fall vertically and are more closely spaced.
        float slope = last ? 0f : (group == 1 ? -.38f : group == 2 ? .44f : .28f);
        if ((Encounter & 1) == 0) slope = -slope;
        float offset = (last ? 202 : 226) + net * (last ? 174 : 211);
        for (int sign = -1; sign <= 1; sign += 2)
            RainLane(PhraseAnchor, slope, sign * offset, last ? TideDamage.Surge : TideDamage.Blast, Fire(net) - Tell(net),
                last ? 118 : 110, BeamDuration, CovenantStyleStart + cue);
    }

    internal void RainLane(Vector2 center, float slope, float offset, int damage, int delay,
        float width, int duration, int style = 0)
    {
        if (!Authority) return;
        Vector2 axis = new Vector2(slope, 1).SafeNormalize(Vector2.UnitY);
        Vector2 origin = center + new Vector2(axis.Y, -axis.X) * offset;
        float from = -2200, to = 2200;
        if (!Clip(origin.X, axis.X, Main.maxTilesX * 16f - 32f, ref from, ref to) ||
            !Clip(origin.Y, axis.Y, Main.maxTilesY * 16f - 32f, ref from, ref to) || to - from < width) return;
        SpawnShot(TideShot.Lattice, origin + axis * from, axis, damage, delay,
            to - from, width, duration, style: style, target: center);
    }

    internal void DrawRefuge()
    {
        int beat = Timer % PhaseTicks;
        if (beat < FirstTell || beat >= Fire(NetsPerPhase - 1) + BeamDuration) return;
        float pulse = .5f + .5f * MathF.Cos(beat * .18f);
        var foam = new Color(76, 231, 195, 0);
        IsharmlaVisuals.Orb(PhraseAnchor, new Vector2(94), foam * (.22f + .12f * pulse));
    }

    internal void PlayCovenantIgnition(int style)
    {
        int cue = style - CovenantStyleStart + (Stage == TideStage.LastNet ? Groups * NetsPerPhase : 0);
        if (Main.dedServ || !CovenantNetActive || cue <= lastCovenantCue) return;
        lastCovenantCue = cue;
        int phase = cue / NetsPerPhase % Groups;
        SoundEngine.PlaySound(SoundID.Splash with { Pitch = -.29f + phase * .19f, Volume = .65f, MaxInstances = 3 },
            Main.LocalPlayer.Center);
        IsharmlaVisuals.Shake(phase == 2 ? 2.8f : 1.7f);
    }

    private static bool Clip(float origin, float direction, float upper, ref float from, ref float to)
    {
        if (Math.Abs(direction) < .0001f) return origin >= 32f && origin <= upper;
        float a = (32f - origin) / direction, b = (upper - origin) / direction;
        from = Math.Max(from, Math.Min(a, b));
        to = Math.Min(to, Math.Max(a, b));
        return to > from;
    }
}
