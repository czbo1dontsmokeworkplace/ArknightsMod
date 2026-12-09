using System;
using Microsoft.Xna.Framework;
using Terraria;

namespace ArknightsMod.Content.NPCs.Enemy.Isharmla;

// A cosmetic motion sampler. Never draw across a portal, network correction or mount snap.
internal struct IsharmlaNativeWake
{
    private Vector2 previous, heading;
    private bool ready;

    internal void Follow(Vector2 point, Vector2 velocity, int seed, float radius, bool dragon, float opacity = 1)
    {
        Vector2 displacement = ready ? point - previous : Vector2.Zero;
        bool continuous = ready && displacement.LengthSquared() < 112f * 112f;
        previous = point;
        ready = true;
        if (!continuous || opacity < .60f)
        {
            heading = Vector2.Zero;
            return;
        }

        // Riding and body links move their center directly. Free flight can use its current
        // velocity so the plume peels away on the same frame a turn begins.
        Vector2 motion = velocity.LengthSquared() > 1 ? velocity : displacement;
        if (motion.LengthSquared() < 1.44f) { heading = Vector2.Zero; return; }
        Vector2 axis = motion.SafeNormalize(Vector2.UnitX);
        float cross = heading.X * axis.Y - heading.Y * axis.X;
        bool turning = heading != Vector2.Zero && (Math.Abs(cross) > (dragon ? .020f : .04f) || Vector2.Dot(axis, heading) < .98f);
        heading = axis;

        uint beat = (uint)Main.GameUpdateCount + (uint)(seed * 7);
        if (beat % (turning ? 2u : 4u) != 0) return;
        Vector2 normal = new(-axis.Y, axis.X);
        float side = turning && Math.Abs(cross) > .001f ? -Math.Sign(cross) : (beat / 4 % 2 == 0 ? 1 : -1);
        Vector2 origin = point - axis * (radius * .50f) + normal * (radius * .64f * side);
        IsharmlaWaterDebris.NativeTrail(origin, motion, beat % (turning ? 4u : 8u) == 0, true, turning ? 1.17f : .97f, opacity);
        if (turning && dragon && beat % 4 == 0)
            IsharmlaWaterDebris.NativeTrail(point - axis * radius * .65f - normal * (radius * .30f * side),
                motion, false, true, .83f, opacity);
    }

    internal static void Shot(Vector2 center, Vector2 motion, int phase, int seed, bool dense = false)
    {
        if (phase < 0 || motion.LengthSquared() < .32f || motion.LengthSquared() > 100f * 100f) return;
        int beat = phase + (seed & 1023) * 7;
        int cadence = dense ? 9 : 5;
        if (beat % cadence != 0) return;
        Vector2 tail = center - motion.SafeNormalize(Vector2.UnitX) * (dense ? 5f : 9f);
        IsharmlaWaterDebris.NativeTrail(tail, motion, beat % (cadence * 2) == 0, false, dense ? .69f : .86f, dense ? .72f : .94f);
    }
}
