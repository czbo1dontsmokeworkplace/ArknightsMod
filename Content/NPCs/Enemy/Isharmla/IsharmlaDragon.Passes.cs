using System;
using Microsoft.Xna.Framework;
using Terraria;

namespace ArknightsMod.Content.NPCs.Enemy.Isharmla;

public sealed partial class IsharmlaDragon
{
    internal const int PassPeriod = 160, PassLock = 48, PassLaunch = 86, PassRelease = 132;
    internal int PassBeat => LocalTimer % PassPeriod;
    internal bool PassPattern => Pattern is 0 or 1 or 4;
    internal bool PassTelegraph => PassPattern && PassBeat >= PassLock && PassBeat < PassLaunch &&
        SweepDirection.LengthSquared() > .5f;
    internal Vector2 PassDirection => SweepDirection.SafeNormalize(Direction);

    // One threat per beat: broad setup arc, locked warning, accelerating pass, then coast.
    private void TidalPass(Isharmla boss, Player p, bool final, bool aerial)
    {
        int beat = PassBeat;
        bool paired = Pattern == 1 && boss.Mounted;
        int side = LocalTimer / PassPeriod % 2 == 0 ? AttackSide : -AttackSide;
        if (beat == 1)
        {
            SweepDirection = Vector2.Zero;
            Lock(p);
        }
        float mapRight = Main.maxTilesX * 16;
        int coast = Aim.X < 1900 ? 1 : Aim.X > mapRight - 1900 ? -1 : 0;
        int alongBank = Aim.Y < 1900 ? 1 : Aim.Y > Main.maxTilesY * 16 - 1900 ? -1 : side;
        if (beat < PassLock)
        {
            float elevation = aerial ? -630 : paired ? 110 : 270;
            Vector2 station = Aim + (paired && coast != 0
                ? new Vector2(coast * 160, -alongBank * 880)
                : new Vector2(side * 900, elevation));
            Navigate(station, MathHelper.Lerp(35, 22, IsharmlaRules.Smooth(beat / (float)PassLock)), .079f);
            return;
        }
        if (beat == PassLock && Authority)
        {
            Vector2 target = p.Center + Vector2.Clamp(p.velocity * (paired ? 8 : 12), new(-260), new(260));
            if (paired)
            {
                // Commit to a parallel pass just below the player rather than crossing the open lane.
                // An ocean-edge duet runs up/down the shoreline instead of charging into the world border.
                int shorelineHeading = NPC.Center.Y < 1500 ? 1
                    : NPC.Center.Y > Main.maxTilesY * 16 - 1700 ? -1
                    : Math.Abs(NPC.velocity.Y) > 2 ? Math.Sign(NPC.velocity.Y) : alongBank;
                SweepDirection = coast != 0
                    ? new Vector2(coast * .12f, shorelineHeading).SafeNormalize(Vector2.UnitY)
                    : OceanHeading(new Vector2(-side, .045f));
            }
            else
            {
                Vector2 toTarget = IsharmlaRules.BoundedAim(target) - NPC.Center;
                // Don't bait a cheap strike if the player is already inside the dragon's head.
                SweepDirection = toTarget.LengthSquared() < 340 * 340
                    ? Vector2.Zero : OceanHeading(toTarget.SafeNormalize(Direction));
            }
            LockChargeLane(PassLaunch - PassLock, paired ? 1.63f : 1.48f);
            NPC.netUpdate = true;
        }
        if (SweepDirection.LengthSquared() < .5f)
        {
            Navigate(p.Center + new Vector2(side * 1150, -520), 23, .055f);
            return;
        }
        preparingPass = beat < PassRelease;
        if (beat < PassLaunch)
        {
            Charge = IsharmlaRules.Smooth((beat - PassLock) / (float)(PassLaunch - PassLock));
            NPC.velocity = IsharmlaMotion.WindUp(NPC.velocity, Direction, PassDirection);
            if (beat == PassLock + 6) IsharmlaPresentation.Cue(5, Muzzle);
            if (paired && beat == PassLock + 12)
            {
                IsharmlaPresentation.Cue(1, boss.NPC.Center);
                boss.PrepareMountedPass(this);
            }
        }
        else if (beat < PassRelease)
        {
            NPC.velocity = IsharmlaMotion.PowerPass(NPC.velocity, PassDirection, beat - PassLaunch,
                final ? 56 : paired ? 50 : 48);
            ContactActive = beat >= PassLaunch + 6 && NPC.velocity.LengthSquared() > 22 * 22;
            Charge = 1 - IsharmlaRules.Smooth((beat - PassLaunch) / 16f);
            if (beat == PassLaunch)
            {
                IsharmlaPresentation.Cue(4, Muzzle);
                IsharmlaPresentation.Impact(Muzzle, paired ? 2.8f : 2.3f);
            }
        }
        else
        {
            // Coast first. The following beat will turn the head back on a banked curve.
            NPC.velocity = IsharmlaMotion.Brake(NPC.velocity, .055f, 1.65f);
        }
        Jaw = MathHelper.Lerp(Jaw, Charge * .25f + (ContactActive ? .19f : 0), .14f);
    }

    private void LockChargeLane(int windup, float maxRedirect)
    {
        Start = NPC.Center;
        if (SweepDirection.LengthSquared() < .5f) return;
        Vector2 velocity = NPC.velocity;
        Vector2 heading = velocity.SafeNormalize(Direction);
        // Publish the end of the harmless turn as the fixed start of the strike, instead of
        // pulling the head sideways onto a line drawn through its old position.
        SweepDirection = heading.ToRotation().AngleTowards(SweepDirection.ToRotation(), maxRedirect).ToRotationVector2();
        for (int i = 0; i < windup; i++)
        {
            velocity = IsharmlaMotion.WindUp(velocity, heading, SweepDirection);
            velocity = LimitToWorld(Start, velocity);
            Start += velocity;
        }
    }

    internal bool SegmentCanJoinPass(Vector2 center, int order)
    {
        if (barrageAge >= 0) return order <= 3;
        if (Pattern == (int)TideMotion.BreachDash)
            return order <= 3 && Boss is { } boss && OnBreachArc(center, boss.Anchor.Y);
        // Only the leading, already aligned body joins a warned pass. A lagging tail
        // can be on the other side of the screen from the head and must not arm blindly.
        if (order > 3) return false;
        Vector2 offset = center - NPC.Center, axis = Pattern == 3 ? PortalOutgoing : PassDirection;
        Vector2 lane = center - (Pattern == 3 ? PortalExit : Start);
        return Vector2.Dot(offset, axis) <= 45 && Vector2.Dot(lane, axis) >= 0 &&
            Math.Abs(offset.X * axis.Y - offset.Y * axis.X) < 76 &&
            Math.Abs(lane.X * axis.Y - lane.Y * axis.X) + ProjectedHalfWidth(axis, 120, 106) <= PassHalfWidth(axis);
    }

    // NPC hitboxes stay axis-aligned when the sprite banks. Cover their projection
    // onto the normal of the announced lane, including allowable course drift.
    private const float CourseDrift = 52f;
    private static float ProjectedHalfWidth(Vector2 axis, int width, int height) =>
        .5f * (Math.Abs(axis.Y) * IsharmlaRules.DragonHitbox(width) + Math.Abs(axis.X) * IsharmlaRules.DragonHitbox(height));
    private static float PassHalfWidth(Vector2 axis) => CourseDrift + ProjectedHalfWidth(axis, 180, 160);

    private void DrawPassGuide()
    {
        if (!PassTelegraph || Boss is not { Transition: 0 } || Dying > 0) return;
        Vector2 axis = PassDirection;
        DrawDashGuide(Start, axis, 2200, PassHalfWidth(axis), PassBeat - PassLock, PassLaunch - PassLock);
    }

    internal static float DashGuideOpacity(int elapsed, int windup)
    {
        const int rise = 12, fade = 15, clear = 2;
        return IsharmlaRules.Smooth(elapsed / (float)rise) *
            IsharmlaRules.Smooth((windup - clear - elapsed) / (float)fade);
    }

    private static void DrawDashGuide(Vector2 origin, Vector2 axis, float length, float width, int elapsed, int windup)
    {
        float opacity = DashGuideOpacity(elapsed, windup);
        if (opacity <= 0) return;
        IsharmlaPresentation.DrawChargeLane(origin, origin + axis * length,
            new Color(129, 223, 253), 1f, width, visibility: opacity);
    }

    // Prefer the visible upper side of the lane; at the map ceiling, mark the other side.
    internal Vector2 PassOpenSide(Vector2 axis)
    {
        Vector2 side = new(axis.Y, -axis.X);
        if (Math.Abs(axis.Y) > .7f)
        {
            int inland = Aim.X < Main.maxTilesX * 8 ? 1 : -1;
            return side.X * inland < 0 ? -side : side;
        }
        if (side.Y > 0) side = -side;
        if (Aim.Y + side.Y * 360 < 680) side = -side;
        return side;
    }
}
