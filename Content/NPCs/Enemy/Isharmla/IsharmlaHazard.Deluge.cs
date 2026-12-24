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
        float along = (IsharmlaScreen.SeaLipY - Projectile.Center.Y) / Direction.Y;
        point = Projectile.Center + Direction * along;
        return along >= 0 && along <= Length && CombatArtInView(point, point, 180);
    }

    private void DelugeSpray()
    {
        int age = Age - Delay;
        if (Main.dedServ || age < 0 || age >= Duration - Isharmla.CovenantTail ||
            !WaterContact(out Vector2 impact)) return;
        if (age == Isharmla.WaterRise) TidalParticles.Splash(impact, false, .95f);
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
            if (visible)
            {
                IsharmlaVisuals.Ring(point, Width * (.78f - .28f * warning), Color.White * (.6f + .4f * warning), 3);
                IsharmlaVisuals.Orb(point, new Vector2(Width, 19), IsharmlaVisuals.ShotIce * .77f);
            }
            return;
        }
        float rise = IsharmlaRules.Smooth((t + 1f) / Isharmla.WaterRise);
        float fade = IsharmlaRules.Smooth((Duration - t) / (float)Isharmla.CovenantTail);
        // Flash outwards; keep the solid core at full size until disarmed.
        float width = Width * MathHelper.Lerp(.09f, 1, rise) * fade;
        IsharmlaVisuals.DrawField(mid, new Vector2(Length, width * 2.6f), angle,
            Color.White * fade, "Deluge");
        if (!visible) return;
        IsharmlaVisuals.Orb(point, new Vector2(width * 1.12f, 33), Color.White * (.91f * fade));
        float ring = (t % 32) / 32f;
        IsharmlaVisuals.DrawField(point, new Vector2(2.5f, .4f) * (width * (.5f + ring)), 0,
            IsharmlaVisuals.ShotIce * ((1 - ring) * fade), "Halo");
    }
}
