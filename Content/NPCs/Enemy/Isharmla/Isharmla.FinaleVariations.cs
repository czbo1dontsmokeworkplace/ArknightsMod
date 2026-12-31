using System;
using Microsoft.Xna.Framework;
using Terraria;

namespace ArknightsMod.Content.NPCs.Enemy.Isharmla;

public sealed partial class Isharmla
{
    internal enum FinaleMove { Rising, Ring, Oblique, RingBack, Blades, Spiral, Portals, Hooks, Downpour, Seeds, Star, Cross, Rush }

    // 0:12–1:28. 18 barrages and 9 passes. With the opening breath and
    // the two closing barrages the entire score has 21 / 9 attacks.
    private static readonly (FinaleMove Move, int Ticks, int Variant)[] FinaleScore =
    [
        (FinaleMove.Rising, 240, 0),   (FinaleMove.Ring, 210, 0),     (FinaleMove.Rush, 180, 0),
        (FinaleMove.Blades, 135, 0),   (FinaleMove.Blades, 135, 1),   (FinaleMove.Oblique, 240, 0),
        (FinaleMove.Rush, 180, 2),     (FinaleMove.Spiral, 210, 0),   (FinaleMove.Rush, 180, 1),
        (FinaleMove.Portals, 135, 0),  (FinaleMove.Hooks, 210, 0),    (FinaleMove.Rush, 180, 0),
        (FinaleMove.Rush, 180, 1),     (FinaleMove.RingBack, 210, 0), (FinaleMove.Downpour, 110, 0),
        (FinaleMove.Downpour, 110, 1), (FinaleMove.Rush, 180, 2),     (FinaleMove.Star, 135, 0),
        (FinaleMove.Seeds, 210, 0),    (FinaleMove.Cross, 135, 0),    (FinaleMove.Rush, 180, 1),
        (FinaleMove.Portals, 135, 2),  (FinaleMove.Rush, 180, 0),     (FinaleMove.Star, 135, 1),
        (FinaleMove.Downpour, 110, 2), (FinaleMove.Rush, 180, 2),     (FinaleMove.Cross, 135, 2)
    ];

    // Both NPCs read the same clock, including on a late join.
    internal static (FinaleMove Move, int Tick, int Variant, int Length) FinaleCue(int timer)
    {
        int tick = timer - IsharmlaFinale.Opening;
        foreach (var (move, ticks, variant) in FinaleScore)
        {
            if (tick < ticks) return (move, tick, variant, ticks);
            tick -= ticks;
        }
        throw new ArgumentOutOfRangeException(nameof(timer));
    }

    private void RunFinaleScore(Player player)
    {
        var (move, tick, variant, _) = FinaleCue(Timer);
        if (tick == 0)
        {
            IsharmlaPresentation.Cue(variant == 0 ? 5 : 1, NPC.Center);
            if (Authority)
            {
                Aim = IsharmlaRules.BoundedAim(player.Center);
                NPC.netUpdate = true;
            }
        }
        // Let the previous volley finish during setup. Clear any stragglers
        // before drawing the lane, including those from the longer currents.
        if (move == FinaleMove.Rush)
        {
            if (tick == IsharmlaDragon.RushLock) ClearShotsForTell();
        }
        else if (Authority) RunFinaleMove(move, tick, variant);
    }

    private void RunFinaleMove(FinaleMove move, int tick, int wave)
    {
        if (move is FinaleMove.Rising or FinaleMove.Ring or FinaleMove.Oblique or FinaleMove.RingBack)
        {
            RunFinaleCurrents(move, tick);
            return;
        }
        if (tick != 0 && move != FinaleMove.Spiral) return;
        int side = wave % 2 == 0 ? 1 : -1;
        const int damage = TideDamage.Spray;
        switch (move)
        {
            case FinaleMove.Blades:
                // Horizontal, vertical, then back across the opposite bank.
                Vector2 cut = wave == 1 ? Vector2.UnitY : wave == 0 ? Vector2.UnitX : -Vector2.UnitX;
                IsharmlaNetherBlade.SpawnBank(this, Aim, cut, TideDamage.Blast, true);
                break;
            case FinaleMove.Spiral:
                // Opposite arms sweep half a turn, then reverse on the next mark.
                if (tick > 96 || tick % 8 != 0) return;
                Vector2 spoke = (side * tick * MathHelper.Pi / 96).ToRotationVector2();
                for (int sign = -1; sign <= 1; sign += 2)
                    FinaleNote(Aim + spoke * (sign * 620), (-sign * spoke).RotatedBy(side * .15f) * 12, 38, 103);
                break;
            case FinaleMove.Portals:
                Vector2 axis = wave == 1 ? Vector2.UnitY : new Vector2(1, wave == 0 ? .42f : -.42f).SafeNormalize(Vector2.UnitX);
                Vector2 normal = new(-axis.Y, axis.X);
                for (int i = -5; i <= 5; i++)
                {
                    if (Math.Abs(i - side) <= 1) continue;
                    int sign = (i & 1) == 0 ? 1 : -1;
                    Vector2 exit = Aim + normal * (i * 122) - axis * (sign * 540);
                    Vector2 entry = Aim - normal * (i * 122) + axis * (sign * 380);
                    SpawnShot(TideShot.PortalLance, entry, axis * (sign * 14), damage, 44, duration: 95, target: exit);
                }
                break;
            case FinaleMove.Hooks:
                // The hooks pause and warn again before retracing their bank.
                for (int i = -5; i <= 5; i++)
                {
                    if (Math.Abs(i + side) <= 1) continue;
                    SpawnShot(TideShot.ReefCutter, Aim + new Vector2(side * 575, i * 122),
                        new Vector2(-side, 0), damage, 42 + Math.Abs(i) * 4, length: 1150, width: -55, duration: 144);
                }
                break;
            case FinaleMove.Downpour:
                // Use the ordinary pressure columns. Only the two net interludes
                // own the timed impact spawns and healing spray.
                float slope = wave < 2 ? .26f : -.42f;
                for (int i = -4; i <= 4; i++)
                    if (i != side) RainLane(Aim, side * slope, i * 208, damage, 49, 88, 56);
                break;
            case FinaleMove.Seeds:
                // Cores drift, halt and relaunch. The second wave crosses the first.
                for (int i = -5; i <= 5; i++)
                {
                    if (Math.Abs(i - side) <= 1) continue;
                    Vector2 flow = (wave == 0 ? Vector2.UnitX : Vector2.UnitY) * ((i & 1) == 0 ? 1 : -1);
                    Vector2 offset = (wave == 0 ? Vector2.UnitY : Vector2.UnitX) * (i * 128);
                    SpawnShot(TideShot.TideSeed, Aim + offset - flow * 570, flow * 7, damage, 32, duration: 175, style: i & 1);
                }
                break;
            case FinaleMove.Star:
                // A five-point fan with a channel between each pair of notes.
                for (int i = 0; i < 5; i++)
                {
                    Vector2 ray = (i * MathHelper.TwoPi / 5 + wave * .42f).ToRotationVector2();
                    for (int sign = -1; sign <= 1; sign += 2)
                        FinaleNote(Aim + ray * 590, (-ray).RotatedBy(sign * .22f) * 13, 40 + i * 3, 88);
                }
                break;
            case FinaleMove.Cross:
                // Two perpendicular curtains leave one shared, offset opening.
                for (int arm = 0; arm < 2; arm++)
                {
                    Vector2 flow = (arm * MathHelper.PiOver2 + (wave - 1) * .48f).ToRotationVector2() * side;
                    Vector2 across = new(-flow.Y, flow.X);
                    for (int i = -6; i <= 6; i++)
                        if (Math.Abs(i - 1) > 1)
                            FinaleNote(Aim + across * (i * 114) - flow * 610, flow * 14, 46, 94);
                }
                break;
        }
    }

    private void FinaleNote(Vector2 at, Vector2 velocity, int delay, int duration) =>
        SpawnShot(TideShot.Canticle, at, velocity, TideDamage.Spray, delay, duration: duration,
            style: IsharmlaHazard.VoiceCurtainStyle);
}
