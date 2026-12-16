using System;
using Microsoft.Xna.Framework;

namespace ArknightsMod.Content.OperatorSupport;

/// <summary>Stabilizes formation and locomotion independently of real combat aim.</summary>
internal sealed class OperatorFollowSteering
{
    private int travel, reversing, walkingFace, turnTicks;
    private float? lanePosition;
    private float flightAngle;
    internal Vector2 FlightHeading => new(MathF.Cos(flightAngle), MathF.Sin(flightAngle));
    internal float FlightWeight { get; private set; }
    internal int TravelDirection => travel == 0 ? 1 : travel;

    internal void ObserveOwner(int facing, Vector2 velocity)
    {
        float vx = velocity.X;
        if (travel == 0)
        {
            travel = MathF.Abs(vx) >= 2f ? Math.Sign(vx) : facing < 0 ? -1 : 1;
            flightAngle = travel < 0 ? MathHelper.Pi : 0f;
        }
        // Face-only mouse movements never mirror the whole squad. Real opposing
        // movement must persist before the formation crosses to its new slots.
        if (vx * travel <= -1.5f)
        {
            if (++reversing >= 16)
            {
                travel = Math.Sign(vx);
                reversing = 0;
            }
        }
        else reversing = 0;

        float horizontal = vx * travel >= 0f ? vx : 0f;
        float vertical = MathF.Abs(velocity.Y) > 1.2f ? velocity.Y : 0f;
        bool flyingAlong = horizontal * horizontal + vertical * vertical > 6.25f;
        FlightWeight = MathHelper.Lerp(FlightWeight, flyingAlong ? 1f : 0f, .12f);
        if (flyingAlong)
        {
            float requested = MathF.Atan2(vertical, horizontal);
            flightAngle += Math.Clamp(MathHelper.WrapAngle(requested - flightAngle), -.09f, .09f);
        }
    }

    internal float SlotOffset(float fixedOffset, bool fixedWorldSide)
    {
        float target = fixedOffset * (fixedWorldSide ? 1 : TravelDirection);
        lanePosition ??= target;
        float delta = target - lanePosition.Value;
        lanePosition += Math.Clamp(delta * .22f, -5f, 5f);
        if (MathF.Abs(target - lanePosition.Value) < .5f) lanePosition = target;
        return lanePosition.Value;
    }

    internal int WalkFacing(float actualVelocity, float watchDelta)
    {
        if (walkingFace == 0) walkingFace = TravelDirection;
        // A genuine stride follows movement immediately. Small corrections use
        // a two-tick deadband so operators never moonwalk at low follow speeds.
        float speed = MathF.Abs(actualVelocity);
        int desired = speed >= .55f ? Math.Sign(actualVelocity)
            : speed <= .18f && MathF.Abs(watchDelta) >= 24f ? Math.Sign(watchDelta) : 0;
        int requiredTicks = speed >= 1.4f ? 1 : speed >= .55f ? 2 : 15;
        if (desired == 0 || desired == walkingFace) turnTicks = 0;
        else if (++turnTicks >= requiredTicks)
        {
            walkingFace = desired;
            turnTicks = 0;
        }
        return walkingFace;
    }
}
