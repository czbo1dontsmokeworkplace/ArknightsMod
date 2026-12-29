using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.NPCs.Enemy.Crazelyseon;

// Each slash has a networked origin. Render, dodge detection and damage
// all sample the very same segment, including its end caps.
internal static class FinaleBlade
{
    internal const int Hold = 6, Sweep = 68;
    internal const int Crossing = Hold / 2;
    internal const float Reach = 824, Width = 160;
    internal const float ClockInner = 228, ClockOuter = 922, ClockWidth = 34;
    internal static Vector2 Mirror(Vector2 axis) => new(-axis.X, axis.Y);

    internal static float Distance(float run) =>
        MathHelper.Lerp(-Reach, Reach, Crazelyseon.Smooth(run / Hold));

    internal static int Count(CrazelyseonHazard h) =>
        h.Kind == HazardKind.FinaleClock ? 3 : h.Turn == 0 ? 1 : 2;

    internal static void Segment(CrazelyseonHazard h, int i, out Vector2 start, out Vector2 end, out float width)
    {
        Vector2 center = h.Projectile.Center;
        if (h.Kind == HazardKind.FinaleClock)
        {
            float progress = Crazelyseon.Smooth(h.FlightTime / (Sweep - 1));
            Vector2 hand = h.Axis.RotatedBy(i * MathHelper.TwoPi / 3 + h.Turn * progress * 1.32f);
            start = center + hand * ClockInner;
            end = center + hand * ClockOuter;
            width = ClockWidth;
            return;
        }
        Vector2 extent = (i == 0 ? h.Axis : Mirror(h.Axis)) * Reach;
        start = center - extent;
        end = center + extent;
        width = Width;
    }

    internal static bool Hits(CrazelyseonHazard h, Rectangle box)
    {
        for (int i = 0; i < Count(h); i++)
        {
            Segment(h, i, out Vector2 from, out Vector2 to, out float width);
            float hit = 0;
            if (Collision.CheckAABBvLineCollision(box.TopLeft(), box.Size(), from, to, width, ref hit))
                return true;
        }
        return false;
    }

    internal static float Focus(CrazelyseonHazard h, Vector2 at)
    {
        float fade = Crazelyseon.Smooth((1100f - Vector2.Distance(h.Projectile.Center, at)) / 340f);
        return fade * Crazelyseon.Smooth(h.SampleTime / 9f) * Crazelyseon.Smooth(-h.FlightTime / 7f);
    }
}

public sealed class CrazelyseonTimeShear : ModPlayer
{

    public override void Kill(double damage, int hitDirection, bool pvp, PlayerDeathReason damageSource)
        => CrazelyseonWorld.RecordFinaleDeath(Player);

}

// Only the world simulation slows. Keep input, menus and presentation at
// their normal rate. No global speed setting survives the owning projectile.
public sealed class FinaleSlowMotion : ModSystem
{
    private int fraction;
    public override void Load()
    {
        if (!Main.dedServ) On_Main.DoUpdateInWorld += UpdateWorld;
    }
    public override void Unload()
    {
        if (!Main.dedServ) On_Main.DoUpdateInWorld -= UpdateWorld;
    }

    private void UpdateWorld(On_Main.orig_DoUpdateInWorld orig, Main self, System.Diagnostics.Stopwatch timer)
    {
        if (Main.netMode == NetmodeID.SinglePlayer && !Main.gameMenu && !Main.gamePaused &&
            Crazelyseon.FinaleFor(Main.LocalPlayer) is { } boss &&
            boss.CurrentCut() is { FlightTime: < 0 } cut)
        {
            // The hit test includes the whole player, including the ends of the line.
            if (!FinaleBlade.Hits(cut, Main.LocalPlayer.Hitbox))
                cut.LaunchNow();
            else
            {
                fraction += 3;
                if (fraction < 10) return;
                fraction -= 10;
                orig(self, timer);
                return;
            }
        }
        fraction = 0;
        orig(self, timer);
    }
}
