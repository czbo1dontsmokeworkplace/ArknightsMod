using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.OperatorSupport;

internal sealed class OperatorMotion
{
    private const int MaxThreats = 12;
    private readonly Projectile[] bullets = new Projectile[MaxThreats];
    private readonly float[] distances = new float[MaxThreats];
    // Only run the relevant vanilla jump/wing routines on this isolated state. Running a
    // second full Player.Update could pick up items, fire accessories, or control the camera.
    private Player movement;
    private int threatCount, nextRead, dodgeTicks, dodgeSign, dodgeCooldown, groundedMemory, formationStep;
    private int direction, blockCooldown;
    private readonly OperatorFollowRecall recall = new();
    private int terrainJumpHold, terrainJumpCooldown, gapProbeDelay, gapProbeSign, gapProbeGravity;
    private Vector2 gapProbeOrigin;
    private bool gapProbeResult;
    private int dropRetry, dropTravel;
    private float dropLandingY, dropColumn;
    private bool approachingDrop;

    // Look for a nearby exit when our formation slot is over a solid block or lava.
    private bool FindDrop(Projectile body, int gravity, float depth, float delta)
    {
        int side = delta < 0 ? -1 : 1;
        for (int i = 1; i <= 16; i++)
        {
            Vector2 at = body.position + new Vector2(side * ((i + 1) / 2) * (i % 2 == 1 ? 20 : -20), 0);
            if (!OperatorTerrain.TryDrop(at, body.width, body.height, gravity, depth, out _)) continue;
            bool clear = true;
            for (int x = 8; x < Math.Abs(at.X - body.position.X); x += 8)
            {
                Vector2 probe = body.position + new Vector2(Math.Sign(at.X - body.position.X) * x, 0);
                if (!OperatorTerrain.TrySupport(probe, body.width, body.height, gravity, 2, out _))
                { clear = false; break; }
            }
            if (!clear) continue;
            dropColumn = at.X;
            return true;
        }
        return false;
    }

    private bool dodgeJump;
    private int dashTicks, dashCooldown, dashDirection;
    private OperatorDashProfile activeDash;
    internal bool Dashing => dashTicks > 0;
    internal string ActiveDashId => Dashing ? activeDash.Id : null;
    internal int BlockTicks { get; private set; }
    internal bool Evading => dodgeTicks > 0;
    internal bool Flying { get; private set; }

    internal bool ShouldRecall(Projectile body, Player owner, bool pressingAttack = false) => recall.ShouldRecallDuringAttack(body, owner, pressingAttack);
    internal void DelayRecall() => recall.Delay();

    internal void Update(Projectile body, Player owner, Vector2 goal, bool defender, bool holdingThreatLine = false, bool settlingFormation = false)
    {
        int gravity = owner.gravDir < 0 ? -1 : 1;
        movement ??= new Player { whoAmI = Main.maxPlayers, active = false };
        if (movement.gravDir != gravity)
        {
            movement.jump = 0;
            groundedMemory = dropTravel = dropRetry = 0;
            approachingDrop = false;
        }
        bool grounded = Grounded(body, gravity);
        if (gapProbeDelay > 0) gapProbeDelay--;
        if (terrainJumpCooldown > 0) terrainJumpCooldown--;
        if (terrainJumpHold > 0) terrainJumpHold--;
        groundedMemory = grounded ? 5 : Math.Max(0, groundedMemory - 1);
        UpdateCapability(body, owner, gravity, grounded);

        float delta = goal.X - body.Center.X;
        float rise = (body.Center.Y - goal.Y) * gravity;
        var wingStats = owner.GetWingStats(owner.wingsLogic);
        float speed = Math.Max(owner.accRunSpeed, owner.maxRunSpeed);
        if (!grounded && owner.wingsLogic > 0) speed = Math.Max(speed, wingStats.AccRunSpeedOverride);
        speed = Math.Max(1f, speed);
        if (nextRead > 0) nextRead--;
        if (dodgeTicks > 0) dodgeTicks--;
        if (dodgeCooldown > 0) dodgeCooldown--;
        if (BlockTicks > 0) BlockTicks--;
        if (blockCooldown > 0) blockCooldown--;
        if (nextRead == 0)
        {
            nextRead = 5 + body.identity % 3;
            ReadHazards(body);
            float jumpV = (owner.jumpBoost ? 6.51f : 5.01f) + owner.jumpSpeedBoost;
            if (threatCount > 0 && BlockTicks == 0 && dodgeTicks == 0)
                React(body, defender, goal, gravity, speed, jumpV);
        }

        if (settlingFormation && !Evading)
        {
            // Arrive into a small band. Re-open it only after a real separation
            // so crossing the exact desired point does not bounce the controls.
            float ahead = delta + Math.Clamp(owner.velocity.X - body.velocity.X, -8f, 8f) * 2.5f;
            if (formationStep != 0 && ahead * formationStep < 11f) formationStep = 0;
            if (formationStep == 0 && MathF.Abs(ahead) > 24f) formationStep = Math.Sign(ahead);
            direction = formationStep;
        }
        else
        {
            formationStep = 0;
            direction = Math.Abs(delta) < 13f ? 0 : Math.Sign(delta);
        }
        if (Evading) direction = dodgeSign;
        // Only follow an owner who actually descended. An enemy below our
        // platform must not pull a guard down through it.
        float ownerDepth = (owner.Center.Y - body.Center.Y) * gravity;
        bool descend = ownerDepth >= 14f && (settlingFormation || rise <= -12f || ownerDepth >= 80f);
        if (dropRetry > 0) dropRetry--;
        if (dropTravel > 0 && (--dropTravel == 0 || grounded || (dropLandingY - body.position.Y) * gravity < -.5f))
            dropTravel = 0;
        if (!descend || !grounded || Evading) approachingDrop = false;
        bool fallDown = false;
        if (grounded && descend && !Evading && (dropRetry == 0 || approachingDrop))
        {
            if (OperatorTerrain.TryDrop(body.position, body.width, body.height, gravity, ownerDepth, out var landing))
            {
                fallDown = true;
                dropTravel = 150;
                dropLandingY = landing.Y;
                dropColumn = body.position.X;
                approachingDrop = false;
                dropRetry = 0;
                terrainJumpHold = formationStep = dashTicks = movement.jump = 0;
            }
            else if (!approachingDrop || dropRetry == 0 || Math.Abs(body.position.X - dropColumn) < 2f)
            {
                approachingDrop = FindDrop(body, gravity, ownerDepth, delta);
                dropRetry = approachingDrop ? 90 : 12;
            }
        }
        bool followingDrop = dropTravel > 0 || approachingDrop;
        if (followingDrop)
        {
            delta = dropColumn - body.position.X;
            direction = Math.Abs(delta) < 1f ? 0 : Math.Sign(delta);
            rise = 0;
        }
        bool blocked = direction != 0 && Collision.SolidCollision(
            body.position + new Vector2(direction * (MathF.Abs(body.velocity.X) + 5f), gravity > 0 ? 0f : 5f),
            body.width, body.height - 5);
        bool seekUp = rise > 22f && Math.Abs(delta) < Math.Max(96f, rise * .85f);
        bool hasHeadroom = !Collision.SolidCollision(body.position - new Vector2(0, gravity * 5f), body.width, body.height);
        bool edge = false, leap = false;
        if (grounded && direction != 0 && !blocked && !followingDrop && Math.Abs(delta) > 16f)
        {
            float velocity = MathF.Abs(body.velocity.X);
            float lookAhead = body.width * .55f + 6f + velocity * 1.8f;
            Vector2 ahead = body.position + new Vector2(direction * lookAhead, 0);
            // A far probe can overlap a step before the actor is close enough for the
            // immediate bumper. An occupied probe is an obstacle, not empty footing.
            blocked = Collision.SolidCollision(ahead + new Vector2(0f, gravity < 0 ? 5f : 0f),
                body.width, body.height - 5);
            edge = !blocked && !OperatorTerrain.TryWalkingSupport(body.position, ahead, body.width, body.height, gravity);
            if (edge && hasHeadroom && terrainJumpCooldown == 0)
                leap = CheckGap(body, owner, direction, gravity, speed);
        }
        bool edgeStop = edge && !leap;
        if (edgeStop)
        {
            direction = 0;
            // Braking isn't a jump; don't drift off the edge on stored dash/run velocity.
            body.velocity.X = 0;
        }
        float intended = direction * speed;
        if (settlingFormation && !Evading && direction != 0 && MathF.Abs(delta) < 52f)
            intended = Math.Clamp(owner.velocity.X + delta * .17f, -speed, speed);
        float speedChange = (direction == 0 ? Math.Max(.02f, owner.runSlowdown) :
            Math.Max(.02f, owner.runAcceleration) * (grounded ? 1f : 1.4f));
        if (!grounded && owner.wingsLogic > 0)
            speedChange *= Math.Max(1f, wingStats.AccRunAccelerationMult);
        if (Evading)
            speedChange = Math.Max(speedChange, speed * .30f);
        body.velocity.X = MoveTowards(body.velocity.X, intended, speedChange);

        if (followingDrop)
        {
            body.velocity.X = Math.Clamp(delta, -Math.Min(3f, speed), Math.Min(3f, speed));
            dashTicks = 0;
        }
        bool terrainJump = !edgeStop && (leap || (blocked && terrainJumpCooldown == 0));
        bool mustJump = !followingDrop && !edgeStop && (seekUp || terrainJump || terrainJumpHold > 0 || (Evading && dodgeJump));
        if (fallDown)
            body.velocity.Y = Math.Max(3f, body.velocity.Y * gravity) * gravity;

        movement.velocity = body.velocity;
        if (grounded && !fallDown) movement.velocity.Y = 0f;
        movement.direction = direction != 0 ? direction : owner.direction;
        movement.controlLeft = direction < 0;
        movement.controlRight = direction > 0;
        movement.controlDown = fallDown;
        movement.controlUp = false;
        bool dive = (body.velocity.Y * gravity > -.25f || Evading && dodgeJump);
        bool canJump = hasHeadroom;
        const int dodgePressWindow = 19;
        bool startJump = grounded && mustJump && canJump;
        if (startJump && terrainJump)
        {
            terrainJumpHold = leap ? 18 : 13;
            terrainJumpCooldown = 26;
        }
        bool sustainJump = movement.jump > 0 && mustJump && (rise > 11f || terrainJumpHold > 0 || blocked || (Evading && dodgeJump && dodgeTicks >= 8)) && canJump;
        bool extraJump = !grounded && mustJump && canJump && dive && movement.jump == 0 &&
            (seekUp || blocked || (Evading && dodgeTicks <= dodgePressWindow)) && movement.AnyExtraJumpUsable();
        Flying = !grounded && canJump && !extraJump && movement.jump == 0 && seekUp &&
            movement.wingsLogic > 0 && movement.wingTime > 0f && !Collision.SolidCollision(
                body.position - new Vector2(0, gravity * 8f), body.width, body.height);
        bool boots = !grounded && !Flying && !extraJump && movement.jump == 0 && seekUp && canJump &&
            owner.rocketBoots > 0 && movement.wingsLogic <= 0 && movement.rocketTime > 0;

        movement.controlJump = startJump || sustainJump || extraJump;
        if (startJump || extraJump) movement.releaseJump = true;
        // These two vanilla scalars are global for historical reasons. Restore them before
        // another player or mod reads them, including on exceptions from a modded jump hook.
        int oldHeight = Player.jumpHeight;
        float oldSpeed = Player.jumpSpeed;
        try
        {
            Player.jumpHeight = 15;
            Player.jumpSpeed = 5.01f;
            movement.UpdateJumpHeight();
            movement.JumpMovement();
            if (Flying) movement.WingMovement();
            else if (boots)
            {
                movement.velocity.Y = Math.Max(-7.2f, movement.velocity.Y * gravity - .62f) * gravity;
                if (Main.GameUpdateCount % 3 == (ulong)(body.identity % 3)) movement.rocketTime--;
            }
            else
            {
                float maxFall = owner.slowFall ? Math.Min(2.5f, owner.maxFallSpeed) : owner.maxFallSpeed;
                movement.velocity.Y = Math.Min(Math.Max(1f, maxFall), movement.velocity.Y * gravity + Math.Clamp(owner.gravity, .08f, 2f)) * gravity;
            }
            if (!Main.dedServ && movement.jump > 0 && movement.velocity.Y * gravity < 0f) movement.DoubleJumpVisuals();
        }
        finally
        {
            Player.jumpHeight = oldHeight;
            Player.jumpSpeed = oldSpeed;
        }
        body.velocity = movement.velocity;
        if (!followingDrop) ApplyDash(body, owner, delta, rise, speed, grounded, gravity, holdingThreatLine || edge || terrainJumpHold > 0);
        float preCollisionX = body.velocity.X;
        Vector2 collided = OperatorTerrain.Move(body.position, body.velocity, body.width, body.height, gravity,
            fallDown, followStairs: grounded && !startJump, out bool stairContact);
        if (MathF.Abs(collided.Y - body.velocity.Y) > .015f && body.velocity.Y * gravity < 0f)
        {
            movement.StopExtraJumpInProgress();
            movement.jump = 0;
        }
        if (grounded && !fallDown && !startJump && collided.X != 0f && !stairContact
            && !OperatorTerrain.TryWalkingSupport(body.position, body.position + new Vector2(collided.X, 0),
                body.width, body.height, gravity))
            collided.X = 0f;
        if (stairContact)
        {
            // A stair height correction is a step, not airborne Y velocity.
            body.position.Y += collided.Y;
            collided.Y = 0f;
        }
        body.velocity = collided;
        if (Dashing && MathF.Abs(preCollisionX - body.velocity.X) > .06f)
            dashTicks = 0;

        // A jump only counts after it happened. Normal evasive jumps and formation changes
        // do not count as failed attempts to reach the owner.
        bool actualTerrainJump = startJump && (terrainJump || seekUp)
            && !Evading && body.velocity.Y * gravity < -.1f;
        recall.ObserveTraversal(body, owner, grounded, actualTerrainJump,
            !Evading && (blocked || edgeStop || seekUp), gravity);
    }

    private void ApplyDash(Projectile body, Player owner, float delta, float rise, float runSpeed, bool grounded,
        int gravity, bool holdingThreatLine)
    {
        if (dashCooldown > 0) dashCooldown--;
        var available = OperatorDashProfiles.Resolve(owner);
        if (holdingThreatLine || BlockTicks > 0 || available.Id == null)
        {
            dashTicks = 0;
            // Releasing equipment or assuming guard must also shed leftover dash velocity.
            if (MathF.Abs(body.velocity.X) > runSpeed && activeDash.Id != null && dashCooldown > 0)
                body.velocity.X = Math.Clamp(body.velocity.X, -runSpeed, runSpeed);
            return;
        }

        if (Dashing && (activeDash.Id != available.Id || (!Evading && delta * dashDirection < 24f)))
        {
            dashTicks = 0;
            body.velocity.X = Math.Clamp(body.velocity.X, -runSpeed, runSpeed);
        }

        if (!Dashing)
        {
            int sign = Evading ? dodgeSign : Math.Sign(delta);
            bool evasiveDash = Evading && dodgeTicks >= 9 && sign != 0;
            bool catchingUp = MathF.Abs(rise) < 87f && (MathF.Abs(delta) >= 152f ||
                (MathF.Abs(delta) >= 117f && owner.velocity.X * sign >= 5.5f));
            if (dashCooldown != 0 || sign == 0 || (!grounded && !available.Airborne) ||
                (!evasiveDash && !catchingUp) || available.Speed <= runSpeed + .5f ||
                !SafeDashPath(body, sign, available.Speed, gravity))
                return;

            activeDash = available;
            dashDirection = sign;
            // Shorten pursuit bursts so that actors do not overshoot their attack/formation distance.
            int usable = evasiveDash ? available.Duration :
                Math.Max(2, (int)((MathF.Abs(delta) - 26f) / available.Speed));
            dashTicks = Math.Min(available.Duration, usable);
            dashCooldown = Math.Max(available.Cooldown, dashTicks + 12);
            EmitDashDust(body, sign, 3);
        }

        if (!SafeDashPath(body, dashDirection, activeDash.Speed, gravity, braking: true))
        {
            dashTicks = 0;
            body.velocity.X = Math.Clamp(body.velocity.X, -runSpeed, runSpeed);
            return;
        }

        float burst = runSpeed + (activeDash.Speed - runSpeed) * MathHelper.Clamp(dashTicks / 5f, 0f, 1f);
        body.velocity.X = dashDirection * burst;
        if (dashTicks % 4 == 0) EmitDashDust(body, dashDirection, 1);
        dashTicks--;
    }

    private bool SafeDashPath(Projectile body, int sign, float peak, int gravity, bool braking = false)
    {
        if (sign == 0 || body.wet && body.lavaWet) return false;
        int lookahead = braking ? 1 : 4;
        Vector2 at = body.position;
        for (int frame = 1; frame <= lookahead; frame++)
        {
            Vector2 intended = new(sign * peak, Math.Clamp(body.velocity.Y, -7f, 7f));
            Vector2 safe = OperatorTerrain.Move(at, intended, body.width, body.height, gravity,
                throughPlatforms: false, followStairs: MathF.Abs(body.velocity.Y) < .05f, out _);
            if (MathF.Abs(safe.X - intended.X) > .08f) return false;
            at += safe;
            var hitbox = new Rectangle((int)at.X, (int)at.Y, body.width, body.height);
            for (int i = 0; i < threatCount; i++)
            {
                Projectile bullet = bullets[i];
                if (bullet is not { active: true, hostile: true } || bullet.timeLeft < frame) continue;
                // Only project the threat; don't activate arbitrary third-party projectile collision hooks.
                Vector2 predicted = bullet.Center + bullet.velocity * (frame * (bullet.extraUpdates + 1));
                int halfW = (int)MathF.Min(42f, bullet.width * .5f);
                int halfH = (int)MathF.Min(42f, bullet.height * .5f);
                var threat = new Rectangle((int)predicted.X - halfW, (int)predicted.Y - halfH, halfW * 2 + 1, halfH * 2 + 1);
                if (hitbox.Intersects(threat)) return false;
            }
        }
        return true;
    }

    private static void EmitDashDust(Projectile body, int sign, int count)
    {
        if (Main.dedServ) return;
        for (int i = 0; i < count; i++)
        {
            Dust puff = Dust.NewDustPerfect(body.Center + new Vector2(-sign * 9, 7 + 4 * i),
                DustID.Smoke, new Vector2(-sign * (1.4f + .32f * i), -.15f), 110, default, .85f);
            puff.noGravity = true;
        }
    }

    private void UpdateCapability(Projectile body, Player owner, int gravity, bool grounded)
    {
        movement.position = body.position;
        movement.width = body.width;
        movement.height = body.height;
        movement.gravDir = gravity;
        movement.jumpBoost = owner.jumpBoost;
        // The owner already has frog legs/insignia/etc. folded into its runtime boost.
        movement.jumpSpeedBoost = owner.jumpSpeedBoost;
        movement.empressBrooch = false;
        movement.wet = body.wet;
        movement.blockExtraJumps = owner.blockExtraJumps;
        if (movement.wingsLogic != owner.wingsLogic)
            movement.wingTime = Math.Max(0f, owner.wingTime);
        movement.wingsLogic = owner.wingsLogic;
        movement.wings = owner.wings;
        movement.equippedWings = owner.equippedWings;
        movement.wingTimeMax = owner.wingTimeMax;
        movement.rocketTimeMax = owner.rocketTimeMax;
        if (grounded)
        {
            movement.wingTime = owner.wingTimeMax + (owner.rocketBoots > 0 && owner.wingsLogic > 0 ? owner.rocketTimeMax * 6 : 0);
            movement.rocketTime = owner.rocketTimeMax;
        }
        if (owner.empressBrooch && owner.wingsLogic > 0) movement.wingTime = owner.wingTimeMax;
        foreach (ExtraJump extra in ExtraJumpLoader.OrderedJumps)
        {
            ref var state = ref movement.GetJumpState(extra);
            bool had = state.Enabled;
            if (!owner.GetJumpState(extra).Enabled)
            {
                state = default;
                continue;
            }
            state.Enable();
            if (!had) state.Available = grounded || owner.GetJumpState(extra).Available;
        }
        if (grounded) movement.RefreshExtraJumps();
    }

    private void React(Projectile body, bool defender, Vector2 goal, int gravity, float speed, float jumpSpeed)
    {
        float stay = Estimate(body, 0, false, speed, goal, gravity, jumpSpeed);
        if (stay <= 8f) return;
        if (defender)
        {
            if (blockCooldown == 0) { BlockTicks = 19; blockCooldown = 45; }
            return; // A Defender never uses another class's evasive movement, even on cooldown.
        }
        if (dodgeCooldown != 0) return;
        float best = stay;
        int safest = 0;
        bool jump = false;
        for (int side = -1; side <= 1; side += 2)
        for (int option = 0; option < 2; option++)
        {
            bool leap = option == 1;
            if (leap && groundedMemory == 0 && !movement.AnyExtraJumpUsable()) continue;
            float risk = Estimate(body, side, leap, speed, goal, gravity, jumpSpeed);
            if (risk + 2f >= best) continue;
            best = risk;
            safest = side;
            jump = leap;
        }
        if (safest == 0 || best + 4f >= stay) return;
        dodgeSign = safest;
        dodgeJump = jump;
        dodgeTicks = 20 + body.identity % 5;
        dodgeCooldown = 28;
    }

    internal void ResetAfterRecall()
    {
        groundedMemory = dodgeTicks = BlockTicks = terrainJumpHold = terrainJumpCooldown = formationStep = 0;
        recall.Reset();
        dashTicks = gapProbeDelay = dropTravel = dropRetry = 0;
        approachingDrop = false;
        nextRead = 3;
        Flying = false;
        if (movement != null)
        {
            movement.jump = 0;
            movement.wingTime = movement.wingTimeMax;
            movement.RefreshExtraJumps();
        }
    }

    private static float MoveTowards(float current, float target, float amount) =>
        MathF.Abs(target - current) <= amount ? target : current + MathF.Sign(target - current) * amount;

    internal static bool Grounded(Projectile p, int gravity)
    {
        if (p.velocity.Y * gravity < -.05f) return false;
        return OperatorTerrain.TrySupport(p.position, p.width, p.height, gravity, 1.25f, out _);
    }

    private bool CheckGap(Projectile body, Player owner, int direction, int gravity, float speed)
    {
        if (gapProbeDelay == 0 || gapProbeSign != direction || gapProbeGravity != gravity
            || Vector2.DistanceSquared(gapProbeOrigin, body.position) > 8f * 8f)
        {
            gapProbeOrigin = body.position;
            gapProbeGravity = gravity;
            gapProbeSign = direction;
            gapProbeDelay = 10;
            gapProbeResult = CanLandAcross(body, owner, direction, gravity, speed);
        }
        return gapProbeResult;
    }

    private static bool CanLandAcross(Projectile body, Player owner, int direction, int gravity, float speed)
    {
        Vector2 at = body.position;
        float run = Math.Clamp(MathF.Abs(body.velocity.X), 0f, speed);
        float acceleration = Math.Max(.08f, owner.runAcceleration * 1.4f);
        float down = Math.Clamp(owner.gravity, .12f, 1.2f);
        float kick = Math.Clamp((owner.jumpBoost ? 6.51f : 5.01f) + owner.jumpSpeedBoost, 3.6f, 13f);
        float y = -kick;
        bool crossedGap = false;
        for (int frame = 0; frame < 55; frame++)
        {
            run = MoveTowards(run, speed, acceleration);
            Vector2 step = new(direction * run, y * gravity);
            Vector2 permitted = OperatorTerrain.Move(at, step, body.width, body.height, gravity,
                throughPlatforms: false, followStairs: false, out _);
            if (MathF.Abs(step.X - permitted.X) > .14f || y < 0 && MathF.Abs(step.Y - permitted.Y) > .16f)
                return false;
            at += permitted;
            float forward = (at.X - body.position.X) * direction;
            if (forward > 12f && !OperatorTerrain.TrySupport(new Vector2(at.X, body.position.Y),
                body.width, body.height, gravity, 10f, out _)) crossedGap = true;
            if (y >= 0 && MathF.Abs(step.Y - permitted.Y) > .09f)
            {
                float drop = (at.Y - body.position.Y) * gravity;
                return crossedGap && forward >= body.width + 8 && drop <= 36f
                    && OperatorTerrain.Clear(at, body.width, body.height)
                    && OperatorTerrain.TrySupport(at + new Vector2(direction * 8f, 0), body.width, body.height, gravity, 12f, out _);
            }
            if (frame >= 12) y += down;
            if (forward > 300f || (at.Y - body.position.Y) * gravity > 46f) break;
        }
        return false;
    }

    private void ReadHazards(Projectile actor)
    {
        threatCount = 0;
        foreach (var p in Main.ActiveProjectiles)
        {
            if (!p.hostile || p.damage <= 0) continue;
            float d = Vector2.DistanceSquared(actor.Center, p.Center);
            if (d > 500f * 500f) continue;
            Vector2 dir = actor.Center - p.Center;
            if (Vector2.Dot(dir, p.velocity) < -42f && d > 96f * 96f) continue;
            if (threatCount == MaxThreats && d >= distances[MaxThreats-1]) continue;
            int i = Math.Min(threatCount, MaxThreats-1);
            while (i > 0 && distances[i-1] > d)
            {
                bullets[i] = bullets[i-1]; distances[i] = distances[i-1];
                i--;
            }
            bullets[i] = p; distances[i] = d;
            threatCount = Math.Min(threatCount + 1, MaxThreats);
        }
    }

    private float Estimate(Projectile body, int sign, bool attemptJump, float speed, Vector2 goal, int gravity, float jumpSpeed)
    {
        Vector2 at = body.position;
        float yvel = attemptJump ? -jumpSpeed * gravity : body.velocity.Y;
        float risk = 0f;
        for (int frame = 3; frame <= 39; frame += 3)
        {
            Vector2 proposed = new(sign * speed * 3f, yvel * 3f);
            Vector2 safe = OperatorTerrain.Move(at, proposed, body.width, body.height, gravity,
                throughPlatforms: false, followStairs: !attemptJump && MathF.Abs(yvel) < .05f, out _);
            at += safe;
            if (MathF.Abs(safe.Y - proposed.Y) > .015f) yvel = 0f;
            if (!attemptJump || frame > 9)
                yvel = Math.Min(10f, yvel * gravity + 1.15f) * gravity;
            Vector2 center = at + body.Size * .5f;
            Rectangle hit = new((int)at.X - 4, (int)at.Y - 5, body.width + 8, body.height + 10);
            for (int i = 0; i < threatCount; i++)
            {
                var bullet = bullets[i];
                if (!bullet.active || bullet.timeLeft < frame) continue;
                Vector2 pos = bullet.Center + bullet.velocity * (frame * (bullet.extraUpdates + 1));
                float rx = body.width * .5f + Math.Min(49f, bullet.width * .5f) + 9f;
                float ry = body.height * .5f + Math.Min(49f, bullet.height * .5f) + 9f;
                bool impact = bullet.velocity.LengthSquared() < .05f ?
                    ProjectileLoader.Colliding(bullet, bullet.Hitbox, hit).GetValueOrDefault(bullet.Hitbox.Intersects(hit)) :
                    MathF.Abs(center.X - pos.X) <= rx && MathF.Abs(center.Y - pos.Y) <= ry;
                if (impact) risk += (42f - frame) * .24f + 6f;
            }
        }
        if (sign != 0)
        {
            float drift = Vector2.Distance(at + body.Size * .5f, goal) - Vector2.Distance(body.Center, goal);
            risk += (attemptJump ? 3f : 2f) + Math.Max(0f, drift) * .032f;
        }
        return risk;
    }
}
