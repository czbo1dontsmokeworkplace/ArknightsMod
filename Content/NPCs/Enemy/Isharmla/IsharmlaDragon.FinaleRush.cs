using System;
using Microsoft.Xna.Framework;
using Terraria;

namespace ArknightsMod.Content.NPCs.Enemy.Isharmla;

public sealed partial class IsharmlaDragon
{
    internal const int RushLock = 66;
    private const int RushLaunch = RushLock + 42, RushRelease = RushLaunch + 46;
    private const float RushLength = 2500;

    private void FinaleRush(int age, int variant)
    {
        if (age < RushLock)
        {
            // Bank out to the nearer side. At a shore take the long way
            // inland so the return lane can cross the player's position.
            if (age == 0 && Authority)
            {
                Start = NPC.Center;
                AttackSide = Aim.X < 1500 ? 1 : Aim.X > Main.maxTilesX * 16 - 1500 ? -1 :
                    Start.X < Aim.X ? -1 : 1;
            }
            Vector2 offset = variant switch
            {
                1 => new Vector2(AttackSide * 1220, 360),
                2 => new Vector2(AttackSide * 660, -900),
                _ => new Vector2(AttackSide * 980, -100)
            };
            Vector2 station = IsharmlaRules.BoundedAim(Aim + offset);
            Vector2 next = Vector2.Hermite(Start, ((station - Start) * .68f).RotatedBy(AttackSide * .84f),
                station, Vector2.Zero, (age + 1f) / RushLock);
            NPC.velocity = LimitDashSpeed(next - NPC.Center, 54);
            return;
        }

        if (age == RushLock && Authority)
        {
            Player target = Main.player[NPC.target];
            Start = NPC.Center;
            Vector2 to = IsharmlaRules.BoundedAim(target.Center + LimitDashSpeed(target.velocity * 8, 180)) - Start;
            SweepDirection = to.LengthSquared() < 340 * 340 ? Vector2.Zero : Vector2.Normalize(to);
            NPC.netUpdate = true;
        }
        if (SweepDirection.LengthSquared() < .5f)
        {
            Navigate(Aim + new Vector2(AttackSide * 1200, -540), 18, .032f);
            return;
        }
        preparingPass = age < RushRelease;
        if (age < RushLaunch)
        {
            NPC.velocity = Vector2.Zero;
            Direction = FacingAngle.AngleTowards(PassDirection.ToRotation(), .09f).ToRotationVector2();
            Charge = IsharmlaRules.Smooth((age - RushLock) / (float)(RushLaunch - RushLock));
            if (age == RushLock) IsharmlaPresentation.Cue(5, Muzzle);
        }
        else if (age < RushRelease)
        {
            int flight = age - RushLaunch;
            if (flight == 0)
            {
                IsharmlaPresentation.Cue(4, Muzzle);
                IsharmlaPresentation.Impact(Muzzle, 2.3f);
            }
            float peak = variant == 1 ? 59 : variant == 2 ? 51 : 43;
            float speed = peak * IsharmlaRules.Smooth((flight + 1) / 10f);
            // Apply the tighter shoreline brake to both axes. This keeps the
            // entire approach on the lane even at the outermost ocean edge.
            Vector2 requested = PassDirection * speed;
            Vector2 limited = LimitToWorld(NPC.Center, requested);
            float ratioX = requested.X == 0 ? 1 : limited.X / requested.X;
            float ratioY = requested.Y == 0 ? 1 : limited.Y / requested.Y;
            NPC.velocity = requested * Math.Min(ratioX, ratioY);
            Vector2 lane = NPC.Center + NPC.velocity - Start;
            float travel = Vector2.Dot(lane, PassDirection);
            ContactActive = NPC.velocity.LengthSquared() > 20 * 20 && travel >= 0 && travel <= RushLength &&
                Math.Abs(lane.X * PassDirection.Y - lane.Y * PassDirection.X) < CourseDrift;
            Charge = 1 - IsharmlaRules.Smooth(flight / 16f);
            PassPressure(Main.player[NPC.target]);
        }
        else NPC.velocity = IsharmlaMotion.Brake(NPC.velocity, .11f, 2.6f);
    }

    private void DrawFinaleRushGuide()
    {
        if (LocalTimer >= IsharmlaFinale.Coda || SweepDirection.LengthSquared() < .5f) return;
        var (move, tick, _, _) = Isharmla.FinaleCue(LocalTimer);
        if (move == Isharmla.FinaleMove.Rush && tick >= RushLock && tick < RushLaunch &&
            finaleCueStart == LocalTimer - tick)
            DrawDashGuide(Start, PassDirection, RushLength, PassHalfWidth(PassDirection), tick - RushLock, RushLaunch - RushLock);
    }
}
