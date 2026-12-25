using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace ArknightsMod.Content.NPCs.Enemy.Crazelyseon;

public sealed partial class Crazelyseon
{
    // 48 encounter ticks per second. Every lock has its own clear dodge window.
    internal const int FinaleLength = 1200;
    internal const int FinaleTravel = 62;
    internal const int FinaleTail = 20;
    internal const float FinaleOuterRadius = 1320f;
    internal const float FinaleInnerRadius = 312f;
    private const int InfallStart = 850;
    private const int LastMerge = 1160;
    internal const int FinalBreak = FinaleLength - 14;
    internal Vector2 BreakCenter => anchor - new Vector2(0, 181);
    internal bool Merging => Attack == Move.Death && Tick >= LastMerge;
    internal bool Collapsing => Attack == Move.Death && (Tick is >= InfallStart and < 1024 || Merging);
    private bool resolvingFinale;

    private enum Cut { Horizontal, Oblique, Cross, Vertical, Scissors }
    private readonly record struct Stroke(int Start, int Windup, Cut Form);
    private static readonly Stroke[] Strokes =
    [
        new(32, 44, Cut.Horizontal),
        new(321, 40, Cut.Oblique),
        new(526, 46, Cut.Cross),
        new(1024, 40, Cut.Vertical),
        new(1094, 48, Cut.Scissors)
    ];

    // Use the existing aim and anchor in ExtraAI. Only the authority samples a player.
    // A cut never moves its warning, even if the target teleports, dies or changes.
    private void RunFinale(Player player)
    {
        NPC.damage = 0;
        NPC.life = 1;
        NPC.velocity = Vector2.Zero;
        NPC.rotation = NPC.rotation.AngleLerp(0, .13f);
        if (Tick >= FinaleLength)
        {
            if (!Authority) return;
            resolvingFinale = true;
            NPC.dontTakeDamage = false;
            NPC.life = 0;
            NPC.checkDead();
            if (Main.netMode == NetmodeID.Server) NetMessage.SendData(MessageID.SyncNPC, number: NPC.whoAmI);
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
        if (Authority && Tick is 98 or 208 or 390 or 603 or 624 or 645 or 728 or InfallStart)
        {
            anchor = player.Center;
            NPC.netUpdate = true;
        }
        float turn = Hand * Tick * .021f;
        float merge = Smooth((Tick - LastMerge) / 32f);
        // Keep both silhouettes off the central refuge while the player reads
        // the spiral and the hands. Only a telegraphed pass crosses that space.
        Vector2 orbit = new(Hand * (413 + 76 * MathF.Cos(turn)), 106 * MathF.Sin(turn));
        Vector2 focus = anchor - new Vector2(0, 127 + 54 * merge);
        NPC.Center = Vector2.Lerp(NPC.Center, focus + orbit * (1 - merge), .14f + .14f * merge);
        shadeDirected = true;
        ShadeCenter = Vector2.Lerp(ShadeCenter, focus - orbit * (1 - merge), .14f + .14f * merge);

        if (Tick is >= 98 and < 208)
        {
            // Interlaced shutters. The second bank cuts through the first bank's gaps.
            bool second = Tick >= 144;
            int t = Tick - (second ? 144 : 98);
            if (t == 0)
                for (int i = -4; i <= 4; i++)
                    Seam(Vector2.UnitY, (i + (second ? .5f : 0)) * 214, 42);
            CuePulse(t, 42);
        }
        else if (Tick is >= 208 and < 321)
        {
            if (Tick == 208)
                for (int side = -1; side <= 1; side += 2)
                    Spawn(HazardKind.Resonance, anchor + new Vector2(side * 262, 0), Vector2.Zero, 40,
                        side * Hand * .27f);
            CuePulse(Tick - 208, 40);
        }
        else if (Tick is >= 390 and < 526 or >= 728 and < InfallStart)
        {
            // Swap these two movements between encounters without changing their safe beats.
            bool early = Tick < 526;
            int t = Tick - (early ? 390 : 728);
            if (t == 0)
            {
                if (early == (Hand > 0)) Spiral(9, Hand * 1.14f, 40);
                else Spawn(HazardKind.FinaleClock, anchor, new Vector2(1, -.34f * Hand), 40, Hand);
            }
            CuePulse(t, 40);
        }
        else if (Tick is >= 603 and < 728)
        {
            // Three snapshots of the player's escape route, each surrounded by a broken rosette.
            int t = Tick - 603;
            if (t is 0 or 21 or 42)
            {
                Spawn(HazardKind.Mine, anchor, Vector2.Zero, 44);
                for (int i = 0; i < 8; i++)
                {
                    if (i % 4 == 0) continue;
                    float angle = (i + t / 21 * Hand) * MathHelper.PiOver4;
                    Spawn(HazardKind.Mine, anchor + angle.ToRotationVector2() * 262, Vector2.Zero, 44);
                }
                Play(SoundID.Item8 with { Volume = .39f, Pitch = .01f * t }, anchor);
            }
            ChargeGlow = Smooth(t / 42f) * Smooth((105 - t) / 28f);
        }
        else if (Tick is >= InfallStart and < 1024)
            RunFinaleInfall(Tick - InfallStart);
        else if (Merging)
        {
            ChargeGlow = Smooth((FinaleLength - Tick) / 19f);
            if (!Main.dedServ) CrazelyseonVisuals.EmitFinaleInfall(NPC.Center, Tick, ChargeGlow);
            if (Tick == FinalBreak && !Main.dedServ)
                CrazelyseonVisuals.EmitFinalBreak(BreakCenter);
            if (Tick == FinaleLength - 24)
                Play(SoundID.NPCDeath14 with { Pitch = -.65f, Volume = .85f }, NPC.Center);
        }
    }

    private void RunStroke(Player player, Stroke stroke, int elapsed)
    {
        bool twin = stroke.Form is Cut.Cross or Cut.Scissors;
        Vector2 axis = stroke.Form switch
        {
            Cut.Horizontal => -Vector2.UnitX * Hand,
            Cut.Vertical => Vector2.UnitY,
            Cut.Oblique => new Vector2(Hand, .48f),
            Cut.Cross => new Vector2(-Hand, .71f),
            _ => new Vector2(Hand, 1.12f)
        };
        axis.Normalize();
        if (elapsed == 0 && Authority)
        {
            aim = player.Center;
            anchor = aim;
            Spawn(HazardKind.FinaleCut, aim, axis, stroke.Windup, twin ? 1 : 0);
            NPC.netUpdate = true;
        }
        if (aim == Vector2.Zero) return;
        int run = elapsed - stroke.Windup;
        CuePulse(elapsed, stroke.Windup);
        shadeDirected = true;
        ShadeStrike = twin && run is >= 0 and < FinaleBlade.Hold;
        float approach = Smooth((elapsed + 1) / 14f);
        float reach = FinaleBlade.Distance(run + 1f);
        NPC.Center = Vector2.Lerp(NPC.Center, aim + axis * reach, approach);
        // A solo cut leaves the shade at the far flank, clear of the dodge route.
        Vector2 shade = twin ? aim + FinaleBlade.Mirror(axis) * reach :
            aim + new Vector2(stroke.Form == Cut.Vertical ? Hand * 336 : MathF.Sign(axis.X) * 430, -202);
        ShadeCenter = Vector2.Lerp(ShadeCenter, shade, approach);
        if (run >= 0)
        {
            DashGlow = Smooth(1 - run / 15f);
            NPC.rotation = axis.X * .24f * DashGlow;
        }
    }

    private void RunFinaleInfall(int t)
    {
        ChargeGlow = Smooth(t / 26f) * Smooth((170 - t) / 28f);
        if (t is 0 or 56)
        {
            int wave = t / 56;
            Play(SoundID.Item122 with { Volume = .62f, Pitch = -.54f + wave * .08f }, anchor);
            if (Authority)
            {
                const int spokes = 34;
                int skip = (Cycle % (spokes / 2) + 2 + (Hand > 0 ? wave * 4 : spokes - wave * 4)) % spokes;
                for (int i = 0; i < spokes; i++)
                {
                    int rel = (i - skip + spokes) % spokes;
                    if (rel % (spokes / 2) < 5) continue;
                    Vector2 radial = (MathHelper.TwoPi * i / spokes + Hand * wave * .16f).ToRotationVector2();
                    Spawn(HazardKind.FinaleInfall, anchor + radial * FinaleOuterRadius, -radial, 36 + (i % 2) * 5);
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
            float strength = .22f * Smooth((distance - FinaleInnerRadius) / 184f) * Smooth((1550f - distance) / 402f) * ChargeGlow;
            float inward = Vector2.Dot(player.velocity, axis);
            if (inward < 1.8f) player.velocity += axis * MathF.Min(strength, 1.8f - inward);
        }
        CrazelyseonVisuals.EmitFinaleInfall(anchor, Tick, ChargeGlow);
    }
}
