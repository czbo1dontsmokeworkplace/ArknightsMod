using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;

namespace ArknightsMod.Content.NPCs.Enemy.Isharmla;

public sealed partial class Isharmla
{
    internal const int CovenantStyleStart = 240, NetsPerPhase = 5, Groups = 3;
    internal const int PhaseTicks = 150, CovenantNetTicks = Groups * PhaseTicks;
    internal const int FirstTell = 6, TellStep = 12, StrikeStep = 7, FirstStrike = 86;
    // The DoG wall's 30 / .35 charge and 3 * .88^t flash give nine damaging ticks.
    internal const int BeamDuration = 20, CovenantTail = BeamDuration - 9;
    private int lastCovenantCue = -1, lastWarning = -1;
    internal static int Tell(int n) => FirstTell + n * TellStep;
    internal static int Fire(int n) => FirstTell + FirstStrike + n * StrikeStep;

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

        // One short sidestep per group. All five banks reference this world point,
        // even if the target moves, dies or another player becomes the nearest.
        if (net == 0)
        {
            int side = player.Center.X < 400 ? 1 : player.Center.X > Main.maxTilesX * 16f - 400 ? -1 :
                ((group + Encounter + (last ? 1 : 0)) & 1) == 0 ? 1 : -1;
            PhraseAnchor = player.Center + Vector2.UnitX * (138 * side);
            NPC.netUpdate = true;
        }
        Vector2 center = PhraseAnchor;
        Vector2 worldMax = new(Main.maxTilesX * 16f - 32f, Main.maxTilesY * 16f - 32f);
        int delay = Fire(net) - Tell(net);
        // The first pair crosses the player's original position even when tilted.
        // Keep all offsets perpendicular to their beams so the gap works at any angle.
        float mirror = ((Encounter + group + (last ? 1 : 0)) & 1) == 0 ? 1 : -1;
        float lean = group switch { 0 => 7f, 1 => -13f, _ => 18f };
        if (net == 0)
        {
            Pair(90f + lean, 138f * MathF.Cos(MathHelper.ToRadians(lean)));
            return;
        }

        // Each group has a different silhouette. A counter-current follows each
        // bank, then two wider pairs close the sequence without tracking the player.
        switch (group, net)
        {
            // Breaking waves from opposite sides, ending in a diagonal crossing.
            case (0, 1): Bank(34, -440, -192, 340); break;
            case (0, 2): Bank(-29, 470, 210, -360); break;
            case (0, 3): Pair(73, 372); Pair(-67, 505); break;
            case (0, 4): Pair(39, 164); Pair(-43, 180); break;

            // Shallow alternating waves, then a narrow oblique channel.
            case (1, 1): Bank(12, -385, -154, 305); break;
            case (1, 2): Bank(-8, 405, 148, -286); break;
            case (1, 3): Pair(48, 275); Pair(-34, 400); break;
            case (1, 4): Pair(61, 181); Pair(55, 480); break;

            // A split fan folds back from the outer lanes toward the opening.
            case (2, 1): Bank(58, -510, -240, 410); break;
            case (2, 2): Bank(-51, 515, 230, -420); break;
            case (2, 3): Pair(22, 320); Pair(-16, 290); break;
            case (2, 4): Pair(28, 153); Pair(-24, 162); break;
        }

        void Pair(float angle, float gap)
        {
            Beam(angle, -gap);
            Beam(angle, gap);
        }

        void Bank(float angle, float a, float b, float c)
        {
            Beam(angle - 3, a);
            Beam(angle, b);
            Beam(angle + 4, c);
        }

        void Beam(float degrees, float offset)
        {
            Vector2 axis = MathHelper.ToRadians(degrees * mirror).ToRotationVector2();
            Vector2 origin = center + new Vector2(-axis.Y, axis.X) * offset;
            float from = -2100f, to = 2100f;
            if (!Clip(origin.X, axis.X, worldMax.X, ref from, ref to) ||
                !Clip(origin.Y, axis.Y, worldMax.Y, ref from, ref to) || to - from < 12f) return;
            SpawnShot(TideShot.Lattice, origin + axis * from, axis, last ? 158 : 145, delay,
                to - from, 27f, BeamDuration, style: CovenantStyleStart + cue, target: center);
        }
    }

    internal void DrawRefuge()
    {
        int beat = Timer % PhaseTicks;
        if (beat < FirstTell || beat >= Fire(NetsPerPhase - 1) + BeamDuration) return;
        float pulse = .5f + .5f * MathF.Cos(beat * .18f);
        var foam = new Color(76, 231, 195, 0);
        IsharmlaVisuals.Orb(PhraseAnchor, new Vector2(94), foam * (.22f + .12f * pulse));
        // Leave the sides open so the player can see the route into the gap.
        for (int side = -1; side <= 1; side += 2)
        {
            Vector2 prev = PhraseAnchor + new Vector2(-54, side * 46);
            for (int n = 1; n <= 28; n++)
            {
                float t = n / 28f;
                float crest = MathF.Sin(t * MathHelper.Pi);
                float ripple = MathF.Sin(t * 7f + side * beat * .095f);
                Vector2 next = PhraseAnchor + new Vector2(t * 108 - 54,
                    side * (46 + crest * (9 + pulse * 4 + ripple * 3)));
                IsharmlaVisuals.Line(prev, next, foam * (.72f + .28f * crest), 1f + 2f * crest);
                prev = next;
            }
        }
    }

    internal void PlayCovenantIgnition(int style)
    {
        int cue = style - CovenantStyleStart + (Stage == TideStage.LastNet ? Groups * NetsPerPhase : 0);
        if (Main.dedServ || !CovenantNetActive || cue <= lastCovenantCue) return;
        lastCovenantCue = cue;
        int phase = cue / NetsPerPhase % Groups;
        SoundEngine.PlaySound(SoundID.Item122 with { Pitch = -.29f + phase * .19f, Volume = .65f, MaxInstances = 3 },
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
