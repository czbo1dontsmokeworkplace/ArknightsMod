using System;
using System.Collections.Generic;
using ArknightsMod.Common.Particle;
using ArknightsMod.Common.Particle.T;
using ArknightsMod.Content.Items.Weapons.Guard.Crusher;
using ArknightsMod.Content.Projectiles.Charged;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.Guard.Crusher;

internal static class CrusherVisuals
{
    private static readonly Dictionary<CrusherKind, Texture2D> art = new();
    internal static bool Visible(Vector2 point) => !Main.dedServ && Vector2.DistanceSquared(point,
        Main.screenPosition + new Vector2(Main.screenWidth, Main.screenHeight) * .5f) < 1800 * 1800;
    internal static void Unload()
{ art.Clear(); }
    internal static void Manifest(Vector2 center, CrusherKind kind)
{ if (Visible(center)) SoundEngine.PlaySound(SoundID.Item29 with { Volume = .8f, Pitch = -.55f, MaxInstances = 2 }, center); }
    internal static void IdleMotes(Vector2 grip, Vector2 tip, CrusherKind kind, float opacity)
{ return; }
    internal static void DrawBlade(Vector2 grip, Vector2 tip, CrusherKind kind, float opacity, bool hot, float outline = 1)
{ if (!Visible(grip) || opacity <= 0) return;
if (!art.TryGetValue(kind, out Texture2D sprite)) art[kind] = sprite = ModContent.Request<Texture2D>(CrusherRules.Art(kind)).Value;
Vector2 native = CrusherRules.Head(kind) - CrusherRules.Grip(kind), axis = tip - grip;
Main.EntitySpriteDraw(sprite, grip - Main.screenPosition, null, Color.White * opacity, axis.ToRotation() - native.ToRotation(), CrusherRules.Grip(kind), axis.Length() / native.Length(), SpriteEffects.None); }
    internal static void Shed(Vector2 grip, Vector2 tip, Vector2 oldTip, CrusherKind kind, int tick, float charge = 1)
{ if (tick % 6 == 0) global::ArknightsMod.Content.Projectiles.ClassicWeaponVisuals.DustAt(tip, CrusherRules.Tint(kind), 1); }
    internal static void AuraMote(Vector2 foot, CrusherKind kind, int age, float gravity)
{ if (age % 14 == 0) global::ArknightsMod.Content.Projectiles.ClassicWeaponVisuals.DustAt(foot, CrusherRules.Tint(kind), 1); }
    internal static IEnumerable<Particle> BurstParticles(Vector2 point, Vector2 forward, CrusherKind kind, float strength)
{ return Array.Empty<Particle>(); }
    internal static void Impact(Vector2 point, Vector2 forward, CrusherKind kind, float strength)
{ if (!Visible(point)) return; global::ArknightsMod.Content.Projectiles.ClassicWeaponVisuals.DustAt(point, CrusherRules.Tint(kind), 6); SoundEngine.PlaySound(SoundID.Item14 with { Volume = .6f * strength, Pitch = -.58f, MaxInstances = 3 }, point); }
    internal static void Activate(Player owner, CrusherKind kind)
{ if (!Visible(owner.Center)) return; global::ArknightsMod.Content.Projectiles.ClassicWeaponVisuals.DustAt(owner.Bottom, CrusherRules.Tint(kind), 5); SoundEngine.PlaySound(SoundID.Item29 with { Pitch = -.4f, Volume = .6f }, owner.Center); }
}
