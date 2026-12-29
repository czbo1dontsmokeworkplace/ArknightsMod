using System;
using ArknightsMod.Common.Particle;
using ArknightsMod.Common.VisualEffects;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace ArknightsMod.Content.Projectiles.Defender;

// Cosmetic contact only. The projectile still owns all damage and secondary effects.
internal sealed class DefenderSentinelImpact : Particle
{
    private static readonly (ulong Tick, int Owner, int Source)[] LastHit = new (ulong, int, int)[Main.maxNPCs];
    private readonly string weapon;
    private readonly Vector2 axis;
    private readonly bool secondary;
    public override string TexturePath => OperatorTextureEffects.GlowPath;

    internal static void Hit(Projectile shot, NPC target)
    {
        if (Main.dedServ || ParticleManager.activeParticles.Count >= 1000) return;
        int type = (int)shot.ai[1];
        if (!ContentSamples.ItemsByType.TryGetValue(type, out var source) || !DefenderRules.IsSentinel(source)) return;

        // A spread can land several pellets together. Keep one mark per target,
        // without suppressing a piercing round's next target or changing immunity.
        var stamp = (Main.GameUpdateCount, shot.owner, type);
        if (LastHit[target.whoAmI] == stamp) return;
        LastHit[target.whoAmI] = stamp;

        var point = Vector2.Clamp(shot.Center - shot.velocity, target.position, target.position + target.Size);
        var axis = shot.velocity.SafeNormalize(Vector2.UnitX);
        bool secondary = shot.ai[0] != 0 && shot.penetrate <= 1;
        new DefenderSentinelImpact(point, axis, source, secondary).Spawn();
    }

    private DefenderSentinelImpact(Vector2 point, Vector2 direction, Item source, bool hasSecondary)
    {
        Position = point;
        axis = direction;
        weapon = source.ModItem.Name;
        secondary = hasSecondary;
        Lifetime = secondary ? 8 : weapon == "FaithMixer" ? 24 : weapon == "JessicaLiberatedGun" ? 20 : 16;
        Color = weapon switch
        {
            "BlitzPistol" => new Color(255, 183, 92),
            "JessicaLiberatedGun" => new Color(255, 207, 162),
            "FaithMixer" => new Color(255, 113, 87),
            _ => DefenderRules.Color(source)
        };
    }

    public override void Draw()
    {
        float t = LifetimeRatio;
        float fade = (1f - t) * (1f - t);
        float spread = 1f - fade * (1f - t);
        float flash = MathF.Max(0f, 1f - Time / 9f);
        Vector2 side = new(-axis.Y, axis.X);
        float size = secondary ? .62f : 1f;
        // Skill pulse / cluster explosions already provide the outer burst.
        if (!secondary)
            OperatorTextureEffects.Cloud(Position - Vector2.UnitY * (t * 7f), 15f + spread * 15f,
                new Color(48, 37, 42), .52f * fade, axis.ToRotation());
        OperatorTextureEffects.Glow(Position, 40f * size, Color, .86f * flash);
        OperatorStroke.Line(Position - axis * (11f * size), Position + axis * (7f * size), Color.White, 2f, flash);
        OperatorStroke.Line(Position - side * (6f * size), Position + side * (6f * size), Color.White, 2f, flash);

        if (weapon == "BlitzPistol")
        {
            // blitz_attack_hit: warm and white flashes, long opposing spikes.
            Vector2 v = axis.RotatedBy(.67f) * (size * 16f * (1f - fade));
            OperatorStroke.Line(Position - v, Position + v, Color, 3f, flash);
            OperatorTextureEffects.Glow(Position - axis * (6f * size), 28f * size, Color.White, flash);
        }
        else if (weapon == "JessicaLiberatedGun")
        {
            Vector2 streak = axis * ((12f + spread * 15f) * size);
            OperatorStroke.Line(Position - streak, Position + streak, Color, 1.5f, flash);
        }
        else if (weapon == "MechanistGun")
        {
            OperatorStroke.Line(Position - side * 8f, Position - axis * 6f, Color, 2f, flash);
            OperatorStroke.Line(Position + side * 8f, Position - axis * 6f, Color, 2f, flash);
        }
        if (secondary) return;

        // Decelerating flecks fan back against the incoming round. rmixer uses
        // red diamond splinters, jesca2 a longer brass spray, common_hit a glint.
        int count = weapon == "FaithMixer" ? 6 : 4;
        for (int i = 0; i < count; i++)
        {
            var dir = (-axis).RotatedBy(-1.45f + i * 2.9f / (count - 1));
            float distance = (i % 2 == 0 ? 21f : 29f) * spread;
            var end = Position + dir * distance + Vector2.UnitY * (t * t * 8f);
            var start = end - dir * ((weapon == "JessicaLiberatedGun" ? 12f : 7f) * (1f - t));
            if (weapon == "FaithMixer") OperatorStroke.Prism(start, end, Color, 2.2f, fade);
            else OperatorStroke.Line(start, end, i % 2 == 0 ? Color : Color.White, 1.7f, fade);
        }
    }
}
