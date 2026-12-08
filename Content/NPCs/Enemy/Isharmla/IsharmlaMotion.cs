using System;
using Microsoft.Xna.Framework;
using Terraria;

namespace ArknightsMod.Content.NPCs.Enemy.Isharmla;

// Movement changes velocity, never the worm's recorded position. Portals own the only route discontinuities.
internal static class IsharmlaMotion
{
    internal static Vector2 Swim(Vector2 velocity, Vector2 heading, Vector2 offset, float speed, float turn)
    {
        float current = velocity.Length();
        float angle = (current > .35f ? velocity : heading).ToRotation();
        float goal = offset.SafeNormalize(heading).ToRotation();
        float error = Math.Abs(MathHelper.WrapAngle(goal - angle));
        float turnLoad = IsharmlaRules.Smooth((error - .25f) / 1.8f);
        float target = Math.Max(Math.Min(14f, speed), speed * MathHelper.Lerp(1, .69f, turnLoad));
        float braking = .65f + speed * .019f;
        float next = Approach(current, target, target > current ? .28f + speed * .012f : braking);
        // Radius is bounded even at low speed. A turn is a swim-by, not a pivot around a waypoint.
        float steering = Math.Min(Math.Min(turn, .052f), next / 320f);
        return angle.AngleTowards(goal, steering).ToRotationVector2() * next;
    }

    internal static Vector2 Hover(Vector2 velocity, Vector2 offset, float response, float speed)
    {
        // A critically damped spring has a soft arrival without circling or crossing the hovering point.
        float frequency = MathHelper.Clamp(.055f + response * .38f, .07f, .115f);
        float reach = speed * 2 / frequency;
        if (offset.LengthSquared() > reach * reach) offset = offset.SafeNormalize(Vector2.UnitY) * reach;
        Vector2 acceleration = offset * (frequency * frequency) - velocity * (2 * frequency);
        float limit = .65f + speed * .035f;
        if (acceleration.LengthSquared() > limit * limit) acceleration = acceleration.SafeNormalize(Vector2.UnitY) * limit;
        Vector2 result = velocity + acceleration;
        if (velocity.LengthSquared() <= speed * speed && result.LengthSquared() > speed * speed)
            result = result.SafeNormalize(Vector2.UnitY) * speed;
        return result;
    }

    internal static Vector2 WindUp(Vector2 velocity, Vector2 heading, Vector2 locked)
    {
        float current = velocity.Length();
        float angle = (current > .35f ? velocity : heading).ToRotation();
        float speed = Approach(current, 16, 1.05f);
        return angle.AngleTowards(locked.ToRotation(), Math.Min(.052f, speed / 300f)).ToRotationVector2() * speed;
    }

    internal static Vector2 PowerPass(Vector2 velocity, Vector2 locked, int age, float peak)
    {
        float launch = IsharmlaRules.Smooth(age / 21f);
        float release = IsharmlaRules.Smooth((age - 33) / 23f);
        float angle = velocity.LengthSquared() > .12f ? velocity.ToRotation() : locked.ToRotation();
        float goal = locked.ToRotation();
        float error = Math.Abs(MathHelper.WrapAngle(goal - angle));
        float speed = MathHelper.Lerp(16, peak, launch) * (1 - release * .26f);
        speed = MathHelper.Lerp(speed, 17f, IsharmlaRules.Smooth((error - .045f) / .52f));
        float current = velocity.Length();
        float next = Approach(current, speed, speed > current ? 3.1f : 1.7f);
        return angle.AngleTowards(goal, Math.Min(.044f, next / 340f)).ToRotationVector2() * next;
    }

    internal static Vector2 Brake(Vector2 velocity, float drag, float deceleration)
    {
        float speed = velocity.Length();
        return speed < .03f ? Vector2.Zero : velocity / speed * Math.Max(0, speed - Math.Min(deceleration, speed * drag));
    }

    private static float Approach(float current, float target, float amount)
        => current + MathHelper.Clamp(target - current, -amount, amount);
}
