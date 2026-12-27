using System;
using System.Collections.Generic;
using ArknightsMod.Content.Items.Weapons.Charged;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.Audio;
using ArknightsMod.Common.Particle;
using ArknightsMod.Common.Particle.T;

namespace ArknightsMod.Content.Projectiles.Charged;

internal static class ChargedSniperVisuals
{
    private const string Textures = "ArknightsMod/Content/Textures/ChargedSniper/";
    private static readonly Dictionary<string, Texture2D> textures = new();
    private static Effect spreadShader, lineShader;
    private static Texture2D neutralBullet;
    internal static void Unload()
    {
        // These assets belong to tML; only discard our references.
        textures.Clear(); spreadShader = lineShader = null;
        Texture2D owned = neutralBullet; neutralBullet = null;
        if (owned != null) Main.QueueMainThreadAction(owned.Dispose);
    }

    internal static float ScanLength(Vector2 start, Vector2 aim, ChargedOperatorKind kind, int skill)
    {
        float maximum = ChargedOperatorRules.ShotRange(kind, skill);
        if (kind == ChargedOperatorKind.Ambriel && skill == 2) return maximum;
        if (Collision.SolidCollision(start - Vector2.One, 2, 2)) return 0;
        float[] samples = new float[3];
        Collision.LaserScan(start, aim, 1, maximum, samples);
        return Math.Min(samples[0], Math.Min(samples[1], samples[2]));
    }

    // Port of AMRAimScope's SpreadTelegraph / PixelatedSightLine passes, using local assets.
    internal static void DrawSight(Vector2 muzzle, Vector2 aim, ChargedOperatorKind kind, int skill, float charge)
{ if (charge > .5f) global::ArknightsMod.Content.Projectiles.ClassicWeaponVisuals.Line(muzzle, muzzle + aim * 180, 1, ChargedOperatorRules.ColorFor(kind) * .55f); }

    // Same four-layer composition as AMRBeamRound: glow, colored body, dark core, bright inner filament.
    internal static void DrawBeam(Vector2 start, Vector2 aim, float length, float scale, Color color, float remaining)
{ global::ArknightsMod.Content.Projectiles.ClassicWeaponVisuals.Line(start, start + aim * length, Math.Max(2, scale * 5), color * MathHelper.Clamp(remaining, 0, 1)); }

    internal static void DrawMuzzle(Vector2 center, Vector2 aim, Color color, bool heavy, float age)
{ if (age < 3) global::ArknightsMod.Content.Projectiles.ClassicWeaponVisuals.DustAt(center, color, 2); }
    internal static void MuzzleBurst(Vector2 center, Vector2 aim, ChargedOperatorKind kind, bool heavy)
{ global::ArknightsMod.Content.Projectiles.ClassicWeaponVisuals.DustAt(center, ChargedOperatorRules.ColorFor(kind), heavy ? 5 : 3); }
    internal static void MuzzleSmoke(Vector2 center, Vector2 aim, ChargedOperatorKind kind, int count)
{ if (Main.rand.NextBool(3)) global::ArknightsMod.Content.Projectiles.ClassicWeaponVisuals.DustAt(center, Color.Gray, 1); }
    internal static void HitBurst(Vector2 center, Vector2 aim, ChargedOperatorKind kind, bool heavy, bool critical)
{ global::ArknightsMod.Content.Projectiles.ClassicWeaponVisuals.DustAt(center, ChargedOperatorRules.ColorFor(kind), heavy || critical ? 6 : 3); }
    internal static void BeamParticles(Vector2 start, Vector2 aim, float length, ChargedOperatorKind kind)
{ if (Main.rand.NextBool(5)) global::ArknightsMod.Content.Projectiles.ClassicWeaponVisuals.DustAt(start + aim * length, ChargedOperatorRules.ColorFor(kind), 1); }

    internal static void BulletParticles(Projectile p, ChargedOperatorKind kind)
{ if (Main.rand.NextBool(4)) global::ArknightsMod.Content.Projectiles.ClassicWeaponVisuals.DustAt(p.Center, ChargedOperatorRules.ColorFor(kind), 1); }
    internal static void BulletLineParticles(Projectile p, ChargedOperatorKind kind)
{ return; }
    internal static void BulletLaunchParticles(Projectile p, ChargedOperatorKind kind)
{ global::ArknightsMod.Content.Projectiles.ClassicWeaponVisuals.DustAt(p.Center, ChargedOperatorRules.ColorFor(kind), 2); }
    internal static void DrawThemedBullet(Projectile p, ChargedOperatorKind kind)
{ global::ArknightsMod.Content.Projectiles.ClassicWeaponVisuals.Sprite(p.Center, 14 * p.scale, p.velocity.ToRotation(), Terraria.ID.ProjectileID.Bullet, ChargedOperatorRules.ColorFor(kind)); }
    internal static void DrawBullet(Projectile p, ChargedOperatorKind kind)
{ global::ArknightsMod.Content.Projectiles.ClassicWeaponVisuals.Sprite(p.Center, 14 * p.scale, p.velocity.ToRotation(), Terraria.ID.ProjectileID.Bullet, ChargedOperatorRules.ColorFor(kind)); }
}
