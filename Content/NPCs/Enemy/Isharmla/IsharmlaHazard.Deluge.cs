using System;
using Microsoft.Xna.Framework;
using Terraria;

namespace ArknightsMod.Content.NPCs.Enemy.Isharmla;

public sealed partial class IsharmlaHazard
{
    // The camera only affects the intersection with the decorative water.
    // Damage uses the entire fixed line, including its submerged section.
    private bool WaterContact(out Vector2 point)
    {
        if (TimedDeluge)
        {
            point = Target;
            return CombatArtInView(point, point, 180);
        }
        float along = (IsharmlaScreen.SeaLipY - Projectile.Center.Y) / Direction.Y;
        point = Projectile.Center + Direction * along;
        return along >= 0 && along <= Length && CombatArtInView(point, point, 180);
    }

    private void DelugeSpray()
    {
        int age = Age - Delay;
        if (Main.dedServ || age < 0 || age >= Duration - (TimedDeluge ? 0 : Isharmla.CovenantTail) ||
            !WaterContact(out Vector2 impact)) return;
        if (age == (TimedDeluge ? 0 : Isharmla.WaterRise)) TidalParticles.Splash(impact, false, .95f);
        if (age % 3 != 0) return;
        float x = Main.rand.NextFloat(-1, 1);
        Vector2 at = impact + Vector2.UnitX * (x * Width * .52f);
        TidalParticles.Emit(TideParticle.Foam, at, new Vector2(x * 6, -Main.rand.NextFloat(3, 10)),
            new Vector2(7, 13), Color.White, 22);
        if (age % 9 == 0)
            TidalParticles.Emit(TideParticle.Mist, at, new Vector2(x * 1.8f, -1.6f),
                new Vector2(48, 30), IsharmlaVisuals.ShotIce, 30);
        if (age % 24 == 0)
            TidalParticles.Emit(TideParticle.Ripple, impact, Vector2.Zero, new Vector2(Width, Width * .22f),
                Color.White, 27, impact: true);
    }

    private void DrawDeluge(float warning)
    {
        Vector2 from = Projectile.Center, end = from + Direction * Length;
        Vector2 mid = (from + end) * .5f;
        float angle = Direction.ToRotation();
        int t = Age - Delay;
        bool visible = WaterContact(out Vector2 point);
        if (t < 0)
        {
            IsharmlaVisuals.DrawField(mid, new Vector2(Length, Width * 1.5f), angle,
                Color.White * (.24f + .38f * warning), "TempestCharge");
            IsharmlaVisuals.DrawReadableRail(from, end, Color.White, .53f + .41f * warning, 2.5f);
            if (TimedDeluge)
            {
                Vector2 side = new Vector2(Direction.Y, -Direction.X) * (Width * .5f);
                for (int sign = -1; sign <= 1; sign += 2)
                    IsharmlaVisuals.Line(from + side * sign, end + side * sign,
                        new Color(109, 219, 255, 0) * (.21f + .43f * warning), 1.7f);
                // A descending crest during the final part of the warning.
                float drop = MathHelper.Clamp(1 + t / 21f, 0, 1);
                if (drop > 0)
                {
                    float run = Length * drop * drop;
                    IsharmlaVisuals.DrawField(from + Direction * (run * .5f),
                        new Vector2(run, Width * 1.4f), angle, Color.White * .48f, "Deluge");
                    CombatLight.Glint(from + Direction * run, angle, 116, IsharmlaVisuals.ShotIce, .9f);
                }
            }
            if (visible)
            {
                IsharmlaVisuals.Ring(point, Width * (.78f - .28f * warning), Color.White * (.6f + .4f * warning), 3);
                IsharmlaVisuals.Orb(point, new Vector2(Width, 19), IsharmlaVisuals.ShotIce * .77f);
            }
            return;
        }
        float rise = TimedDeluge ? 1 : IsharmlaRules.Smooth((t + 1f) / Isharmla.WaterRise);
        float fade = TimedDeluge ? 1 : IsharmlaRules.Smooth((Duration - t) / (float)Isharmla.CovenantTail);
        // Flash outwards; keep the solid core at full size until disarmed.
        float width = Width * MathHelper.Lerp(.09f, 1, rise) * fade;
        IsharmlaVisuals.DrawField(mid, new Vector2(Length, width * 2.6f), angle,
            Color.White * fade, TimedDeluge ? "Deluge" : "PressureDeluge");
        if (!visible) return;
        IsharmlaVisuals.Orb(point, new Vector2(width * 1.12f, 33), Color.White * (.91f * fade));
        if (TimedDeluge)
        {
            float burst = 1 - IsharmlaRules.Smooth(t / 16f);
            CombatLight.Spot(point, width * 2.8f, 106, 0, IsharmlaVisuals.ShotIce, .78f);
            CombatLight.Glint(point, 0, 221, Color.White, burst);
            for (int i = 0; i < 10; i++)
            {
                float u = ((t + i * 7) % 18) / 18f;
                Vector2 dot = point + new Vector2((i % 2 == 0 ? 1 : -1) * (22 + (i * 9 + 47) * u),
                    12 - (i % 3 * 19 + 30) * MathF.Sin(u * MathHelper.Pi));
                CombatLight.Glint(dot, -.8f, 14, Color.White, 1 - u);
            }
        }
        float ring = (t % 32) / 32f;
        IsharmlaVisuals.DrawField(point, new Vector2(2.5f, .4f) * (width * (.5f + ring)), 0,
            IsharmlaVisuals.ShotIce * ((1 - ring) * fade), "Halo");
    }
}
