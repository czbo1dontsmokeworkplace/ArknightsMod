using System;
using System.Collections.Generic;

namespace ArknightsMod.Content.NPCs.Enemy.Crazelyseon;

public sealed partial class Crazelyseon
{
    private enum Family { Flight, Garden, Signature, Gravity }
    private readonly record struct Score(Move Move, Family Group, int Variant, int Length, Motif A = default, Motif B = default);
    private readonly Repertoire repertoire = new();
    private static readonly Score[][] Scores = [Build(1), Build(2), Build(3), Build(4), Build(5)];

    private static Score[] Build(int phase)
    {
        var list = new List<Score>();
        // Pair a directional pattern with a sparse one. Cages and returning dashes
        // deliberately avoid full grids, crossfire and converging rings.
        (Motif, Motif)[] pairs = [
            (Motif.Sides, Motif.Rosette), (Motif.Cradle, Motif.Return),
            (Motif.Tide, Motif.Counterflow), (Motif.Pillars, Motif.Orbitals),
            (Motif.Gates, Motif.Sweep), (Motif.Fan, Motif.Minefield),
            (Motif.Sweep, Motif.Cradle), (Motif.Return, Motif.Gates),
            (Motif.Pillars, Motif.Fan), (Motif.Counterflow, Motif.Rosette),
            (Motif.Lattice, Motif.Orbitals), (Motif.Scissors, Motif.Return),
            (Motif.Halo, Motif.Pillars), (Motif.Infall, Motif.Gates),
            (Motif.Minefield, Motif.Tide), (Motif.Orbitals, Motif.Sides)
        ];
        void Flight(Move move, int duration, int start, bool narrow = false)
        {
            for (int v = 0; v < 6; v++)
            {
                var (a,b) = pairs[(start + phase * 3 + v * (narrow ? 3 : 5)) % (narrow ? 10 : pairs.Length)];
                list.Add(new(move, Family.Flight, v, duration, a, b));
            }
        }
        Flight(Move.Crosscut, 344, 0);
        Flight(Move.Slingshot, 286, 3);
        Flight(Move.Collapse, 352 + CageDelay, 6, true);
        Flight(Move.OrbitPass, 280, 5);
        Flight(Move.RelayPass, 290, 8);
        Flight(Move.Retreat, 277, 10);
        Flight(Move.Score, 298, 12);
        Flight(Move.CrescentDive, 282, 1);
        Flight(Move.Shuttle, 306, 4, true);
        Flight(Move.Orrery, 324, 7, true);
        if (phase >= 2)
        {
            Flight(Move.Parallax, 416, 11, true);
            Flight(Move.EventHorizon, 414 + CageDelay, 3, true);
        }
        if (phase >= 3) Flight(Move.Reversal, 389, 8, true);
        (Move signature, int length) = phase switch
        {
            1 => (Move.Fracture, FractureDuration), 2 => (Move.MirrorPass, MirrorDuration),
            3 => (Move.InwardSpiral, SpiralDuration), 4 => (Move.Palindrome, PalindromeDuration),
            _ => (Move.Eclipse, EclipseDuration)
        };
        for (int v = 0; v < 3; v++)
        {
            list.Add(new(signature, Family.Signature, v, length));
            list.Add(new(Move.Convergence, Family.Gravity, v, ConvergenceDuration));
            list.Add(new(Move.Skyfall, Family.Gravity, v, SkyfallDuration));
            foreach (Move move in new[]{ Move.Blossom, Move.Trellis, Move.Pollinate, Move.Sundew, Move.Corolla, Move.Graft })
                list.Add(new(move, Family.Garden, v, GardenLength(move)));
        }
        return list.ToArray();
    }

    // Only the authority draws. NPC.ai[3] is the index of the complete score,
    // so remote and late-joining players never need to replay random choices.
    private sealed class Repertoire
    {
        private readonly HashSet<int> used = new();
        private readonly Queue<Move> recent = new();
        private readonly Queue<Score> history = new();
        private int phase, turn, signatureAt, gardenAt, gravityAt, total;
        private Score previous;
        internal int Draw(int nextPhase, Func<int,int> random)
        {
            if (phase != nextPhase)
            {
                phase = nextPhase;
                turn = 0;
                used.Clear();
                signatureAt = random(phase == 5 ? 2 : 3);
                gardenAt = (signatureAt + 1 + random(3)) % 4;
                if (total == 0) gravityAt = 1 + random(4);
            }
            var pool = Scores[phase - 1];
            Family family = turn >= signatureAt ? Family.Signature :
                turn >= gardenAt && previous.Group != Family.Garden ? Family.Garden :
                total >= gravityAt && previous.Group != Family.Gravity ? Family.Gravity : Family.Flight;
            // Do not indefinitely restart the same two special attacks on short phases.
            if (family == Family.Signature) signatureAt = turn + 7 + random(4);
            if (family == Family.Garden) gardenAt = turn + 3 + random(3);
            if (family == Family.Gravity) gravityAt = total + 5 + random(4);
            int index = -1, best = -1, ties = 0;
            for (int pass = 0; pass < 2 && index < 0; pass++)
            {
                for (int i = 0; i < pool.Length; i++)
                {
                    var candidate = pool[i];
                    if (candidate.Group != family || used.Contains(i)) continue;
                    int priority = candidate.Move == previous.Move ? 0 : recent.Contains(candidate.Move) ? 2 : 4;
                    // Phase changes reshuffle the pool, never the player's recent history.
                    if (!history.Contains(candidate)) priority += 8;
                    if (family == Family.Flight && previous.Group == Family.Flight &&
                        candidate.A != previous.A && candidate.A != previous.B &&
                        candidate.B != previous.A && candidate.B != previous.B) priority++;
                    if (priority < best) continue;
                    if (priority > best) { best = priority; ties = 0; }
                    if (random(++ties) == 0) index = i;
                }
                if (index < 0) used.RemoveWhere(i => pool[i].Group == family);
            }
            used.Add(index);
            previous = pool[index];
            recent.Enqueue(previous.Move);
            if (recent.Count > 6) recent.Dequeue();
            history.Enqueue(previous);
            if (history.Count > 26) history.Dequeue();
            total++;
            turn++;
            return index;
        }
    }
}
