using ArknightsMod.Content.Items.Weapons.Guard.Crusher;
using ArknightsMod.Content.Projectiles.Charged;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;
using Terraria.Graphics.CameraModifiers;

namespace ArknightsMod.Content.Projectiles.Guard.Crusher;

public sealed class CrusherImpact : ModProjectile
{
    public override string Texture => "Terraria/Images/Projectile_0";
    public override void SetDefaults() { Projectile.width = Projectile.height = 2; Projectile.tileCollide = false; Projectile.ignoreWater = true; Projectile.timeLeft = 32; }
    public override bool ShouldUpdatePosition() => false;
    public override bool? CanDamage() => false;
    public override void AI()
    {
        if (Projectile.localAI[0]++ == 0) {
            CrusherVisuals.Impact(Projectile.Center, Projectile.velocity.SafeNormalize(Vector2.UnitX), (CrusherKind)(int)Projectile.ai[0], Projectile.ai[1]);
            if (!Main.dedServ && Projectile.owner == Main.myPlayer && Projectile.ai[1] >= 1.3f)
                Main.instance?.CameraModifiers?.Add(new PunchCameraModifier(Projectile.Center,
                    Projectile.velocity.SafeNormalize(-Vector2.UnitY), 4 * Projectile.ai[1], 7, 9, 850, "CrusherContact"));
        }
    }
    public override bool PreDraw(ref Microsoft.Xna.Framework.Color lightColor) => false;
}
