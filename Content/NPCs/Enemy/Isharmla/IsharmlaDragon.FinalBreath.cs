using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Utilities;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.NPCs.Enemy.Isharmla;

public sealed partial class IsharmlaDragon
{
    internal const int FinalBreathGatherStart = 64;
    internal const int FinalBreathChargeTicks = 300;
    internal const int FinalBreathStart = FinalBreathGatherStart + FinalBreathChargeTicks;
    internal const int FinalBreathTicks = 300;
    internal const int FinalBreathEnd = FinalBreathStart + FinalBreathTicks;
    internal const int FinalBreathPatternLength = FinalBreathEnd + 56;
    internal bool FinalBreathControlsFacing =>
        Pattern == (int)TideMotion.AtomicBreath && LocalTimer >= FinalBreathGatherStart &&
        LocalTimer < FinalBreathEnd && Dying == 0 && Boss is { Stage: TideStage.LastTide or TideStage.Finale, Transition: 0 };

    internal const float BreathSweepLimit = .32f, BreathNeckLimit = .40f;
    private float breathBodyAngle;
    private bool breathMirror;

    private static readonly Color BreathCyan = new(100, 226, 255);
    private static readonly Color BreathIce = new(228, 249, 255);
    private static readonly Color BreathInk = new(7, 13, 35);

    // Vanilla Calamity's Thanatos stages a vulnerable approach, a mouth-centered
    // charge, and a much slower steering window after release. Here the useful
    // tracking rate is also a function of how close the player is to the muzzle.
    internal static float FinalBreathTurn(float mouthDistance) =>
        MathHelper.Lerp(.00085f, .0044f, IsharmlaRules.Smooth((mouthDistance - 120f) / 1050f));

    internal static float BoundBreathNeck(float requested, float axis, float neck, float sweepLimit)
    {
        // Intersect the launch cone with the neck's reachable arc in a shared frame.
        float neckOffset = MathHelper.WrapAngle(neck - axis);
        float low = Math.Max(-sweepLimit, neckOffset - BreathNeckLimit);
        float high = Math.Min(sweepLimit, neckOffset + BreathNeckLimit);
        float relative = MathHelper.WrapAngle(requested - axis);
        return axis + (low <= high ? Math.Clamp(relative, low, high) : Math.Clamp(neckOffset, -sweepLimit, sweepLimit));
    }
    
    private float BreathNeckTangent(float body)
        => Spine.Initialized ? Spine.Sample(48f).Forward.ToRotation().AngleTowards(body, .24f) : body;

    private void FinalBreathAssault(Isharmla boss, Player player)
    {
        int t = LocalTimer;
        int side = Aim.X < 1350 ? 1 : Aim.X > Main.maxTilesX * 16 - 1350 ? -1 : AttackSide;
        Vector2 station = IsharmlaRules.BoundedAim(Aim + new Vector2(side * 700, -190));
        ContactActive = false;
        NPC.damage = 0;
        if (t == 1) IsharmlaPresentation.PrepareBreathAudio();
        if (t < FinalBreathGatherStart)
        {
            Navigate(station, MathHelper.Lerp(29f, 17f, t / (float)FinalBreathGatherStart), .043f);
            return;
        }

        if (t < FinalBreathStart)
        {
            float progress = FinalBreathChargeProgress(t);
            if (t == FinalBreathGatherStart)
            {
                breathBodyAngle = NPC.velocity.SafeNormalize(Direction).ToRotation();
                if (Authority) NPC.netUpdate = true;
            }
            // The finale fan and beam share a fixed muzzle and warning axis.
            if (boss.Stage == TideStage.Finale && t >= FinalBreathStart - (FanBurstFire - FanBurstLock))
            {
                NPC.velocity = Vector2.Zero;
                Charge = IsharmlaRules.Smooth(progress);
                Jaw = MathHelper.Lerp(Jaw, Charge * .34f, .13f);
                if (!Main.dedServ) EmitBreathGather(t, progress);
                return;
            }
            Vector2 to = player.Center - NPC.Center;
            if (to.LengthSquared() > 144)
            {
                float desired = FanAimAngle(NPC.Center, player.Center, FacingAngle, MirrorHead);
                Vector2 bankGoal = OceanHeading(desired.ToRotationVector2());
                float steer = MathHelper.Lerp(.022f, .005f, IsharmlaRules.Smooth((progress - .62f) / .37f));
                breathBodyAngle = breathBodyAngle.AngleTowards(bankGoal.ToRotation(), steer);
                float neck = BreathNeckTangent(breathBodyAngle);
                float next = FacingAngle.AngleTowards(desired, steer * 1.1f);
                Direction = BoundBreathNeck(next, breathBodyAngle, neck, .40f).ToRotationVector2();
            }
            // Carry the existing spine round the bank rather than hovering backwards.
            float coast = MathHelper.Lerp(2.6f, NPC.velocity.Length(), .88f);
            NPC.velocity = breathBodyAngle.ToRotationVector2() * coast;
            Charge = IsharmlaRules.Smooth(progress);
            Jaw = MathHelper.Lerp(Jaw, Charge * .34f, .13f);
            if (t == FinalBreathGatherStart || t == FinalBreathGatherStart + 201) IsharmlaPresentation.Cue(5, Muzzle);
            if (!Main.dedServ) EmitBreathGather(t, progress);
            return;
        }

        if (t < FinalBreathEnd)
        {
            if (t == FinalBreathStart)
            {
                SweepDirection = Direction;
                breathMirror = MirrorHead;
                if (Authority)
                {
                    Projectile.NewProjectile(NPC.GetSource_FromAI(), Muzzle, Vector2.Zero,
                        ModContent.ProjectileType<IsharmlaFinalBreathRay>(), TideDamage.FinalBreath, 0, Main.myPlayer, NPC.whoAmI, Serial);
                    NPC.netUpdate = true;
                }
                IsharmlaPresentation.Impact(Muzzle, 2.7f);
                IsharmlaPresentation.Cue(3, Muzzle);
            }

            Vector2 to = player.Center - Muzzle;
            if (t > FinalBreathStart && to.LengthSquared() > 144 && SweepDirection.LengthSquared() > .5f)
            {
                float launch = SweepDirection.ToRotation();
                float offset = MathHelper.WrapAngle(to.ToRotation() - launch);
                // A player crossing behind the body doesn't pull the beam around the back.
                float desired = MathF.Abs(offset) > 1.70f ? FacingAngle : to.ToRotation();
                float next = FacingAngle.AngleTowards(desired, FinalBreathTurn(to.Length()));
                Direction = BoundBreathNeck(next, launch, BreathNeckTangent(breathBodyAngle), BreathSweepLimit).ToRotationVector2();
            }

            // Recoil used to send the head backwards and record a reversed body route.
            // Keep a very slow forward drift along the braced body, not against the beam.
            float speed = MathHelper.Lerp(1.10f, NPC.velocity.Length(), .89f);
            NPC.velocity = breathBodyAngle.ToRotationVector2() * speed;
            Charge = .68f + MathF.Sin((t - FinalBreathStart) * .16f) * .12f;
            Jaw = MathHelper.Lerp(Jaw, .54f, .18f);
            return;
        }

        Jaw = MathHelper.Lerp(Jaw, .02f, .12f);
        if (t < FinalBreathEnd + 17) NPC.velocity *= .86f;
        else Navigate(station + new Vector2(-side * 395, -450), 19, .025f);
    }

    internal float FinalBreathSegmentCharge(int order)
    {
        if (!FinalBreathControlsFacing) return 0;
        int t = LocalTimer;
        float chargeUp = IsharmlaRules.Smooth((t - FinalBreathGatherStart) / 48f);
        float travel = (t - FinalBreathGatherStart + order * 4f) * .138f;
        float pulse = MathF.Pow(.5f + .5f * MathF.Cos(travel), 3.1f);
        return chargeUp * pulse * (t < FinalBreathStart ? .74f : .4f);
    }

    // The reference ACT charge is 450 ticks; its early 36/56/76-frame intake
    // beats map to 24/37/51 here. Keep the sea-dragon's own colors and materials.
    private static Color BreathChargeTint(float progress) => Color.Lerp(new Color(74, 179, 255),
        new Color(158, 172, 255), IsharmlaRules.Smooth((progress - .52f) / .48f));
    internal static float FinalBreathChargeProgress(float tick) =>
        MathHelper.Clamp((tick - FinalBreathGatherStart) / FinalBreathChargeTicks, 0f, 1f);

    private void EmitBreathGather(int t, float progress)
    {
        int age = t - FinalBreathGatherStart;
        Vector2 origin = Muzzle + Direction * (5 + progress * 9);
        Color color = BreathChargeTint(progress);
        // Distinct, increasingly compact packets collapse toward the mouth.
        int burst = age switch { 24 => 38, 37 => 28, 51 => 20, 201 => 24, 272 => 18, _ => 0 };
        if (burst > 0)
        {
            float radius = age switch { 24 => 148, 37 => 108, 51 => 78, 201 => 111, _ => 89 };
            for (int i = 0; i < burst; i++)
            {
                Vector2 offset = Main.rand.NextVector2Unit() * radius * Main.rand.NextFloat(.66f, 1.19f);
                offset.Y *= .73f;
                Vector2 inward = -offset * .031f;
                TidalParticles.Emit(i % 4 == 0 ? TideParticle.Prism : TideParticle.Lumen,
                    origin + offset, inward, new Vector2(2.5f, 4.5f) * Main.rand.NextFloat(.7f, 1.25f),
                    i % 7 == 0 ? BreathIce : color, Main.rand.Next(18, 29), inward.ToRotation(), impact: true);
            }
        }
        if (age < 60) return;

        int count = 1 + (int)(progress * 4.2f);
        for (int i = 0; i < count; i++)
        {
            float radius = MathHelper.Lerp(172f, 98f, progress) * Main.rand.NextFloat(.44f, 1.14f);
            Vector2 offset = Main.rand.NextVector2Unit() * radius;
            offset.Y *= .67f;
            Vector2 inward = -offset * Main.rand.NextFloat(.018f, .027f);
            Vector2 position = origin + offset;
            TidalParticles.Emit(i % 3 == 0 ? TideParticle.Prism : TideParticle.Lumen, position, inward,
                new Vector2(3.5f, 6f) * Main.rand.NextFloat(.62f, 1.27f), i % 4 == 0 ? BreathIce : color,
                Main.rand.Next(17, 28), inward.ToRotation());
            if (i == 0 && age % 3 == 0 && !IsharmlaVisuals.ClockOverride.HasValue)
            {
                Dust mote = Dust.NewDustPerfect(position, DustID.RainbowMk2, inward * 1.6f, 0, color,
                    Main.rand.NextFloat(.66f, 1.12f));
                mote.noGravity = true;
                mote.noLight = true;
            }
        }
        if (age % 7 == 0 && age > 110)
        {
            Vector2 side = Direction.RotatedBy(MathHelper.PiOver2);
            Vector2 steam = origin + side * Main.rand.NextFloat(-27, 27);
            TidalParticles.Emit(TideParticle.Mist, steam, -Direction * .5f - Vector2.UnitY * .53f,
                new Vector2(13 + 16 * progress, 11), color * .52f, 31, Direction.ToRotation());
        }
        Lighting.AddLight(origin, color.ToVector3() * (.12f + .91f * progress));
    }

    internal void DrawFinalBreathCharge()
    {
        if (!FinalBreathControlsFacing || LocalTimer >= FinalBreathStart) return;
        DrawFinalBreathChargeAt(Muzzle, Direction, LocalTimer, FinalBreathChargeProgress(LocalTimer));
        int lockStart = FinalBreathStart - (FanBurstFire - FanBurstLock);
        if (Boss is not { Stage: TideStage.Finale } || LocalTimer < lockStart) return;
        float opacity = .68f * IsharmlaRules.Smooth((LocalTimer - lockStart) / 14f);
        for (int side = -1; side <= 1; side += 2)
        {
            Vector2 edge = Direction.RotatedBy(side * .8f);
            IsharmlaVisuals.DrawReadableRail(Muzzle + edge * 64, Muzzle + edge * 820,
                BreathCyan, opacity, 2.5f);
        }
    }

    internal static void DrawFinalBreathChargeAt(Vector2 mouth, Vector2 facing, float t, float progress)
    {
        Vector2 axis = facing.SafeNormalize(Vector2.UnitX);
        Vector2 center = mouth + axis * (5 + progress * 9);
        float angle = axis.ToRotation();
        if (progress <= .005f) return;

        // Finish with the same unambiguous trajectory marker rather than a widening danger zone.
        float warning = IsharmlaRules.Smooth((progress - .71f) / .24f);
        if (warning > 0)
        {
            Vector2 end = mouth + axis * IsharmlaFinalBreathRay.Reach;
            Vector2 edge = new Vector2(-axis.Y, axis.X) * (IsharmlaFinalBreathRay.HitWidth * .5f);
            IsharmlaVisuals.DrawReadableRail(mouth, end, BreathCyan, .38f + warning * .50f, 1.8f + warning * 1.9f);
            // Mark the real collision corridor, not the wider, decorative halo.
            IsharmlaVisuals.DrawReadableRail(mouth + edge, end + edge, BreathCyan, warning * .48f, 1.5f);
            IsharmlaVisuals.DrawReadableRail(mouth - edge, end - edge, BreathCyan, warning * .48f, 1.5f);
        }

        float opening = IsharmlaRules.Smooth(progress / .34f);
        float final = IsharmlaRules.Smooth((progress - .56f) / .44f);
        float pulse = .93f + .07f * MathF.Sin(t * (.21f + progress * .065f));
        Color tint = BreathChargeTint(progress);
        // Three filled optical levels: dark contrast against water, tinted bloom and a tight pearlescent core.
        IsharmlaVisuals.Orb(center, new Vector2(154, 110) * opening, BreathInk * (.64f * opening));
        IsharmlaVisuals.Orb(center, new Vector2(118, 89) * (opening + .27f * final), tint * (.80f * opening * pulse));
        IsharmlaVisuals.Orb(center, new Vector2(67, 49) * (.35f * opening + .85f * final),
            BreathIce * ((.54f * opening + .41f * final) * pulse));

        // Curved, converging luminous grains; randomized phase and depth are stable frame-to-frame.
        // There is no ring sprite, polygon outline, or sequence of straight line segments here.
        var batch = Main.spriteBatch;
        Texture2D glow = IsharmlaVisuals.Glow;
        float visibility = IsharmlaRules.Smooth(progress * 4);
        for (int i = 0; i < 42; i++)
        {
            float u = (t * (.012f + i % 5 * .00185f) + i * .3183f) % 1f;
            float outer = (185f + i % 9 * 11f) * (1f - .32f * final);
            float radius = MathHelper.Lerp(outer, 9f, MathF.Pow(u, 1.6f));
            float a = i * 2.39996f + (i % 3 == 0 ? -.78f : .75f) * u;
            Vector2 radial = new(MathF.Cos(a) * radius, MathF.Sin(a) * radius * (.52f + i % 4 * .087f));
            float life = IsharmlaRules.Smooth(u * 7f) * IsharmlaRules.Smooth((1f - u) * 12f);
            Vector2 at = center + radial.RotatedBy(angle) - Main.screenPosition;
            Color color = Color.Lerp(tint, BreathIce, u * u) * (life * visibility);
            float stretch = (10 + 8 * u + i % 4 * 3) * (.95f + final * .4f);
            batch.Draw(glow, at, null, color, radial.ToRotation() + angle, glow.Size() * .5f,
                new Vector2(stretch, 4f + i % 4) / glow.Width, SpriteEffects.None, 0);
            if (i % 4 == 0)
                batch.Draw(glow, at, null, BreathIce * (life * visibility * .82f), angle, glow.Size() * .5f,
                    new Vector2(7f) / glow.Width, SpriteEffects.None, 0);
        }
    }
}

public sealed class IsharmlaFinalBreathRay : ModProjectile
{
    internal const float Reach = 2740f;
    // Increase the visible discharge, with the advertised collision corridor.
    internal const float VisualMultiplier = 4.65f;
    internal const float HitWidth = 116f;
    public override string Texture => "ArknightsMod/Assets/null";
    private SlotId roarSlot;
    private bool audioAttempted;
    internal bool HasFired { get; private set; }

    private IsharmlaDragon Dragon
    {
        get
        {
            int slot = (int)Projectile.ai[0];
            if ((uint)slot >= Main.maxNPCs || !Main.npc[slot].active) return null;
            return Main.npc[slot].ModNPC is IsharmlaDragon dragon && dragon.Serial == (int)Projectile.ai[1] &&
                dragon.Pattern == (int)TideMotion.AtomicBreath &&
                dragon.Boss is { Stage: TideStage.LastTide or TideStage.Finale, Transition: 0 } && dragon.Dying == 0 ? dragon : null;
        }
    }

    private static bool IsFiring(IsharmlaDragon dragon) =>
        dragon.LocalTimer >= IsharmlaDragon.FinalBreathStart && dragon.LocalTimer < IsharmlaDragon.FinalBreathEnd;

    public override void SetStaticDefaults() => ProjectileID.Sets.DrawScreenCheckFluff[Type] = (int)Reach + 96;

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 40;
        Projectile.hostile = true;
        Projectile.penetrate = -1;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.hide = false;
        Projectile.timeLeft = IsharmlaDragon.FinalBreathTicks + 18; // network/AI order margin; the dragon clock owns expiration
        CooldownSlot = ImmunityCooldownID.Bosses;
    }

    public override bool ShouldUpdatePosition() => false;
    public override void OnHitPlayer(Player target, Player.HurtInfo info)
        => IsharmlaFinale.OnBreathHit(Dragon?.Boss, target, info);

    public override bool? CanDamage() => Dragon is { } dragon && IsFiring(dragon) ? null : false;

    public override void AI()
    {
        var dragon = Dragon;
        if (dragon == null || dragon.LocalTimer >= IsharmlaDragon.FinalBreathEnd)
        {
            if (Main.netMode != NetmodeID.MultiplayerClient) Projectile.Kill();
            return;
        }
        if (!IsFiring(dragon)) return;
        HasFired = true;

        Projectile.Center = dragon.Muzzle;
        Vector2 axis = dragon.Direction.SafeNormalize(Vector2.UnitX);
        Projectile.rotation = axis.ToRotation();
        int age = dragon.LocalTimer - IsharmlaDragon.FinalBreathStart;
        if (Main.dedServ) return;

        if (!audioAttempted && !IsharmlaVisuals.ClockOverride.HasValue)
        {
            audioAttempted = true;
            var style = new SoundStyle("ArknightsMod/Sounds/Isharmla/Torrent")
            { IsLooped = true, Volume = .68f, MaxInstances = 1 };
            roarSlot = SoundEngine.PlaySound(style, Projectile.Center,
                sound => Projectile.active && Dragon is { } d && IsFiring(d));
        }
        if (audioAttempted && SoundEngine.TryGetActiveSound(roarSlot, out var roar))
        {
            roar.Position = Projectile.Center;
            roar.Volume = .68f * MathHelper.Lerp(.28f, 1f, Math.Min(1f, (IsharmlaDragon.FinalBreathTicks - age) / 20f));
        }

        IsharmlaFinalBreathTem00Visuals.Emit(Projectile.Center, dragon.NPC.Center, axis, Reach, Projectile.identity, age);
    }

    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
    {
        if (Dragon is not { } dragon || !IsFiring(dragon)) return false;
        float point = 0;
        Vector2 start = dragon.Muzzle;
        Vector2 end = start + dragon.Direction.SafeNormalize(Vector2.UnitX) * Reach;
        return Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(), targetHitbox.Size(), start, end, HitWidth, ref point);
    }

    public override bool PreDraw(ref Color lightColor)
    {
        if (Dragon is { } dragon && IsFiring(dragon))
            DrawFinalBreathBeam(dragon.Muzzle, dragon.Direction, dragon.LocalTimer - IsharmlaDragon.FinalBreathStart);
        return false;
    }

    internal static void DrawFinalBreathBeam(Vector2 mouth, Vector2 facing, int age)
    {
        if (age < 0 || age >= IsharmlaDragon.FinalBreathTicks) return;
        Vector2 axis = facing.SafeNormalize(Vector2.UnitX);
        if (IsharmlaFinalBreathTem00Visuals.DrawArtemis(mouth, axis, Reach, age))
            return;

        // Optional shader is absent in standalone play. Keep a continuous
        // luminous body and readable core using shipped Arknights art.
        IsharmlaVisuals.LuminousBeam(mouth, axis, Reach, 180f * VisualMultiplier, .62f);
        IsharmlaVisuals.LuminousBeam(mouth, axis, Reach, HitWidth * VisualMultiplier, .92f);
    }

    public override void OnKill(int timeLeft)
    {
        if (!Main.dedServ && audioAttempted && SoundEngine.TryGetActiveSound(roarSlot, out var roar)) roar.Stop();
    }
}

public sealed class IsharmlaFinalBreathCamera : ModPlayer
{
    private const int ReturnTicks = 24;
    private Vector2 focusOffset, returnOffset;
    private ulong returnStart;
    private bool tracking;

    public override void ModifyScreenPosition()
    {
        if (Main.dedServ || Player.whoAmI != Main.myPlayer) return;
        if (!Player.active || Player.dead || Main.gameMenu)
        {
            tracking = false;
            focusOffset = returnOffset = Vector2.Zero;
            return;
        }

        var head = IsharmlaWorld.ActiveBoss()?.Dragon;
        bool fan = head is { FanCameraActive: true };
        if (fan || head is { FinalBreathControlsFacing: true })
        {
            tracking = true;
            Vector2 toFocus = (fan ? head.NPC.Center : head.Muzzle) - Player.Center;
            float distance = toFocus.Length();
            float nearby = 1f - IsharmlaRules.Smooth((distance - 1250f) / 450f);
            int onset = fan ? IsharmlaDragon.FanBurstAim : IsharmlaDragon.FinalBreathGatherStart;
            float ease = IsharmlaRules.Smooth((head.LocalTimer - onset) / 43f);
            Vector2 max = new(Math.Min(385f, Main.screenWidth * .23f), Math.Min(258f, Main.screenHeight * .20f));
            Vector2 wish = Vector2.Clamp(toFocus * .66f, -max, max) * (nearby * ease);
            float alpha = wish.LengthSquared() > focusOffset.LengthSquared() ? .067f : .125f;
            focusOffset = Vector2.Lerp(focusOffset, wish, alpha);
        }
        else
        {
            // Ease out the last actual pan relative to the player's live camera.
            // Use game time so repeated camera hooks cannot accelerate the return.
            if (tracking)
            {
                tracking = false;
                returnOffset = focusOffset;
                returnStart = Main.GameUpdateCount;
            }
            if (returnOffset == Vector2.Zero) return;
            float t = (Main.GameUpdateCount - returnStart) / (float)ReturnTicks;
            focusOffset = returnOffset * (1f - IsharmlaRules.Smooth(t));
            if (t >= 1f) returnOffset = Vector2.Zero;
        }

        if (focusOffset.LengthSquared() < .01f) { focusOffset = Vector2.Zero; return; }
        // The player stays in view during charge, discharge and recovery.
        Vector2 worldMax = new(Math.Max(0f, Main.maxTilesX * 16f - Main.screenWidth),
            Math.Max(0f, Main.maxTilesY * 16f - Main.screenHeight));
        Main.screenPosition = Vector2.Clamp(Main.screenPosition + focusOffset, Vector2.Zero, worldMax);
    }
}
