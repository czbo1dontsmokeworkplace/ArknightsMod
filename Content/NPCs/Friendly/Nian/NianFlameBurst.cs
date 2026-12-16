using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.NPCs.Friendly;

internal sealed class NianFlameBurst : ModProjectile
{
    private const float Radius = 53f;
    private const int Life = 8;
    public override string Texture => "Terraria/Images/MagicPixel";

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = (int)(Radius * 2f);
        Projectile.friendly = true;
        Projectile.DamageType = DamageClass.Melee;
        Projectile.penetrate = -1;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.usesLocalNPCImmunity = true;
        Projectile.localNPCHitCooldown = -1;
        Projectile.timeLeft = Life;
    }

    public override bool ShouldUpdatePosition() => false;
    public override bool PreDraw(ref Color lightColor)
    {
        float fade = Projectile.timeLeft / (float)Life;
        Vector2 pos = Projectile.Center - Main.screenPosition;
        float size = 2f * Radius * (1.36f - .43f * fade * fade);
        NianKiln.Fire(pos, new Vector2(size), ForgeKind.FlameBurst, fade, true).Draw(Main.spriteBatch);
        NianKiln.Fire(pos - new Vector2(0, 15), new Vector2(78, 102), ForgeKind.FlameBurst,
            fade * fade * .85f).Draw(Main.spriteBatch);
        return false;
    }
    public override bool? CanDamage() => Projectile.timeLeft >= Life - 1 ? null : false;

    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
    {
        Vector2 center = Projectile.Center;
        Vector2 point = new(MathHelper.Clamp(center.X, targetHitbox.Left, targetHitbox.Right),
            MathHelper.Clamp(center.Y, targetHitbox.Top, targetHitbox.Bottom));
        return Vector2.DistanceSquared(center, point) <= Radius * Radius
            && Collision.CanHitLine(center, 1, 1, targetHitbox.Center.ToVector2(), 1, 1);
    }

    public override void AI()
    {
        if (Projectile.timeLeft != Life || Main.dedServ) return;
        SoundEngine.PlaySound(SoundID.Item14 with { Volume = .38f, Pitch = .32f }, Projectile.Center);
        for (int i = 0; i < 20; i++)
        {
            Vector2 direction = (MathHelper.TwoPi * i / 20f).ToRotationVector2();
            Vector2 velocity = direction * Main.rand.NextFloat(2.1f, 6.5f);
            Dust sparks = Dust.NewDustPerfect(Projectile.Center + direction * 5f,
                i % 5 == 0 ? DustID.Smoke : i % 2 == 0 ? DustID.Torch : DustID.InfernoFork,
                velocity, 55, default, Main.rand.NextFloat(.85f, 1.65f));
            sparks.noGravity = i % 5 != 0;
        }
    }
}
