using System;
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

internal static class CrusherUpheavalVisuals
{
    internal static void Unload() { return; }
    internal static void Launch(Projectile q, CrusherKind kind)
{ if (!CrusherVisuals.Visible(q.Center)) return; global::ArknightsMod.Content.Projectiles.ClassicWeaponVisuals.DustAt(q.Center, CrusherRules.Tint(kind), 5); SoundEngine.PlaySound(SoundID.DD2_MonkStaffSwing with { Volume = .65f, Pitch = -.55f, MaxInstances = 3 }, q.Center); }
    internal static void Flight(Projectile q, CrusherKind kind)
{ if (q.timeLeft % 6 == 0) global::ArknightsMod.Content.Projectiles.ClassicWeaponVisuals.DustAt(q.Center, CrusherRules.Tint(kind), 1); }
    internal static void Draw(Projectile q, CrusherKind kind, Vector2[] history, int samples)
{ Vector2 axis = q.velocity.SafeNormalize(-Vector2.UnitY); float reach = CrusherRules.Reach(kind);
CrusherVisuals.DrawBlade(q.Center - axis * reach * .5f, q.Center + axis * reach * .5f, kind, q.Opacity, false, 0); }
}
