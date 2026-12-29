using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;
using Terraria.ID;

namespace ArknightsMod.Content.NPCs.Enemy.Crazelyseon;

public sealed partial class Crazelyseon
{
    // 40 encounter ticks per second. Every lock has its own clear dodge window.
    internal const int HeartPrelude = 112, HeartBreak = 60;
    internal float HeartBeat => Tick + HeartPrelude - pending / (float)Frames;
    internal const int TicksPerSecond = 60 * Beats / Frames;
    internal const int FinaleLength = 42 * TicksPerSecond;
    internal const int FinaleTravel = 78;
    internal const int FinaleTail = 20;
    internal const float FinaleOuterRadius = 1320f;
    internal const float FinaleInnerRadius = 390f;
    private const int Shutters = 142, SecondBank = 222, Pulse = 300;
    private const int ObliqueStart = 467, CrossStart = 758;
    internal const int FirstWheel = 575, SecondWheel = 1020;
    private const int Mines = 874, SecondMine = 915;
    internal const int InfallStart = 1198, InfallEnd = 1440;
    private const int LastMerge = FinaleLength - 40;
    internal const int FinalBreak = FinaleLength - 14;
    internal Vector2 BreakCenter => anchor - new Vector2(0, 181);
    internal bool Merging => Attack == Move.Death && Tick >= LastMerge;
    internal bool Collapsing => Attack == Move.Death && (Tick is >= InfallStart and < InfallEnd || Merging);
    private bool resolvingFinale;
    internal byte CutNumber, CutCount;
    internal float CutHand => Hand;
    internal bool ShadeCut => CutCount > 0 && CutNumber > 0;
    internal CrazelyseonHazard CurrentCut()
    {
        if (CutCount == 0) return null;
        foreach (Projectile p in Main.ActiveProjectiles)
            if (p.ModProjectile is CrazelyseonHazard { Kind: HazardKind.FinaleCut } h && h.Parent == this)
                return h;
        return null;
    }

    private enum Cut { Horizontal, Oblique, Cross, Vertical, Scissors }

    // The UI and the hit rule look up the live encounter independently. Never
    // cache a lethal flag on a player: a forced despawn can bypass OnKill.
    internal static Crazelyseon FinaleFor(Player player, bool includeDead = false)
    {
        if (Main.gameMenu || player is not { active: true } || !includeDead && (player.dead || player.ghost)) return null;
        int id = NPC.FindFirstNPC(ModContent.NPCType<Crazelyseon>());
        return id >= 0 && Main.npc[id].ModNPC is Crazelyseon { PermitsHazards: true, Attack: Move.Death, Tick: < FinaleLength } boss &&
            boss.NPC.life == 1 && player.DistanceSQ(boss.NPC.Center) <= DisengageRange * DisengageRange ? boss : null;
    }

    private readonly record struct Stroke(int Start, int Windup, Cut Form);
    // Both the first clear and all checkpoint attempts use exactly this path.
    // Beat zero begins combat, negative beats are a projectile-free prelude.
    private void BeginFinale(Player player)
    {
        ResetShots();
        Set(Move.Death, player);
        CrazelyseonWorld.WatchFinale(NPC.whoAmI);
        NPC.ai[1] = -HeartPrelude;
        NPC.life = 1;
        NPC.damage = 0;
        NPC.dontTakeDamage = true;
        if (shadeAge == 0)
        {
            shadeAge = 1;
            ShadeCenter = NPC.Center;
        }
        pending = 0;
        NPC.velocity = remainingMove = remainingShade = logicalVelocity = Vector2.Zero;
    }

    private static readonly Stroke[] Strokes =
    [
        new(38, 65, Cut.Horizontal),
        new(ObliqueStart, 65, Cut.Oblique),
        new(CrossStart, 72, Cut.Cross),
        new(InfallEnd, 62, Cut.Vertical),
        new(1544, 72, Cut.Scissors)
    ];

    // Use the existing aim and anchor in ExtraAI. Only the authority samples a player.
    // A cut never moves its warning, even if the target teleports, dies or changes.
    private void RunFinale(Player player)
    {
        NPC.damage = 0;
        NPC.life = 1;
        NPC.velocity = Vector2.Zero;
        NPC.rotation = NPC.rotation.AngleLerp(0, .13f);
        if (Tick < 0)
        {
            // Keep the centre clear for the life display and its drifting ash.
            float beat = Tick + HeartPrelude;
            float release = Smooth((beat - HeartBreak) / 21f);
            float draw = Smooth(beat / 43f) * (1 - release);
            Vector2 reach = new(Hand * (474 - 126 * draw), 43 * draw);
            Vector2 focusPoint = player.Center - Vector2.UnitY * (127 - 35 * draw);
            shadeDirected = true;
            NPC.Center = Vector2.Lerp(NPC.Center, focusPoint + reach, .13f);
            ShadeCenter = Vector2.Lerp(ShadeCenter, focusPoint - reach, .13f);
            ChargeGlow = draw * .62f;
            if (Tick == -1 && Authority)
            {
                anchor = player.Center;
                NPC.netUpdate = true;
            }
            return;
        }
        if (Tick >= FinaleLength)
        {
            if (!Authority) return;
            NPC.dontTakeDamage = false;
            NPC.life = 0;
            // Authorize only this synchronous kill. A cancelled kill must
            // never leave a future external callback authorized.
            resolvingFinale = true;
            try { NPC.checkDead(); }
            finally { resolvingFinale = false; }
            if (!NPC.active) CrazelyseonWorld.SyncRemoval(NPC.whoAmI);
            return;
        }

        foreach (var stroke in Strokes)
        {
            int elapsed = Tick - stroke.Start;
            if (elapsed < 0 || elapsed >= stroke.Windup + FinaleBlade.Hold + 12) continue;
            RunStroke(player, stroke, elapsed);
            return;
        }

        // The shutters share one origin. Never move it between banks or while
        // the dark stars are airborne. Mine clusters each get a fresh snapshot.
        if (Authority && Tick is Shutters or Pulse or FirstWheel or Mines or SecondMine or SecondWheel or InfallStart)
        {
            anchor = player.Center;
            NPC.netUpdate = true;
        }
        // Leave the center open while the next wheel is winding up.
        if (Tick == 945)
            for (int i = 0; i < 6; i++)
                Spawn(HazardKind.Mine, anchor + (i * MathHelper.Pi / 3 + .26f).ToRotationVector2() * 580, Vector2.Zero, 48);
        float turn = Hand * Tick * .021f;
        float merge = Smooth((Tick - LastMerge) / 32f);
        // Keep both silhouettes off the central refuge while the player reads
        // the spiral and the hands. Only a telegraphed pass crosses that space.
        Vector2 orbit = new(Hand * (413 + 76 * MathF.Cos(turn)), 106 * MathF.Sin(turn));
        Vector2 focus = anchor - new Vector2(0, 127 + 54 * merge);
        NPC.Center = Vector2.Lerp(NPC.Center, focus + orbit * (1 - merge), .14f + .14f * merge);
        shadeDirected = true;
        ShadeCenter = Vector2.Lerp(ShadeCenter, focus - orbit * (1 - merge), .14f + .14f * merge);

        if (Tick is >= Shutters and < Pulse)
        {
            bool second = Tick >= SecondBank;
            int t = Tick - (second ? SecondBank : Shutters);
            if (t == 0)
                for (int i = -3; i <= 3; i++)
                    Seam(Vector2.UnitY, (i + (second ? .5f : 0)) * 278, 62);
            CuePulse(t, 62);
        }
        else if (Tick is >= Pulse and < ObliqueStart)
        {
            if (Tick == Pulse)
                for (int side = -1; side <= 1; side += 2)
                    Spawn(HazardKind.Resonance, anchor + new Vector2(side * 295, 0), Vector2.Zero, ArcWarning(62),
                        side * Hand * .22f);
            CuePulse(Tick - Pulse, ArcWarning(62));
        }
        else if (Tick is >= FirstWheel and < CrossStart or >= SecondWheel and < InfallStart)
        {
            bool early = Tick < SecondWheel;
            int t = Tick - (early ? FirstWheel : SecondWheel);
            if (t == 0)
            {
                if (early == (Hand > 0)) Spiral(6, Hand * .86f, 60);
                else Spawn(HazardKind.FinaleClock, anchor, new Vector2(1, -.34f * Hand), 60, Hand);
            }
            CuePulse(t, 60);
        }
        else if (Tick is >= Mines and < SecondWheel)
        {
            // Two snapshots, with open cardinal lanes on the first burst.
            int t = Tick - Mines;
            if (Tick is Mines or SecondMine)
            {
                Spawn(HazardKind.Mine, anchor, Vector2.Zero, 60);
                for (int i = 0; i < 4; i++)
                {
                    float angle = i * MathHelper.PiOver2 + (t == 0 ? MathHelper.PiOver4 : 0);
                    Spawn(HazardKind.Mine, anchor + angle.ToRotationVector2() * 306, Vector2.Zero, 60);
                }
                Cue(EchoCue.Seed, anchor);
            }
            ChargeGlow = Smooth(t / 57f) * Smooth((126 - t) / 28f);
        }
        else if (Tick is >= InfallStart and < InfallEnd)
            RunFinaleInfall(Tick - InfallStart);
        else if (Merging)
        {
            ChargeGlow = Smooth((FinaleLength - Tick) / 19f);
            if (!Main.dedServ) CrazelyseonVisuals.EmitFinaleInfall(NPC.Center, Tick, ChargeGlow);
            if (Tick == LastMerge) Cue(EchoCue.FinalDraw, BreakCenter);
            if (Tick == FinalBreak && !Main.dedServ)
            {
                Cue(EchoCue.FinalBreak, BreakCenter);
                CrazelyseonVisuals.EmitFinalBreak(BreakCenter);
            }
        }
    }

    private void RunStroke(Player player, Stroke stroke, int elapsed)
    {
        // Reserve the original slot in the score. A chain holds that slot
        // until its last afterimage has faded, never overlapping the next attack.
        var blade = CurrentCut();
        if (elapsed == 0)
        {
            CutNumber = 0;
            CutCount = stroke.Form switch
            {
                Cut.Horizontal => 1, Cut.Oblique => 2, Cut.Cross => 3, Cut.Vertical => 3, _ => 4
            };
        }
        else
        {
            NPC.ai[1]--;
            if (blade == null && Authority && ++CutNumber >= CutCount)
            {
                CutNumber = CutCount = 0;
                NPC.ai[1] = stroke.Start + stroke.Windup + FinaleBlade.Hold + 11;
                NPC.netUpdate = true;
                return;
            }
        }
        shadeDirected = true;
        if (blade == null && !Authority) return;
        Vector2 axis = stroke.Form switch
        {
            Cut.Horizontal => -Vector2.UnitX * Hand,
            Cut.Vertical => Vector2.UnitY,
            Cut.Oblique => new Vector2(Hand, .48f),
            Cut.Cross => new Vector2(-Hand, .71f),
            _ => new Vector2(Hand, 1.12f)
        };
        axis.Normalize();
        axis = axis.RotatedBy(Hand * CutNumber * 1.13f);
        // 60 beats at 40 Hz and 0.30 world speed = 5 real seconds.
        int windup = Main.netMode == NetmodeID.SinglePlayer ? 60 : 96;
        if (blade == null)
        {
            aim = anchor = player.Center;
            Spawn(HazardKind.FinaleCut, aim, axis, windup);
            NPC.netUpdate = true;
        }
        float age = blade?.SampleTime ?? 0;
        float run = age - windup;
        ChargeGlow = Smooth(age / windup);
        if (blade == null) Cue(EchoCue.Lock, aim);
        if (run >= 0 && run < 1) Cue(EchoCue.Launch, aim);
        float approach = Smooth((age + 1) / 8f);
        float reach = FinaleBlade.Distance(run + 1f);
        // The first strike belongs to the body. Each subsequent blade
        // leaves the waiting formation and travels along its own locked rail.
        Vector2 attacker = aim + axis * reach;
        Vector2 observer = aim + new Vector2(axis.Y, -axis.X) * 356;
        NPC.Center = Vector2.Lerp(NPC.Center, ShadeCut ? observer : attacker, approach);
        ShadeCenter = Vector2.Lerp(ShadeCenter, ShadeCut ? attacker : observer, approach);
        if (run >= 0)
        {
            DashGlow = Smooth(1 - run / 15f);
            NPC.rotation = axis.X * .24f * DashGlow;
        }
    }

    private void RunFinaleInfall(int t)
    {
        ChargeGlow = Smooth(t / 26f) * Smooth((InfallEnd - InfallStart - t) / 34f);
        if (t is 0 or 80)
        {
            int wave = t / 80;
            Cue(EchoCue.Infall, anchor);
            if (Authority)
            {
                const int spokes = 30;
                int skip = (Cycle % (spokes / 2) + 2 + (Hand > 0 ? wave * 4 : spokes - wave * 4)) % spokes;
                for (int i = 0; i < spokes; i++)
                {
                    int rel = (i - skip + spokes) % spokes;
                    if (rel % (spokes / 2) < 7) continue;
                    Vector2 radial = (MathHelper.TwoPi * i / spokes + Hand * wave * .16f).ToRotationVector2();
                    Spawn(HazardKind.FinaleInfall, anchor + radial * FinaleOuterRadius, -radial, 54 + (i % 2) * 5);
                }
            }
        }

        if (Main.dedServ) return;
        Player player = Main.LocalPlayer;
        Vector2 toward = anchor - player.Center;
        float distance = toward.Length();
        if (player.active && !player.dead && !player.ghost && distance is > FinaleInnerRadius and < 1550f)
        {
            Vector2 axis = toward / distance;
            float strength = .13f * Smooth((distance - FinaleInnerRadius) / 184f) * Smooth((1550f - distance) / 402f) * ChargeGlow;
            float inward = Vector2.Dot(player.velocity, axis);
            if (inward < 1.2f) player.velocity += axis * MathF.Min(strength, 1.2f - inward);
        }
        CrazelyseonVisuals.EmitFinaleInfall(anchor, Tick, ChargeGlow);
    }
}
