using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;

namespace ArknightsMod.Content.NPCs.Enemy.Crazelyseon;

public sealed partial class CrazelyseonHazard
{
    // One old shard step was half an encounter tick. Preserve its acceleration
    // per unit of travel even though each new substep covers less time.
    private static readonly float ShardAcceleration = MathF.Pow(1.014f, .6f);
    private void AdvanceFlight(int run, bool firstSample)
    {
        float dt = StepTime;
        float t = FlightTime;
        // The end of a warning can fall between two substeps.
        if (firstSample && run == 0) { dt += t; t = 0; }
        if (Kind == HazardKind.Shard && run == 0 && firstSample && Projectile.identity % 4 == 0)
            Parent?.Cue(EchoCue.Shard, Projectile.Center);
        if (Kind == HazardKind.Seed && run == 72 && firstSample)
        {
            Vector2 direction = Projectile.velocity.SafeNormalize(Vector2.UnitY);
            if (Main.netMode != NetmodeID.MultiplayerClient)
                for (int j = -1; j <= 1; j++)
                    Emit(Parent, HazardKind.Shard, direction.RotatedBy(j * .58f), 6.1f, 22);
            Projectile.velocity = Vector2.Zero;
        }
        Projectile.position += FlightStep(ref Projectile.velocity, t, dt);
    }

    // Pure integrator. The preview advances a local velocity with the same
    // substeps, including acceleration and the boomerang's turn.
    internal Vector2 FlightStep(ref Vector2 velocity, float t, float dt)
    {
        float sign = (Projectile.identity & 1) == 0 ? 1f : -1f;
        float rotation = 0, pace = .80f + .59f * Crazelyseon.Smooth((t + dt * .5f) / 50f);
        switch (Kind)
        {
            case HazardKind.Shard:
                rotation = sign * .115f * (MathF.Sin((t + dt) * .092f) - MathF.Sin(t * .092f));
                if (velocity.LengthSquared() < 20f * 20f)
                    velocity = velocity.SafeNormalize(Vector2.UnitX)
                        * Math.Min(20f, velocity.Length() * ShardAcceleration);
                pace = .9f + .24f * Crazelyseon.Smooth(t / 52f);
                break;
            case HazardKind.Echo:
                if (t >= EchoTravel) return Vector2.Zero;
                dt = Math.Min(dt, EchoTravel - t);
                // Vary the speed along the telegraph but integrate to exactly its full length.
                pace = .52f + .96f * (t + dt * .5f) / EchoTravel;
                break;
            case HazardKind.Wavelet:
                rotation = .036f * dt * MathF.Cos(t * .115f + Projectile.identity % 3 * .8f);
                break;
            case HazardKind.Boomerang:
                rotation = Turn * (Crazelyseon.Smooth((t + dt - 28f) / 42f) - Crazelyseon.Smooth((t - 28f) / 42f));
                pace = .86f + .32f * Crazelyseon.Smooth(t / 28f) - .54f * MathF.Sin(MathHelper.Pi *
                    Crazelyseon.Smooth((t - 28f) / 42f)) + .34f * Crazelyseon.Smooth((t - 59f) / 26f);
                break;
            case HazardKind.Crescent:
                rotation = Turn * (MathF.Sin((t + dt) * .074f) - MathF.Sin(t * .074f));
                break;
            case HazardKind.Satellite:
                rotation = Turn * .013f * dt * (1f - Crazelyseon.Smooth(t / 47f));
                break;
            case HazardKind.Seed:
                if (t >= 72) return Vector2.Zero;
                dt = Math.Min(dt, 72f - t);
                pace = .68f + .64f * (t + dt * .5f) / 72f;
                rotation = sign * .012f * dt * MathF.Cos(t * .087f);
                break;
        }
        if (rotation != 0) velocity = velocity.RotatedBy(rotation);
        return velocity * (pace * dt);
    }
}

// Two opposite exits, one shared clock per fan. The fan opens away from the
// original lane so that it cannot turn back through the marked dodge corridor.
internal readonly struct BreachFan
{
    internal const int Warning = 20, Duration = 80 + Warning, Waves = 5;
    internal static int Delay(int wave) => Warning + (wave switch { 0 => 0, 1 => 8, 2 => 18, 3 => 29, _ => 42 });
    internal static int Width(int wave) => wave == 0 ? 23 : 15;
    private readonly Vector2 origin;
    private readonly float axis, hand;

    internal BreachFan(CrazelyseonHazard h)
    {
        origin = h.Projectile.Center;
        axis = h.Axis.ToRotation();
        hand = h.Turn;
    }

    internal Vector2 Point(int wave, int ray, float age)
    {
        float f = 2f * ray / (Width(wave) - 1) - 1f;
        float twist = (wave % 2 == 0 ? hand : -hand) * (.37f * MathF.Sin(age * .094f + wave * .83f));
        float angle = f * (1.35f + .16f * MathF.Cos(age * .1f + wave)) + twist * (1f - f * f);
        float length = (age * (3.4f + .41f * age)) * (1.12f - .19f * Math.Abs(f) + .07f * (ray % 2));
        return origin + (axis + angle).ToRotationVector2() * length;
    }

    internal static bool Hits(CrazelyseonHazard h, Rectangle box)
    {
        if (Vector2.Dot(box.Center.ToVector2() - h.Projectile.Center, h.Axis) < -32f) return false;
        BreachFan fan = new(h);
        Vector2 min = box.TopLeft(), max = box.BottomRight();
        for (int wave = 0; wave < Waves; wave++)
        {
            float age = h.SampleTime - Delay(wave);
            if (age < 8 || age > 32) continue;
            for (int i = 0; i < Width(wave); i++)
            {
                Vector2 end = fan.Point(wave, i, age);
                if (Vector2.DistanceSquared(end, box.Center.ToVector2()) > 96f * 96f) continue;
                if (Vector2.DistanceSquared(end, Vector2.Clamp(end, min, max)) <= 25f) return true;
                float distance = 0;
                if (Collision.CheckAABBvLineCollision(box.TopLeft(), box.Size(),
                    fan.Point(wave, i, age - h.StepTime), end, 10f, ref distance)) return true;
            }
        }
        return false;
    }
}

public sealed partial class CrazelyseonVisuals
{
    private static void DrawBreach(SpriteBatch batch, CrazelyseonHazard h)
    {
        BreachFan fan = new(h);
        Vector2 source = h.Projectile.Center;
        float angle = h.Axis.ToRotation();
        Color tint = (h.Turn > 0 ? Ice : Violet) with { A = 0 };
        Color core = Color.White with { A = 0 };
        for (int wave = 0; wave < BreachFan.Waves; wave++)
        {
            float age = h.SampleTime - BreachFan.Delay(wave);
            if (age < -BreachFan.Warning || age >= 38) continue;
            float guide = GuideStrength(age, 38) * Crazelyseon.Smooth((age + BreachFan.Warning) / 6f);
            if (guide > 0 && InView(source, 950))
                for (int i = 0; i < BreachFan.Width(wave); i++)
                {
                    Vector2 start = fan.Point(wave, i, Math.Max(0, age));
                    for (int k = 1; k <= 8; k++)
                    {
                        Vector2 end = fan.Point(wave, i, MathHelper.Lerp(Math.Max(0, age), 32, k / 8f));
                        TraceSegment(batch, start, end, tint, guide * (.14f + .025f * k));
                        start = end;
                    }
                }
            if (age < 0) continue;
            float pulse = 1f - Crazelyseon.Smooth(age / (wave == 0 ? 16 : 9));
            if (pulse > 0)
            {
                DrawBloom(batch, source, new Vector2(172, 198) * pulse, angle, tint * (.94f * pulse));
                DrawBloom(batch, source, new Vector2(39, 260) * pulse, angle, core * (.85f * pulse));
                DrawBloom(batch, source, new Vector2(218, 32) * pulse, angle, core * (.9f * pulse));
            }
            float fade = Crazelyseon.Smooth(age / 5f) * Crazelyseon.Smooth((38f - age) / 7f);
            for (int i = 0; i < BreachFan.Width(wave); i++)
            {
                Vector2 pos = fan.Point(wave, i, age);
                if (!InView(pos, 105)) continue;
                Vector2 step = pos - fan.Point(wave, i, Math.Max(0, age - 1.6f));
                float rot = step.ToRotation();
                Color hue = Color.Lerp(tint, Lilac with { A = 0 }, .14f * wave);
                DrawBloom(batch, pos - step * .6f, new Vector2(22f + step.Length() * 1.82f, 13), rot, hue * (.68f * fade));
                DrawBloom(batch, pos, new Vector2(26, 20), rot, hue * (.96f * fade));
                DrawBloom(batch, pos, new Vector2(20, 13), rot, core * (1.25f * fade));
            }
        }
    }
}

