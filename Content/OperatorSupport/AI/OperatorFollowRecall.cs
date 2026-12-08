using System;
using Microsoft.Xna.Framework;
using Terraria;

namespace ArknightsMod.Content.OperatorSupport;

/// <summary>Collects evidence that an operator cannot follow. Never warp just because
/// the owner sprinted ahead for a few frames or the operator briefly changed lanes.</summary>
internal sealed class OperatorFollowRecall
{
    private int cooldown, fallTicks, blockedTicks, failedJumps, jumpAge, farLostTicks;
    private float pressure, gapTrend, lastGap, jumpStartGap, jumpBestGap, jumpAdvance;
    private Vector2? previousOwner;
    private Vector2 jumpStart, travelDirection;
    private bool jumpInProgress;

    internal bool ShouldRecall(Projectile body, Player owner) => ShouldRecallDuringAttack(body, owner, false);

    internal bool ShouldRecallDuringAttack(Projectile body, Player owner, bool pressingAttack)
    {
        Vector2 relative = body.Center - owner.Center;
        if (!float.IsFinite(relative.X) || !float.IsFinite(relative.Y))
            return cooldown == 0 || --cooldown == 0;

        float gap = relative.Length();
        bool ownerWarped = previousOwner.HasValue &&
            Vector2.DistanceSquared(previousOwner.Value, owner.Center) > 480f * 480f;
        if (previousOwner.HasValue)
            gapTrend = MathHelper.Lerp(gapTrend, Math.Clamp(gap - lastGap, -24f, 24f), .075f);
        previousOwner = owner.Center;
        lastGap = gap;

        int gravity = owner.gravDir < 0f ? -1 : 1;
        float drop = relative.Y * gravity;
        bool fallingAway = drop > 192f && (body.velocity.Y - owner.velocity.Y) * gravity > 2.5f &&
            body.velocity.Y * gravity > 3f;
        fallTicks = fallingAway ? Math.Min(fallTicks + 1, 120) : Math.Max(fallTicks - 3, 0);
        if (cooldown > 0)
        {
            cooldown--;
            return ownerWarped && gap > 480f;
        }

        Vector2 viewport = Main.dedServ ? new Vector2(1920, 1080)
            : new Vector2(Main.screenWidth, Main.screenHeight) / Vector2.Max(Main.GameViewMatrix.Zoom, new Vector2(.25f));
        // One third of the visible screen radius, in world pixels. Clamp pathological
        // zoom/resolution values, not the normal 1080p through 4K range.
        float near = Math.Clamp(viewport.Length() / 6f, 180f, 840f) * (pressingAttack ? 1.65f : 1f);
        // An ordinary long sprint may create a big gap even in clear air.
        // Use elapsed separation and a genuine loss of progress before emergency recovery.
        bool far = gap > Math.Max(1650f, near * 3.8f);
        bool lost = gapTrend > .9f || blockedTicks >= 20 ||
            (body.velocity.LengthSquared() < 9f && owner.velocity.LengthSquared() < 9f);
        farLostTicks = far && lost ? Math.Min(120, farLostTicks + 1) : Math.Max(0, farLostTicks - 4);
        if (farLostTicks >= 95 || (ownerWarped && gap > 200f) ||
            (fallTicks >= 42 && drop > Math.Max(460f, near * 1.12f)))
            return true;

        float scale = gap / near;
        bool fast = owner.velocity.LengthSquared() >= 9f * 9f ||
            body.velocity.LengthSquared() >= 9f * 9f;
        int neededJumps = scale <= 1f ? 3 : scale < 1.75f ? 2 : 1;
        int neededBlocked = scale <= 1f ? 85 : scale < 1.75f ? 55 : 30;
        bool blocked = failedJumps >= neededJumps && blockedTicks >= neededBlocked;
        // Near misses don't matter; let the AI finish climbing/landing. Repeated
        // failed jumps may still justify a warp if the owner stopped and waits.
        if (gap < 96f || gapTrend < -.9f || (scale <= 1f && !blocked))
        {
            pressure = Math.Max(0f, pressure - 4f);
            return false;
        }

        bool trailingWellOutside = scale >= 1.75f && gap > 560f;
        bool needsHelp = blocked || (trailingWellOutside && !fast && (gapTrend > .55f || blockedTicks >= 50));
        if (!needsHelp)
            pressure = Math.Max(0f, pressure - 3f);
        else
        {
            float distanceUrgency = Math.Clamp((scale - 1f) * .8f, 0f, 2f);
            float separating = Math.Clamp(gapTrend * .28f, 0f, 1.1f);
            pressure += (blocked ? 1.25f : .55f) + distanceUrgency + separating;
        }
        return pressure >= (fast ? 180f : 105f);
    }

    internal void ObserveTraversal(Projectile body, Player owner, bool grounded, bool startJump,
        bool obstruction, int gravity)
    {
        blockedTicks = obstruction ? Math.Min(240, blockedTicks + 1) : Math.Max(0, blockedTicks - 1);
        float gap = Vector2.Distance(body.Center, owner.Center);
        if (jumpInProgress)
        {
            jumpAge++;
            jumpBestGap = Math.Min(jumpBestGap, gap);
            Vector2 change = body.Center - jumpStart;
            jumpAdvance = Math.Max(jumpAdvance, Vector2.Dot(change, travelDirection));
            if ((grounded && jumpAge >= 4) || jumpAge >= 58)
            {
                bool crossed = jumpAdvance >= 26f &&
                    (!grounded || Vector2.Dot(change, travelDirection) >= 20f);
                if (crossed || gap < jumpStartGap - 32f || (jumpBestGap < jumpStartGap - 44f && !obstruction))
                    failedJumps = 0;
                else if (obstruction || blockedTicks > 14)
                    failedJumps = Math.Min(6, failedJumps + 1);
                jumpInProgress = false;
            }
        }

        if (startJump && !jumpInProgress)
        {
            jumpInProgress = true;
            jumpAge = 0;
            jumpStartGap = jumpBestGap = gap;
            jumpAdvance = 0f;
            jumpStart = body.Center;
            Vector2 delta = owner.Center - body.Center;
            travelDirection = MathF.Abs(delta.X) >= 35f ? new Vector2(Math.Sign(delta.X), 0f)
                : new Vector2(0f, -gravity);
        }
        if ((gap < 84f || blockedTicks == 0 && gapTrend < -.8f) && !jumpInProgress)
            failedJumps = 0;
    }

    internal void Delay() { cooldown = 14; pressure = 0f; }

    internal void Reset()
    {
        cooldown = 180;
        fallTicks = blockedTicks = failedJumps = jumpAge = farLostTicks = 0;
        pressure = gapTrend = 0f;
        previousOwner = null;
        jumpInProgress = false;
    }
}
