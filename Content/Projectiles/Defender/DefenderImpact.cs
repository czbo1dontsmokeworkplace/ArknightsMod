using System;
using ArknightsMod.Common.Particle;
using ArknightsMod.Common.VisualEffects;
using Microsoft.Xna.Framework;
using Terraria;

namespace ArknightsMod.Content.Projectiles.Defender;

// One local particle per contact. It owns the short flash, needles and debris,
// so neither a missed swing nor an extra visual layer can deal damage.
internal sealed class DefenderImpact : Particle
{
    public override string TexturePath => OperatorTextureEffects.GlowPath;

    private enum Shape { Star, Spike, Ink, Blade, Ember, Bolt, Frost, Grit, Wave, Splash, Flare }
    private readonly record struct Look(Shape Form, Color Core, Color Edge, int Rays);
    private readonly Look look;
    private readonly float seed;

    // Local hit prefab gradients. Original masks are represented by the
    // project's own light textures. The cyan splash and relay baton are estimates.
    private static Look Style(string weapon, bool skill) => weapon switch
    {
        "CroissantHammer" => new(Shape.Star, new(182, 255, 176), new(59, 244, 69), 7),
        "BisonShield" or "BubbleMaul" => new(Shape.Spike, new(255, 220, 118), new(255, 95, 11), 7),
        "HeavyrainBlade" => new(Shape.Ink, Color.White, new(124, 145, 167), 5),
        "HoshigumaShield" => new(Shape.Blade, new(56, 255, 197), new(0, 156, 255), 3),
        "NianWeapon" => new(Shape.Ember, new(255, 176, 77), new(255, 40, 10), 6),
        "LutonHammer" => new(Shape.Spike, new(195, 228, 255), new(142, 126, 235), 6),
        "Vulcan_Weapon" => new(Shape.Spike, new(255, 168, 79), new(255, 79, 0), 6),
        "MudrockHammer" => new(Shape.Bolt, Color.White, new(162, 161, 170), 5),
        "DN_Weapon" when skill => new(Shape.Blade, new(241, 194, 255), new(155, 68, 241), 5),
        "AsbestosBlade" => new(Shape.Ember, new(251, 221, 171), new(255, 71, 15), 6),
        "ShalemBlade" => new(Shape.Flare, new(94, 148, 255), new(145, 32, 255), 5),
        "CzernyBlade" => new(Shape.Wave, new(255, 193, 65), new(255, 65, 16), 5),
        "HoshigumaBlazingBlade" => new(Shape.Blade, new(167, 205, 255), new(79, 98, 232), 6),
        "AuroraAxe" => new(Shape.Frost, new(178, 246, 255), new(0, 202, 255), 6),
        "CementMaul" => new(Shape.Grit, new(233, 235, 241), new(130, 130, 136), 7),
        "EunectesAxe" => new(Shape.Spike, new(255, 241, 45), new(96, 167, 17), 6),
        "MatterhornBlade" => new(Shape.Ink, new(255, 222, 157), new(144, 129, 110), 4),
        "PhilaeBlade" => new(Shape.Flare, new(242, 182, 92), new(36, 172, 116), 5),
        "BasslineBlade" => new(Shape.Wave, new(255, 205, 153), new(219, 96, 7), 6),
        "UnderflowBlade" => new(Shape.Splash, new(138, 246, 255), new(31, 113, 182), 6),
        "YuBlade" => new(Shape.Ember, new(255, 197, 71), new(253, 93, 74), 6),
        "SanbyBlade" => new(Shape.Spike, new(255, 220, 118), new(246, 132, 27), 4),
        _ => new(Shape.Star, new(255, 229, 172), new(255, 134, 41), 5)
    };

    internal static void Emit(string weapon, Vector2 point, Vector2 direction, bool skill = false, float size = 1f)
    {
        if (Main.dedServ || ParticleManager.activeParticles.Count >= 950 || weapon == null
            || weapon is "FirewhistleLauncher" or "AshlockLauncher" or "HornGrenadeLauncher") return;
        new DefenderImpact(Style(weapon, skill), point, direction, size * (skill ? 1.10f : 1f)).Spawn();
    }

    private DefenderImpact(Look style, Vector2 point, Vector2 direction, float size)
    {
        Position = point;
        Rotation = direction.ToRotation();
        Scale = size;
        look = style;
        seed = Main.rand.NextFloat(-.35f, .35f);
        Lifetime = style.Form == Shape.Star ? 24 : 17;
    }

    private static float Flash(float t)
    {
        if (t < 0 || t >= 1) return 0;
        if (t < .15f) return .62f + t * 2.53f;
        float v = (1 - t) / .85f;
        return v * v * v;
    }

    public override void Draw()
    {
        // common_hit_01 peaks at 15% of each track: flash 9 ticks,
        // hot spot 15, underlay 21. Debris decelerates independently.
        float t = LifetimeRatio;
        float flash = Flash(Time / 9f), hot = Flash(Time / 15f);
        float fade = 1 - t, spread = 1 - fade * fade * fade;
        Vector2 axis = Rotation.ToRotationVector2();
        Color rim = Color.Lerp(look.Core, look.Edge, Math.Min(1, t * 3));
        Color ink = new(23, 20, 37);
        float r = Scale * (10f + 23f * spread);
        Main.spriteBatch.Draw(Texture, Position - Main.screenPosition, null, ink * (Flash(Time / 21f) * .85f),
            Rotation, Texture.Size() * .5f, new Vector2(1.65f * r, 1.15f * r) / Texture.Size(), Microsoft.Xna.Framework.Graphics.SpriteEffects.None, 0f);
        OperatorTextureEffects.Glow(Position, 37f * Scale, rim, .84f * hot);
        Vector2 spark = (Rotation + seed).ToRotationVector2() * Scale;
        Vector2 normal = new(-spark.Y, spark.X);
        ArtsPulse.Line(Position - spark * 15, Position + spark * 17, 2.2f * Scale, rim, flash);
        ArtsPulse.Line(Position - normal * 8, Position + normal * 9, 1.6f * Scale, Color.White, flash);
        OperatorTextureEffects.Glow(Position, 12f * Scale, Color.White, flash);

        if (look.Form == Shape.Blade)
            ArtsPulse.Arc(Position - axis * (10 * Scale), Rotation + .3f * seed, r * .63f, 2.55f, 6 * Scale, rim, Color.White, fade * fade);
        else if (look.Form == Shape.Wave)
            ArtsPulse.Arc(Position, Rotation, r, 2.2f, 5f * Scale, rim, Color.White, fade * fade, .63f);
        else if (look.Form == Shape.Flare)
            ArtsPulse.Line(Position - normal * 16f, Position + normal * 16f, 3f * Scale, rim, Flash((Time - 3f) / 10f));
        else if (look.Form == Shape.Frost)
        {
            for (int i = 0; i < 6; i++)
            {
                Vector2 ray = (Rotation + i * MathHelper.Pi / 3f + spread * .3f).ToRotationVector2();
                Vector2 tip = Position + ray * r * .61f;
                ArtsPulse.Line(Position, tip, 2.1f * Scale, rim, fade);
                Vector2 joint = Vector2.Lerp(Position, tip, .55f);
                Vector2 barb = new Vector2(-ray.Y, ray.X) * r * .15f;
                ArtsPulse.Line(joint, joint + ray * r * .12f + barb, 1.4f * Scale, rim, fade);
                ArtsPulse.Line(joint, joint + ray * r * .12f - barb, 1.4f * Scale, rim, fade);
            }
        }

        for (int i = 0; i < look.Rays; i++)
        {
            float jitter = MathF.Sin(i * 31f + seed * 7f);
            float angle = Rotation + seed + (i * 2.4f);
            if (look.Form is Shape.Spike or Shape.Splash)
                angle = Rotation + (i % 2 == 0 ? 0f : MathHelper.Pi) + jitter * 1.02f;
            Vector2 ray = angle.ToRotationVector2();
            if (look.Form == Shape.Ember) ray.Y -= .63f;
            Vector2 end = Position + ray * r * (.81f + .26f * jitter);
            if (look.Form is Shape.Grit or Shape.Splash or Shape.Ember)
                end.Y += (look.Form == Shape.Ember ? -12 : 22) * t * t * Scale;
            float width = (i % 2 == 0 ? 3.5f : 2f) * fade * Scale;
            Vector2 tail = end - ray * ((9f + 6f * jitter) * Scale * fade);
            if (look.Form == Shape.Bolt && (i & 1) == 0)
            {
                Vector2 bend = Vector2.Lerp(Position, end, .58f) + new Vector2(-ray.Y, ray.X) * (5f * jitter);
                ArtsPulse.Line(Position, bend, width + 2, ink, fade, true);
                ArtsPulse.Line(bend, end, width + 1, ink, fade, true);
                ArtsPulse.Line(Position, bend, width, Color.White, fade);
                ArtsPulse.Line(bend, end, width * .65f, Color.White, fade);
            }
            else if (look.Form == Shape.Grit)
            {
                Vector2 chip = ray * (4f * Scale);
                ArtsPulse.Line(end - chip, end, width + 1, ink, fade, true);
                ArtsPulse.Line(end - chip, end, width * .7f, rim, fade);
            }
            else
            {
                if (look.Form is Shape.Ink or Shape.Flare)
                    ArtsPulse.Line(tail, end, width + 1.7f, ink, fade, true);
                if (look.Form != Shape.Star)
                {
                    ArtsPulse.Line(tail, end, width, rim, fade);
                    ArtsPulse.Line(end, end + ray * width * 2, width * .45f, look.Core, fade);
                }
                if (look.Form is Shape.Star or Shape.Ember or Shape.Splash || i == 0)
                {
                    float light = .7f + .3f * MathF.Sin(i * 31 + Time * 1.34f);
                    OperatorTextureEffects.Glow(end, 8f * Scale, rim, light * fade);
                }
            }
        }
    }
}
