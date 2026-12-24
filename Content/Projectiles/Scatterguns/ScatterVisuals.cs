using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace ArknightsMod.Content.Projectiles.Scatterguns;

internal static class ScatterVisuals
{
    internal static Color ColorFor(int tier) => tier switch
    { 0 => new Color(255, 186, 83), 1 => new Color(220, 74, 36), _ => new Color(62, 217, 255) };
    // Draw behind the nail's tail only. Vanilla owns the sprite, embedding, fuse and blast.
    internal static void PineconeTrail(Projectile nail, Vector2 origin)
    {
        if (Main.dedServ || nail.type != ProjectileID.NailFriendly || nail.ai[0] != 0f ||
            nail.velocity.LengthSquared() < 1f) return;

        const float clearance = 12f;
        float length = MathHelper.Min(64f, Vector2.Distance(nail.Center, origin) - clearance);
        if (length <= 0f) return;
        Vector2 axis = nail.velocity.SafeNormalize(Vector2.UnitX);
        Vector2 side = new(-axis.Y, axis.X);
        Vector2 head = nail.Center - axis * clearance;
        Vector2 tail = head - axis * length;
        float power = MathHelper.Clamp(length / 28f, 0f, 1f);
        float flicker = .85f + .15f * System.MathF.Sin((float)(Main.GameUpdateCount % 60) * 1.0472f + nail.identity);

        OperatorStroke.Prism(tail, head, new Color(167, 89, 84), 3.3f, power * .78f);
        OperatorStroke.Prism(Vector2.Lerp(tail, head, .39f), head, new Color(255, 185, 116), 1.8f, power * .86f);
        Vector2 flame = head - axis * (length * .35f * flicker);
        OperatorStroke.Line(flame, head, new Color(255, 88, 20), 8f * flicker, power * .34f);
        OperatorStroke.Line(Vector2.Lerp(flame, head, .38f), head, new Color(255, 207, 116), 3f, power);
        for (int sign = -1; sign <= 1; sign += 2)
        {
            Vector2 drift = side * (sign * power);
            Vector2 start = Vector2.Lerp(tail, head, sign < 0 ? .12f : .35f);
            OperatorStroke.Line(start + drift * 7f, head + drift * 2f, Color.White, 1f, power * .48f);
        }
    }

    internal const float ExecutorSmokeScale = .4f;
    internal static void ExecutorMuzzle(Vector2 center, Vector2 direction)
    {
        if (Main.dedServ) return;
        // BrassBeastHeavySmoke's +/-45 degree Torch/Smoke plume, reduced to 40% linear scale.
        // Emit once per shot, without copying its huge damaging projectile or per-update emissions.
        for (int i = 0; i < 24; i++)
        {
            Vector2 velocity = direction.RotatedByRandom(MathHelper.PiOver4)
                * Main.rand.NextFloat(10f, 40f) * ExecutorSmokeScale;
            int type = Main.rand.NextBool(3) ? DustID.Torch : DustID.Smoke;
            Dust dust = Dust.NewDustPerfect(center, type, velocity, 100, default,
                Main.rand.NextFloat(3.5f, 6f) * Main.rand.NextFloat(.8f, 1.35f) * ExecutorSmokeScale);
            dust.noGravity = true;
        }
    }
    internal static void ExecutorFlight(Projectile projectile)
    {
        if (Main.dedServ) return;
        Vector2 direction = projectile.velocity.SafeNormalize(Vector2.UnitX);
        for (int i = 0; i < 3; i++)
        {
            int kind = Main.rand.Next(3);
            int type = kind == 0 ? DustID.Smoke : kind == 1 ? DustID.Torch : DustID.TintableDustLighted;
            Vector2 velocity = (-direction).RotatedByRandom(.9f) * Main.rand.NextFloat(.4f, 2.8f)
                + Main.rand.NextVector2Circular(1.6f, 1.6f);
            Dust dust = Dust.NewDustPerfect(projectile.Center + Main.rand.NextVector2Circular(4, 4),
                type, velocity, 120, kind == 2 ? new Color(247, 121, 54) : default, Main.rand.NextFloat(.45f, .9f));
            dust.noGravity = true;
        }
    }
    internal static void WaterBubbles(Projectile projectile, int count = 1)
    {
        if (Main.dedServ || (count == 1 && !Main.rand.NextBool(3))) return;
        for (int i = 0; i < count; i++)
        {
            Gore bubble = Gore.NewGorePerfect(projectile.GetSource_FromThis(),
                projectile.Center + Main.rand.NextVector2Circular(4, 4),
                projectile.velocity * .15f + Main.rand.NextVector2Circular(1, 1), Main.rand.NextBool(3) ? 412 : 411);
            bubble.timeLeft = Main.rand.Next(6, 13); bubble.scale = Main.rand.NextFloat(.35f, .55f);
        }
    }
    internal static void Spray(Vector2 center, Vector2 direction, int tier, int count, float force)
    {
        if (Main.dedServ) return;
        for (int i = 0; i < count; i++)
        {
            Vector2 velocity = direction.RotatedByRandom(.7f) * Main.rand.NextFloat(1, force);
            Dust d = Dust.NewDustPerfect(center, tier == 2 ? DustID.Water : DustID.TintableDustLighted,
                velocity, tier == 2 ? 80 : 0, ColorFor(tier), Main.rand.NextFloat(.8f, 1.7f));
            d.noGravity = tier != 2;
        }
    }
}
