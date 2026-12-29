using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;

namespace ArknightsMod.Content.NPCs.Enemy.Isharmla;

public sealed partial class Isharmla
{
    internal const int CovenantStyleStart = 240, Falls = 8;
    internal const int FallStep = 60, FallLife = 60, FirstTell = 6, FallDelay = 45;
    // Other attacks still use RainLane and its old rise/fade envelope.
    internal const int CovenantTail = 18, WaterRise = 6;
    internal const int CovenantNetTicks = FirstTell + (Falls - 1) * FallStep + FallDelay + FallLife + 80;
    private int lastCovenantCue = -1, lastWarning = -1;
    internal static int Tell(int n) => FirstTell + n * FallStep;
    internal static int Fire(int n) => Tell(n) + FallDelay;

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
                if (last) ChangeStage(TideStage.Finale, FinaleTransitionTicks, player);
                else ChangeStage(TideStage.LastTide, 0, player);
            }
            return;
        }
        int n = (Timer - FirstTell) / FallStep;
        if (n < 0 || n >= Falls || Timer != Tell(n)) return;
        int cue = n + (last ? Falls : 0);
        if (!Main.dedServ && cue > lastWarning)
        {
            lastWarning = cue;
            SoundEngine.PlaySound(SoundID.Item15 with { Pitch = -.48f + .09f * n, Volume = .56f, MaxInstances = 2 },
                Main.LocalPlayer.Center);
        }
        if (!Authority) return;

        // Lock the entire cast in world coordinates once. The sea lip is
        // purely a camera effect and must never decide where a mob spawns.
        Vector2 mark = IsharmlaRules.BoundedAim(player.Center + Vector2.Clamp(player.velocity * 8, new(-100), new(100)));
        float incline = Main.rand.NextFloat(-.39f, .39f);
        if (mark.X < 750) incline = -Math.Abs(incline);
        if (mark.X > Main.maxTilesX * 16 - 750) incline = Math.Abs(incline);
        Vector2 axis = new Vector2(incline, 1).SafeNormalize(Vector2.UnitY);
        float below = Math.Min(290, (Main.maxTilesY * 16 - 48 - mark.Y) / axis.Y);
        if (Math.Abs(axis.X) > .001f)
            below = Math.Min(below, ((axis.X < 0 ? 48 : Main.maxTilesX * 16 - 48) - mark.X) / axis.X);
        Vector2 foot = mark + axis * below;
        Vector2 from = foot - axis * 1860;
        SpawnShot(TideShot.Lattice, from, axis, last ? TideDamage.Surge : TideDamage.Blast,
            FallDelay, 1860, last ? 118 : 110, FallLife, CovenantStyleStart + n, foot);
    }

    internal void BurstAtFoot(Vector2 at)
    {
        if (!Authority || !CovenantNetActive || Cleaning) return;
        // Interleave fast ice and slower, buoyant foam. All leave a
        // short gap at the centre before their projectile hitboxes arm.
        for (int i = 0; i < 6; i++)
        {
            bool ice = i % 2 == 0;
            float angle = (i - 2.5f) * .31f + Main.rand.NextFloat(-.055f, .055f);
            Vector2 v = (-Vector2.UnitY).RotatedBy(angle) * (ice ? 13.2f : 10.3f);
            SpawnShot(ice ? TideShot.DelugeIce : TideShot.DelugeFoam, at, v, TideDamage.Spray,
                0, duration: 129);
        }
        int fish = Main.rand.Next(2, 4);
        for (int i = 0; i < fish; i++)
        {
            float launch = (i - (fish - 1) * .5f) * .49f;
            SpawnSeaborn(IsharmlaSeaborn.DelugeFish, at, (-Vector2.UnitY).RotatedBy(launch) * Main.rand.NextFloat(10.7f, 12.4f));
        }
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

    internal void PlayCovenantIgnition(int style, Vector2 foot)
    {
        int index = style - CovenantStyleStart;
        int cue = index + (Stage == TideStage.LastNet ? Falls : 0);
        if (Main.dedServ || !CovenantNetActive || cue <= lastCovenantCue) return;
        lastCovenantCue = cue;
        SoundEngine.PlaySound(SoundID.Splash with { Pitch = -.32f + index * .06f, Volume = .73f, MaxInstances = 2 }, foot);
        IsharmlaVisuals.Shake(index == Falls - 1 ? 3.2f : 1.8f);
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
