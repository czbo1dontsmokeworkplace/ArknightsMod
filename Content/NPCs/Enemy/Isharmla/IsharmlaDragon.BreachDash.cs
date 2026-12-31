using System;
using Microsoft.Xna.Framework;
using Terraria;

namespace ArknightsMod.Content.NPCs.Enemy.Isharmla;

public sealed partial class IsharmlaDragon
{
    private const int DiveTicks = 60, BankTicks = 40;
    private const int DashLaunch = DiveTicks + BankTicks, DashFlight = 64, DashLanding = DashLaunch + DashFlight;
    private const int DashTell = 48;
    internal const int BreachDashDuration = DashLanding + 16;
    private const float DashSpan = 1040f, DashDepth = 260f;
    private int attacksBeforeDash; // Only the server selects attacks.

    private bool CanBreachDash(Isharmla boss, Vector2 target) =>
        boss is { Stage: TideStage.Leviathan or TideStage.LastTide, Transition: 0 } &&
        boss.Anchor.Y >= 800 && boss.Anchor.Y < Main.maxTilesY * 16 - 1000 &&
        Math.Abs(target.Y - boss.Anchor.Y) < 1450 && Vector2.DistanceSquared(NPC.Center, target) < 2600 * 2600;

    private void LockBreachDash(Isharmla boss)
    {
        // Reuse the synced start, first control point, apex and side. The waterline
        // is fixed for the encounter. A moving player cannot drag the landing point.
        const float margin = DashSpan + 420;
        float sea = boss.Anchor.Y;
        Aim.X = MathHelper.Clamp(Aim.X, margin, Main.maxTilesX * 16 - margin);
        Aim.Y = Math.Max(360, sea - MathHelper.Clamp(sea - Aim.Y + 100, 470, 860));
        AttackSide = Start.X > Aim.X ? 1 : -1;
        SweepDirection = IsharmlaRules.BoundedAim(Start + NPC.velocity * 16);
    }

    private Vector2 BreachPoint(float u, float sea)
    {
        float x = 1 - 2 * u;
        return Aim + new Vector2(AttackSide * DashSpan * x, (sea + DashDepth - Aim.Y) * x * x);
    }

    private bool OnBreachArc(Vector2 point, float sea)
    {
        float u = .5f - .5f * AttackSide * (point.X - Aim.X) / DashSpan;
        return u is >= 0 and <= 1 && Math.Abs(point.Y - BreachPoint(u, sea).Y) < 28f;
    }

    private static Vector2 LimitDashSpeed(Vector2 velocity, float maximum) =>
        velocity.LengthSquared() > maximum * maximum ? Vector2.Normalize(velocity) * maximum : velocity;

    private Vector2 DivePoint(Vector2 launch)
    {
        // Turn from a downward dive to the exact launch tangent over a submerged
        // circular arc. Mirror it in local X so the turn fits even at the map edge.
        const float radius = 310;
        float angle = MathHelper.Pi + MathF.Atan2(DashSpan, 2 * (launch.Y - Aim.Y));
        Vector2 arm = new(-AttackSide * radius, 0);
        Vector2 pivot = launch - arm.RotatedBy(-AttackSide * angle);
        if (LocalTimer >= DiveTicks)
            return pivot + arm.RotatedBy(-AttackSide * angle * (LocalTimer - DiveTicks + 1f) / BankTicks);

        Vector2 entry = pivot + arm;
        Vector2 control = entry - Vector2.UnitY * (radius * angle / BankTicks * DiveTicks / 3f);
        float u = (LocalTimer + 1f) / DiveTicks;
        return Vector2.Lerp(Start, SweepDirection, u) * ((1 - u) * (1 - u))
            + Vector2.Lerp(SweepDirection, control, u) * (2 * u * (1 - u))
            + Vector2.Lerp(control, entry, u) * (u * u);
    }

    private void BreachDash(Isharmla boss)
    {
        preparingPass = LocalTimer >= DashLaunch - DashTell && LocalTimer < DashLanding;
        float sea = boss.Anchor.Y;
        if (LocalTimer < DashLaunch)
        {
            Vector2 launch = BreachPoint(0, sea);
            NPC.velocity = LimitDashSpeed(DivePoint(launch) - NPC.Center, 80);
            Charge = IsharmlaRules.Smooth(1f - (DashLaunch - LocalTimer) / (float)DashTell);
            if (LocalTimer == DashLaunch - DashTell) IsharmlaPresentation.Cue(5, launch);
        }
        else if (LocalTimer < DashLanding)
        {
            int age = LocalTimer - DashLaunch;
            Vector2 next = BreachPoint((age + 1f) / DashFlight, sea);
            NPC.velocity = LimitDashSpeed(next - NPC.Center, 80);
            ContactActive = OnBreachArc(NPC.Center, sea) && NPC.velocity.LengthSquared() > 22 * 22;
            Charge = 1f - .55f * IsharmlaRules.Smooth(age / 16f);
            if (age == 0) IsharmlaPresentation.Cue(4, Muzzle);
        }
        else NPC.velocity *= .89f;
    }

    private void DrawBreachGuide()
    {
        int elapsed = LocalTimer - (DashLaunch - DashTell);
        if (elapsed < 0 || elapsed >= DashTell || Boss is not { } boss) return;
        float opacity = DashGuideOpacity(elapsed, DashTell);
        Vector2 left = default, right = default;
        const int steps = 36;
        for (int i = 0; i <= steps; i++)
        {
            float u = i / (float)steps;
            Vector2 point = BreachPoint(u, boss.Anchor.Y);
            Vector2 axis = new Vector2(-AttackSide * DashSpan, (4 * u - 2) * (boss.Anchor.Y + DashDepth - Aim.Y))
                .SafeNormalize(Vector2.UnitX);
            Vector2 edge = new Vector2(-axis.Y, axis.X) * PassHalfWidth(axis);
            if (i > 0)
            {
                float glow = opacity * (.69f + .25f * MathF.Cos(18f * u - elapsed * .25f));
                IsharmlaVisuals.DrawReadableRail(left, point - edge, IsharmlaVisuals.ShotBlue, glow, 3f);
                IsharmlaVisuals.DrawReadableRail(right, point + edge, IsharmlaVisuals.ShotBlue, glow, 3f);
            }
            left = point - edge;
            right = point + edge;
        }
    }
}
