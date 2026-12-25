using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;

namespace ArknightsMod.Content.NPCs.Enemy.Crazelyseon;

// A single networked projectile represents the whole cut, including both arms of
// a cross. Show the exact same swept segments which can hit, once per player.
internal static class FinaleBlade
{
    internal const int Hold = 6, Sweep = 68;
    internal const int Crossing = Hold / 2;
    internal const float Reach = 412, Width = 84;
    internal const float ClockInner = 166, ClockOuter = 922, ClockWidth = 44;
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
            Vector2 hand = h.Axis.RotatedBy(i * MathHelper.TwoPi / 3 + h.Turn * progress * 1.85f);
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
    private Vector2 original, scaled;
    private bool applied;

    public override void PreUpdateMovement()
    {
        applied = false;
        if (Main.dedServ || Player.whoAmI != Main.myPlayer || Player.dead || Player.ghost) return;
        int index = NPC.FindFirstNPC(ModContent.NPCType<Crazelyseon>());
        if (index < 0 || Main.npc[index].ModNPC is not Crazelyseon { Attack: Crazelyseon.Move.Death } boss) return;
        foreach (var p in Main.ActiveProjectiles)
        {
            if (p.ModProjectile is not CrazelyseonHazard { Kind: HazardKind.FinaleCut } blade ||
                blade.Parent != boss || blade.FlightTime >= 0) continue;
            float focus = FinaleBlade.Focus(blade, Player.Center);
            if (focus <= 0) continue;
            // Only scale this tick's displacement, before vanilla tile collision.
            // Input, wing controls, immunity and every other player's clock keep running.
            original = Player.velocity;
            scaled = Player.velocity = original * (1f - .52f * focus);
            applied = true;
            return;
        }
    }

    public override void PostUpdate()
    {
        if (!applied) return;
        applied = false;
        // A stop, rebound or knockback owns that component. Never undo it.
        if (Player.velocity.X == scaled.X) Player.velocity.X = original.X;
        if (Player.velocity.Y == scaled.Y) Player.velocity.Y = original.Y;
    }
}
