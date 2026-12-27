using System;
using ArknightsMod.Common.Particle;
using ArknightsMod.Common.Particle.T;
using ArknightsMod.Content.Items.Weapons.Guard.Crusher;
using ArknightsMod.Content.Projectiles.Charged;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.Graphics.CameraModifiers;
using Terraria.ID;

namespace ArknightsMod.Content.Projectiles.Guard.Crusher;

internal static class UlpianusExplosionVisuals
{
    private const CrusherKind Kind = CrusherKind.Ulpianus;
    internal static void Light(Projectile q)
{ return; }
    internal static void Burst(Projectile q)
{ if (!CrusherVisuals.Visible(q.Center)) return; global::ArknightsMod.Content.Projectiles.ClassicWeaponVisuals.DustAt(q.Center, Color.LightBlue, 8); SoundEngine.PlaySound(SoundID.Item14 with { Volume = .8f, Pitch = -.5f, MaxInstances = 3 }, q.Center); }
    internal static void Draw(Projectile q)
{ return; }
}
