using System;
using ArknightsMod.Common.Particle;
using ArknightsMod.Common.Particle.T;
using ArknightsMod.Content.Items.Weapons.Charged;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.Charged;

// Networked, visual-only feedback for the opening contact, never a delayed damage pulse.
public sealed class DreadnoughtHeavyImpact : ModProjectile
{
    public override string Texture => "Terraria/Images/MagicPixel";
    private ChargedOperatorKind Kind => (ChargedOperatorKind)(int)Projectile.ai[0];
    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 2;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.timeLeft = 24;
        Projectile.penetrate = -1;
    }
    public override bool ShouldUpdatePosition() => false;
    public override bool? CanDamage() => false;
    public override void AI()
    {
        if (Projectile.localAI[0]++ != 0 || !ChargedOperatorVfx.Visible(Projectile.Center)) return;
        SoundEngine.PlaySound(SoundID.Item14 with { Volume = .8f, Pitch = -.35f, MaxInstances = 4 }, Projectile.Center);
        SoundEngine.PlaySound(SoundID.Item68 with { Volume = .9f, Pitch = 0, MaxInstances = 4 }, Projectile.Center);
        Color color = ChargedOperatorRules.ColorFor(Kind);
        Vector2 aim = Projectile.velocity.SafeNormalize(Vector2.UnitX);
        OperatorDust.Scatter(Projectile.Center, 6, 12);
    }
    public override bool PreDraw(ref Color lightColor) => false;
}
