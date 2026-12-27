using ArknightsMod.Common.Particle.T;
using System;
using ArknightsMod.Common.Particle;
using ArknightsMod.Common.VisualEffects;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.Caster.Mostima;

// These rawimg materials contain STRAIGHT alpha. Never use alpha-zero tints under AlphaBlend.
internal sealed class MostimaVisuals : IDisposable
{
    internal const string Assets = "ArknightsMod/Content/Projectiles/Caster/Mostima/Assets/";
    internal static readonly Color Blue = new(85, 175, 240);
    internal static readonly Color Violet = new(169, 125, 230);
    internal static MostimaVisuals Begin(BlendState blend = null)
{ return new MostimaVisuals(); }
    public void Dispose()
{ return; }
    internal static void Sprite(string name, Vector2 center, Vector2 size, Color tint, float rotation = 0,
        SpriteEffects flip = SpriteEffects.None)
{ if (!Main.dedServ) global::ArknightsMod.Content.Projectiles.ClassicWeaponVisuals.Sprite(center, Math.Max(size.X, size.Y), rotation, Terraria.ID.ProjectileID.MagicMissile, tint); }
    internal static void Dial(Vector2 center, Vector2 size, float angle, Color tint)
{ return; }
    internal static void Cross(Vector2 center, float diameter, float opacity, float angle = 0)
{ if (opacity > 0) global::ArknightsMod.Content.Projectiles.ClassicWeaponVisuals.DustAt(center, Blue, 2); }
    internal static void Charge(Vector2 center, Vector2 target, float charge, float staffAngle, float time)
{ if (Main.rand.NextBool(4)) global::ArknightsMod.Content.Projectiles.ClassicWeaponVisuals.DustAt(center, Blue, 1); }
    internal static void Burst(Vector2 center, float age, float fade = 1f, float scale = 1f, float gold = 0f, float flowTime = 0f)
{ if (age < 2) global::ArknightsMod.Content.Projectiles.ClassicWeaponVisuals.DustAt(center, gold > .5f ? Color.Gold : Blue, 6); }
    internal static void Particles(Vector2 center, int count, float speed)
{ if (!Main.dedServ) global::ArknightsMod.Content.Projectiles.ClassicWeaponVisuals.DustAt(center, Blue, Math.Min(count, 5)); }
}



// Moving points on the two clock tracks, independent from the static dial texture.
