using System;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.NPCs.Enemy.Crazelyseon;

internal enum HazardKind { Shard, Cage, Knot, Echo, Wavelet, Seed, Mine, Boomerang, Crescent, Satellite, Rift, ConvergenceKnot, FinaleInfall, SkyfallKnot, Seam, MirrorGate, MirrorShade, Spiral, Resonance, Nursery, Thorn, Perimeter, Breach, ShadeContact, BlackSun, FinaleCut, FinaleClock }
public sealed partial class CrazelyseonHazard : ModProjectile
{
    internal const int EchoTravel = 27;
    internal const float EchoWidth = 22f, MineRadius = 66f, KnotRadius = 46f;
    private const int InitialLifetime = 24 * 60;
    internal HazardKind Kind => (HazardKind)(int)Projectile.ai[0];
    private int OwnerSlot => (int)Projectile.ai[1];
    internal float Parameter => Projectile.ai[2];
    // Terraria decrements timeLeft after collision and before drawing.
    // Keep the exact simulated sample for analytical paths through that draw.
    private int ritualSample = -1;
    internal float SampleTime { get; private set; }
    // Free shots run at 36 beats/s (-25%). Arena geometry and the boss
    // share 40 beats/s (-16.7%) so no gate drifts from its contact hitbox.
    private int Units => FreeFlight ? 3 : Crazelyseon.Beats;
    private int Clock => (InitialLifetime - Projectile.timeLeft) * Units;
    private int Scale => (FreeFlight ? 5 : Crazelyseon.Frames) * (Projectile.extraUpdates + 1);
    internal float StepTime => Units / (float)Scale;
    internal float FlightTime => SampleTime - (int)Parameter;
    private bool FreeFlight => Moving && Kind != HazardKind.FinaleInfall;
    private void SetCadence() => Projectile.extraUpdates =
        Kind is HazardKind.Perimeter or HazardKind.Breach ? 2 : FreeFlight ? 1 : 0;

    public override void OnSpawn(Terraria.DataStructures.IEntitySource source) => SetCadence();
    internal int Age => ritualSample >= 0 ? ritualSample : Clock / Scale;
    internal int FlightAge => Age - (int)Parameter;
    internal int BossSerial;
    internal int Epoch;
    internal float Turn;
    internal bool Narrow => Kind == HazardKind.Cage && Parameter > 0;
    internal int Lifetime => Kind switch
    {
        HazardKind.BlackSun => BlackSun.Lifetime,
        HazardKind.FinaleCut => (int)Parameter + FinaleBlade.Hold + 16,
        HazardKind.FinaleClock => (int)Parameter + FinaleBlade.Sweep + 13,
        HazardKind.Perimeter or HazardKind.Breach or HazardKind.ShadeContact => (int)Parameter,
        HazardKind.Nursery => (int)Parameter + 108,
        HazardKind.Thorn => (int)Parameter + 32,
        HazardKind.Seam => (int)Parameter + SeamActive + 18,
        HazardKind.MirrorGate or HazardKind.MirrorShade => (int)Parameter + MirrorTravel + 17,
        HazardKind.Spiral => (int)Parameter + SpiralTravel + 18,
        HazardKind.Resonance => (int)Parameter + ResonanceTravel + 16,
        HazardKind.Cage => (Narrow ? 397 : 335) + Crazelyseon.CageDelay,
        HazardKind.Knot => 309,
        HazardKind.ConvergenceKnot => Crazelyseon.ConvergenceKnotLifetime,
        HazardKind.SkyfallKnot => Crazelyseon.SkyfallKnotLifetime,
        HazardKind.FinaleInfall => (int)Parameter + Crazelyseon.FinaleTravel + Crazelyseon.FinaleTail,
        HazardKind.Echo => (int)Parameter + EchoTravel + 8,
        HazardKind.Seed => (int)Parameter + 87,
        HazardKind.Mine or HazardKind.Rift => (int)Parameter + 38,
        HazardKind.Boomerang or HazardKind.Crescent or HazardKind.Satellite => (int)Parameter + 118,
        _ => (int)Parameter + 168
    };
    internal Crazelyseon Parent => BossSerial != 0 && Main.npc.IndexInRange(OwnerSlot) && Main.npc[OwnerSlot].active &&
        Main.npc[OwnerSlot].ModNPC is Crazelyseon b && b.PermitsHazards && b.Serial == BossSerial && b.Epoch == Epoch ? b : null;
    internal float Radius => Crazelyseon.Radius(SampleTime, Narrow);
    internal float Gate => (Turn < 0 ? -1 : 1) * (-.62f + SampleTime * (Narrow ? .0046f : .0037f));
    internal float GateHalf => Narrow ? .26f : .31f;
    internal bool SafeAngle(float angle) => Math.Abs(MathHelper.WrapAngle(angle - Gate)) < GateHalf ||
        Math.Abs(MathHelper.WrapAngle(angle - Gate - MathHelper.Pi)) < GateHalf;
    internal bool Beat => Age >= 64 + Crazelyseon.CageDelay && Age < Lifetime - 32;
    internal float Fade => Crazelyseon.Smooth(Age / 23f) * Crazelyseon.Smooth((Lifetime - Age) / 29f);
    internal bool Moving => Kind is HazardKind.Shard or HazardKind.Echo or HazardKind.Wavelet or HazardKind.Seed
        or HazardKind.Boomerang or HazardKind.Crescent or HazardKind.Satellite or HazardKind.FinaleInfall;
    internal bool Live => Kind switch
    {
        HazardKind.BlackSun => BlackSun.Live(Age),
        HazardKind.FinaleCut => FlightAge is >= 0 and < FinaleBlade.Hold,
        HazardKind.FinaleClock => FlightAge is >= 0 and < FinaleBlade.Sweep,
        HazardKind.ShadeContact => Parent is { ShadeStrike: true },
        HazardKind.Breach => Turn != 0 && Age >= BreachFan.Warning + 8 && Age < Lifetime - 6,
        HazardKind.Perimeter => Turn != 0 && Age >= RimField.Warning && Age < Lifetime - RimField.Tail,
        HazardKind.Nursery => FlightAge is >= 0 and < 88,
        HazardKind.Thorn => FlightAge is >= 0 and < 14,
        HazardKind.Shard or HazardKind.Wavelet or HazardKind.Boomerang or HazardKind.Crescent or HazardKind.Satellite => FlightAge >= 0 && Age < Lifetime - 16,
        HazardKind.Seed => FlightAge is >= 10 and < 72,
        HazardKind.Mine => FlightAge is >= 0 and < 13,
        HazardKind.Echo => FlightAge is >= 0 and < EchoTravel,
        HazardKind.Seam => FlightAge is >= 0 and < SeamActive,
        HazardKind.MirrorShade => FlightAge is >= 0 and < MirrorTravel,
        HazardKind.Spiral => FlightAge is >= 0 and < SpiralTravel,
        HazardKind.Resonance => FlightAge is >= 0 and < ResonanceTravel,
        HazardKind.Cage => Beat,
        HazardKind.Knot => Age >= 55 && Age < Lifetime - 36,
        HazardKind.ConvergenceKnot => Age >= Crazelyseon.ConvergenceWarning && Age < Lifetime - 21,
        HazardKind.SkyfallKnot => Age >= Crazelyseon.SkyfallWarning && Age < Crazelyseon.SkyfallWarning + Crazelyseon.SkyfallTravel,
        HazardKind.FinaleInfall => FlightAge is >= 0 and < Crazelyseon.FinaleTravel,
        _ => false
    };
    internal Vector2 ConvergenceAxis => Parameter.ToRotationVector2();
    internal float ConvergenceSide => Turn < 0f ? -1f : 1f;
    internal Vector2 ConvergenceRouteStart(Crazelyseon parent) =>
        parent.ConvergenceAnchor + ConvergenceAxis * (ConvergenceSide * Crazelyseon.ConvergenceStartDistance);
    internal Vector2 SkyfallRouteStart(Crazelyseon parent) =>
        parent.ConvergenceAnchor + new Vector2(Parameter, -Crazelyseon.SkyfallHeight);
    internal Vector2 DisplayCenter
    {
        get
        {
            if (Kind != HazardKind.Satellite || FlightAge >= 0) return Projectile.Center;
            Vector2 tangent = Projectile.velocity.SafeNormalize(Vector2.UnitX);
            Vector2 radius = tangent.RotatedBy(-Turn * MathHelper.PiOver2) * 54f;
            return Projectile.Center - radius + radius.RotatedBy(Turn * FlightTime * .035f);
        }
    }
    public override string Texture => "ArknightsMod/Assets/null";
    public override void SetStaticDefaults()
    {
        ProjectileID.Sets.TrailCacheLength[Type] = 14;
        ProjectileID.Sets.TrailingMode[Type] = 0;
    }
    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 18;
        Projectile.hostile = true;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.penetrate = -1;
        Projectile.netImportant = true;
        Projectile.timeLeft = InitialLifetime;
        CooldownSlot = ImmunityCooldownID.Bosses;
    }
    public override void SendExtraAI(BinaryWriter writer)
    {
        writer.Write(BossSerial);
        writer.Write(Epoch);
        writer.Write(Projectile.timeLeft);
        writer.Write(Turn);
    }
    public override void ReceiveExtraAI(BinaryReader reader)
    {
        BossSerial = reader.ReadInt32();
        Epoch = reader.ReadInt32();
        Projectile.timeLeft = reader.ReadInt32();
        ritualSample = -1;
        Turn = reader.ReadSingle();
        SetCadence();
        SampleTime = Clock / (float)Scale;
    }
    // Velocity stays in pixels per encounter tick for prediction, rendering and networking.
    public override bool ShouldUpdatePosition() => false;
    // Bloom damage is continuous and handled by NurseryExposure, so a
    // flower does not also deal a projectile hit or consume boss immunity.
    public override bool? CanDamage() => Kind != HazardKind.Nursery && Live && Parent != null ? null : false;
    public override void ModifyHitPlayer(Player target, ref Player.HurtModifiers modifiers)
    {
        if (Parent is { Attack: Crazelyseon.Move.Death })
        {
            if (Kind != HazardKind.FinaleCut) modifiers.FinalDamage *= 2f;
            return;
        }
        Parent?.ModifyHitPlayer(target, ref modifiers);
    }

    public override void OnHitPlayer(Player target, Player.HurtInfo info)
    {
        // Only a landed dash (including the clones) executes. The clock
        // hands use the same collision routine but are ordinary damage.
        if (Kind == HazardKind.FinaleCut && Parent is { Attack: Crazelyseon.Move.Death } &&
            !Main.dedServ && target.whoAmI == Main.myPlayer && !target.dead && info.Damage > 0)
            target.KillMe(info.DamageSource, info.Damage, info.HitDirection, info.PvP);
    }
    public override bool? CanCutTiles() => false;
    internal const float BloomRadius = 74, ThornWidth = 24;
    internal bool InBloom(Rectangle target) => Vector2.DistanceSquared(Projectile.Center,
        Vector2.Clamp(Projectile.Center, target.TopLeft(), target.BottomRight())) <= BloomRadius * BloomRadius;
    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
    {
        if (!Live || Parent == null) return false;
        if (Kind == HazardKind.ShadeContact)
        {
            Vector2 tip = Parent.ShadeCenter;
            Vector2 start = Parent.ShadeLast;
            Vector2 nearest = Vector2.Clamp(tip, targetHitbox.TopLeft(), targetHitbox.BottomRight());
            if (Vector2.DistanceSquared(tip, nearest) <= MirrorRadius * MirrorRadius) return true;
            if (Vector2.DistanceSquared(tip, start) > 64 * 64) return false;
            float distance = 0;
            return Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(), targetHitbox.Size(),
                start, tip, MirrorRadius * 2, ref distance);
        }
        if (Kind == HazardKind.BlackSun) return BlackSun.Hits(this, targetHitbox);
        if (Kind is HazardKind.FinaleCut or HazardKind.FinaleClock) return FinaleBlade.Hits(this, targetHitbox);
        if (Kind == HazardKind.Perimeter) return RimField.Hits(this, targetHitbox);
        if (Kind == HazardKind.Breach) return BreachFan.Hits(this, targetHitbox);
        if (Kind == HazardKind.Nursery) return InBloom(targetHitbox);
        if (Kind == HazardKind.Thorn)
        {
            float hit = 0;
            return Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(), targetHitbox.Size(),
                Projectile.Center, Projectile.Center + Axis * Turn, ThornWidth, ref hit);
        }
        if (IsRitualHazard) return RitualCollision(targetHitbox);
        if (Moving && Kind != HazardKind.Echo) return null;
        if (Kind == HazardKind.Echo)
        {
            float collision = 0;
            return Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(), targetHitbox.Size(),
                Projectile.Center - Projectile.velocity * .7f, Projectile.Center + Projectile.velocity * .5f, EchoWidth, ref collision);
        }
        Vector2 p = targetHitbox.Center.ToVector2() - Projectile.Center;
        float tolerance = Math.Min(15f, Math.Max(targetHitbox.Width, targetHitbox.Height) * .35f);
        if (Kind == HazardKind.Mine) return p.LengthSquared() <= (MineRadius + tolerance) * (MineRadius + tolerance);
        if (Kind is HazardKind.Knot or HazardKind.ConvergenceKnot or HazardKind.SkyfallKnot) return p.LengthSquared() <= (KnotRadius + tolerance) * (KnotRadius + tolerance);
        if (Kind != HazardKind.Cage) return false;
        return Math.Abs(p.Length() - Radius) <= 12 + tolerance && !SafeAngle(p.ToRotation());
    }
    internal void LaunchNow()
    {
        // Called only by the single-player world clock, before this update's AI.
        Projectile.timeLeft = InitialLifetime - (int)MathF.Ceiling(Parameter / StepTime);
    }

    public override void AI()
    {
        int clock = Clock, scale = Scale;
        ritualSample = clock / scale;
        SampleTime = clock / (float)scale;
        // Test integer crossings, not floating point equality. A repeated
        // age must not split another seed or release a second volley.
        bool firstSample = clock == 0 || ritualSample != (clock - Units) / scale;
        var parent = Parent;
        if (Age >= Lifetime || parent == null)
        {
            if (Main.netMode != NetmodeID.MultiplayerClient || Age >= Lifetime + 8) Projectile.Kill();
            return;
        }
        if (Kind == HazardKind.ShadeContact)
        {
            Projectile.Center = parent.ShadeCenter;
            return;
        }
        if (firstSample && !Main.dedServ) CrazelyseonVisuals.ProjectileImpact(this, parent);
        if (Kind is HazardKind.Perimeter or HazardKind.Breach or HazardKind.BlackSun) return;
        if (Kind is HazardKind.FinaleCut or HazardKind.FinaleClock)
        {
            if (!Main.dedServ && firstSample && FlightAge is 0 or FinaleBlade.Crossing)
                CrazelyseonVisuals.EmitBladeImpact(this);
            return;
        }
        int run = FlightAge;
        if (FreeFlight && run >= 0) AdvanceFlight(run, firstSample);
        switch (Kind)
        {
            case HazardKind.Rift when firstSample && run == 0:
                ReleaseRift(parent);
                break;
            case HazardKind.FinaleInfall:
                // Analytic trajectory: the server and clients use the same immutable,
                // replicated boss center and projectile direction; no homing or mistimed drift.
                float progress = MathHelper.Clamp((FlightTime + StepTime) / Crazelyseon.FinaleTravel, 0f, 1f);
                float travel = .28f * progress + .72f * progress * progress;
                Vector2 outward = -Projectile.velocity.SafeNormalize(Vector2.UnitX);
                Projectile.Center = parent.ConvergenceAnchor + outward * MathHelper.Lerp(
                    Crazelyseon.FinaleOuterRadius, Crazelyseon.FinaleInnerRadius, travel);
                break;
            case HazardKind.SkyfallKnot:
                float drop = MathHelper.Clamp((SampleTime - Crazelyseon.SkyfallWarning) / (float)(Crazelyseon.SkyfallTravel - 1), 0f, 1f);
                Projectile.Center = SkyfallRouteStart(parent) + Vector2.UnitY *
                    (Crazelyseon.SkyfallDistance * (.57f * drop + .43f * drop * drop));
                break;
            case HazardKind.ConvergenceKnot:
                float squeeze = Crazelyseon.Smooth((SampleTime - Crazelyseon.ConvergenceWarning) / (float)Crazelyseon.ConvergenceTravel);
                Projectile.Center = ConvergenceRouteStart(parent) - ConvergenceAxis * (ConvergenceSide *
                    (Crazelyseon.ConvergenceStartDistance - Crazelyseon.ConvergenceStopDistance) * squeeze);
                break;
            case HazardKind.Knot when firstSample && Age is 72 or 148 or 224 && Main.netMode != NetmodeID.MultiplayerClient:
                ReleaseKnot(parent);
                break;
        }
        if (!Main.dedServ && Projectile.numUpdates == 0 && (run != 0 || firstSample || FreeFlight))
        {
            if (IsRitualHazard) CrazelyseonVisuals.EmitRitualMotes(this);
            else CrazelyseonVisuals.EmitMotes(this);
        }
    }

    private void ReleaseKnot(Crazelyseon parent)
    {
        const int count = 18;
        int skip = (Age / 76 * 3 + 1) % (count / 2);
        HazardKind kind = Age == 72 ? HazardKind.Wavelet : Age == 148 ? HazardKind.Satellite : HazardKind.Boomerang;
        for (int i = 0; i < count; i++)
        {
            if ((i + count - skip) % (count / 2) < 3) continue;
            Vector2 outward = (MathHelper.TwoPi * i / count).ToRotationVector2();
            float turn = i % 2 == 0 ? 1f : -1f;
            // Release beyond the dangerous core so the orbiting lights lead the attack at the rim.
            if (kind == HazardKind.Satellite)
                parent.Spawn(kind, Projectile.Center + outward * 192f, outward.RotatedBy(turn * MathHelper.PiOver2) * 9.6f, 34, turn);
            else
                Emit(parent, kind, outward, 9.6f, 28, turn * 1.45f);
        }
    }

    private void ReleaseRift(Crazelyseon parent)
    {
        parent.Cue(EchoCue.Rift, Projectile.Center);
        if (Main.netMode == NetmodeID.MultiplayerClient) return;
        Vector2 direction = Projectile.velocity.SafeNormalize(Vector2.UnitX);
        for (int side = -1; side <= 1; side += 2)
            Emit(parent, HazardKind.Crescent, direction.RotatedBy(side * .27f), Projectile.velocity.Length(), 12, Turn * .30f);
    }

    private void Emit(Crazelyseon parent, HazardKind kind, Vector2 direction, float speed, int warning, float turn = 0f) =>
        parent.Spawn(kind, Projectile.Center + direction * 19f, direction * speed, warning, turn);

    public override bool PreDraw(ref Color lightColor) => false;
}
