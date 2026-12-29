using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;

namespace ArknightsMod.Content.NPCs.Enemy.Crazelyseon;

// Keep each volley in world space. Both the telegraph and the entire flight are
// tied to the initial position, never to the current target or the local camera.
internal enum RimPath { Stream = 1, Shear, Petals, Orbit, Weave }

public sealed partial class Crazelyseon
{
    private void RimVolley(Player player)
    {
        if (!Authority || Attack is Move.Arrival or Move.Rebirth or Move.Death or Move.Collapse or Move.EventHorizon)
            return;

        int interval = 66 - Phase * 3;
        int elapsed = Tick - 3;
        if (elapsed < 0 || elapsed % interval != 0) return;
        int remaining = (Attack == Move.Duet ? DuetDuration : CurrentScore.Length) - Tick;
        if (remaining < 52) return;

        int wave = elapsed / interval;
        bool alternate = (wave + Variation) % 2 != 0;
        RimPath path = Attack switch
        {
            Move.Skyfall => RimPath.Stream,
            Move.Convergence => wave % 2 == 0 ? RimPath.Weave : RimPath.Shear,
            Move.Fracture or Move.MirrorPass or Move.Shuttle => alternate ? RimPath.Stream : RimPath.Shear,
            Move.InwardSpiral or Move.Orrery or Move.OrbitPass => RimPath.Orbit,
            Move.Palindrome or Move.Eclipse => alternate ? RimPath.Orbit : RimPath.Weave,
            Move.Blossom or Move.Sundew or Move.Corolla => RimPath.Petals,
            Move.Trellis or Move.Graft or Move.Pollinate => alternate ? RimPath.Petals : RimPath.Shear,
            Move.CrescentDive or Move.Slingshot or Move.Reversal => alternate ? RimPath.Orbit : RimPath.Shear,
            Move.Crosscut or Move.Parallax or Move.RelayPass => alternate ? RimPath.Weave : RimPath.Stream,
            _ => alternate ? RimPath.Orbit : RimPath.Stream
        };
        float side = (wave % 2 == 0 ? Hand : -Hand);
        float tilt = Attack == Move.Skyfall ? 0 : ((Variation + wave) % 3 - 1) * .17f;
        if (path is RimPath.Petals or RimPath.Orbit) tilt += wave * .41f;
        Spawn(HazardKind.Perimeter, player.Center, tilt.ToRotationVector2(),
            Math.Min(RimField.Duration, remaining), (int)path * side);
    }
}

// A single networked projectile carries a volley. Neither projectiles nor
// per-frame lists are allocated for individual darts. Indices are stable.
internal readonly struct RimField
{
    internal const int Warning = 17, Duration = 94, Tail = 9;
    internal const float Inner = 900f;
    private readonly Vector2 center;
    private readonly float tilt, sign;
    private readonly RimPath path;
    private readonly int lanes;
    internal readonly int Count;

    internal RimField(CrazelyseonHazard h)
    {
        center = h.Projectile.Center;
        tilt = h.Projectile.velocity.ToRotation();
        sign = Math.Sign(h.Turn);
        path = (RimPath)(int)Math.Abs(h.Turn);
        lanes = h.Parent.Phase >= 3 ? 5 : 4;
        Count = path switch
        {
            RimPath.Petals => 6 * lanes * 5,
            RimPath.Orbit => 4 * lanes * 7,
            RimPath.Shear => 4 * lanes * 7,
            _ => 2 * lanes * 14
        };
    }

    internal Vector2 Point(int i, float age)
    {
        float t = Math.Max(0f, age - Warning);
        // A folded arc starts slowly and whips out. Late projectiles reach the
        // far edge faster than the leading volley, without re-aiming the lanes.
        float frame = t * (.48f + .0118f * t);
        int lane = i % lanes;
        int row = i / lanes;
        float dir = (lane % 2 == 0 ? sign : -sign);
        if (path is RimPath.Petals or RimPath.Orbit)
        {
            bool petals = path == RimPath.Petals;
            int group = petals ? 6 : 4;
            float angle = tilt + (row % group) * (MathHelper.TwoPi / group)
                + dir * (frame * (.038f - lane * .0015f) - (row / group) * .131f) + lane * .27f;
            float radius = Inner + 56f + lane * 96f;
            radius += petals ? 48f * MathF.Cos(6f * angle - sign * frame * .077f)
                             : 39f * MathF.Sin(2f * angle + lane * .9f);
            return center + angle.ToRotationVector2() * radius;
        }

        bool shear = path == RimPath.Shear;
        int bank = row % (shear ? 4 : 2);
        float edge = bank % 2 == 0 ? 1 : -1;
        float angle0 = tilt + (shear ? (bank < 2 ? .68f : -.68f) : 0);
        Vector2 normal = angle0.ToRotationVector2();
        Vector2 tangent = new(-normal.Y, normal.X);
        float along = frame * (42f + lane * 2.5f) - 1010f
            - (shear ? row / 4 * 151f : row / 2 * 96f) - lane * 68f;
        float offset = Inner + 65f + lane * 98f;
        if (path == RimPath.Stream) offset += 53f * MathF.Sin(along * .0048f + lane * 1.5f + t * .024f);
        if (path == RimPath.Weave) offset += 59f * MathF.Sin(along * .0062f + lane * 1.56f - t * .036f);
        if (shear) offset += 56f * MathF.Cos(along * .0058f + lane + t * .039f);
        return center + normal * (offset * edge) + tangent * (along * edge * dir);
    }

    internal static bool Hits(CrazelyseonHazard h, Rectangle target)
    {
        // Reject the entire protected interior before sampling any trajectories.
        Vector2 relative = target.Center.ToVector2() - h.Projectile.Center;
        float inner = Inner - Math.Max(target.Width, target.Height) - 8f;
        if (relative.LengthSquared() < inner * inner) return false;
        var field = new RimField(h);
        Vector2 min = target.TopLeft(), size = target.Size(), max = target.BottomRight();
        for (int i = 0; i < field.Count; i++)
        {
            Vector2 end = field.Point(i, h.SampleTime);
            if (Vector2.DistanceSquared(end, target.Center.ToVector2()) > 96f * 96f) continue;
            // At launch an entire substep can be inside the target. The line
            // helper alone misses such segments when no edge is crossed.
            if (Vector2.DistanceSquared(end, Vector2.Clamp(end, min, max)) <= 25f) return true;
            Vector2 start = field.Point(i, h.SampleTime - h.StepTime);
            float distance = 0;
            if (Collision.CheckAABBvLineCollision(min, size, start, end, 10f, ref distance)) return true;
        }
        return false;
    }
}

public sealed partial class CrazelyseonVisuals
{
    // Reuse the fight's particle texture and palette. Draw behind the existing
    // warnings in a single deferred batch, so the main attack always reads first.
    private static void DrawRim(SpriteBatch batch, CrazelyseonHazard h)
    {
        var field = new RimField(h);
        float age = h.SampleTime;
        float light = Crazelyseon.Smooth(age / 11f) * Crazelyseon.Smooth((h.Lifetime - age) / 11f);
        float live = Crazelyseon.Smooth((age - RimField.Warning + 6f) / 6f);
        float fade = light * (.32f + .68f * live);
        float guide = GuideStrength(age - RimField.Warning, h.Lifetime - RimField.Warning - RimField.Tail) * light;
        for (int i = 0; i < field.Count; i++)
        {
            // Each rim lane carries many darts. Keep its forecast short
            // and local so it does not obscure the central attack.
            if (guide > .001f)
            {
                float t = Math.Max(age, RimField.Warning);
                Vector2 a = field.Point(i, t);
                if (InView(a, 450))
                    for (int j = 1; j <= 5; j++)
                    {
                        Vector2 b = field.Point(i, t + j * 1.8f);
                        TraceSegment(batch, a, b, Ice, guide * (.38f - .055f * j));
                        a = b;
                    }
            }
            Vector2 point = field.Point(i, age);
            if (!InView(point, 86)) continue;
            float sample = Math.Max(age, RimField.Warning + 1);
            Vector2 step = field.Point(i, sample) - field.Point(i, sample - 1);
            if (step.LengthSquared() > 34 * 34) step = step.SafeNormalize(Vector2.UnitY) * 34f;
            float angle = step.ToRotation();
            Vector2 unit = step.SafeNormalize(Vector2.UnitY);
            Color tint = (i % 3 == 0 ? Ice : i % 3 == 1 ? Lilac : Violet) with { A = 0 };
            DrawBloom(batch, point - unit * 15, new Vector2(75, 15), angle, Ion * (.56f * fade));
            DrawBloom(batch, point - step * 1.1f, new Vector2(88, 10), angle, tint * (.47f * fade));
            DrawBloom(batch, point - step * .42f, new Vector2(45, 6), angle, tint * (.9f * fade));
            DrawBloom(batch, point, new Vector2(26, 18), angle, tint * (.9f * fade));
            DrawBloom(batch, point, new Vector2(20, 12), angle, (Color.White with { A = 0 }) * (1.13f * fade));
        }
    }
}

