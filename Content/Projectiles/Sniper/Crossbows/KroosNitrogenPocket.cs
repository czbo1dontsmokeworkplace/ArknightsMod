using ArknightsMod.Content.NPCs.Enemy.Chapter6.FrostNova;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.Sniper.Crossbows;

public sealed class KroosNitrogenPocket : ModProjectile
{
    internal const int Size = 42;
    internal const int Lifetime = 12;
    internal const int GlobalTargetInterval = 12;
    public override string Texture => FrostNovaNitrogenArea.Art + "BloomCircle";
    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = Size;
        Projectile.penetrate = -1;
        Projectile.DamageType = DamageClass.Ranged;
        Projectile.friendly = true;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.timeLeft = Lifetime;
        // Multiple rapid bolts may show their impacts; they don't ping the same enemy every frame.
        Projectile.usesIDStaticNPCImmunity = true;
        Projectile.idStaticNPCHitCooldown = GlobalTargetInterval;
    }

    public override bool ShouldUpdatePosition() => false;
    internal static bool IsPulse(int age) => age == 1;
    public override bool? CanDamage() => IsPulse((int)Projectile.localAI[0]) ? null : false;

    public override void AI()
    {
        int age = (int)++Projectile.localAI[0];
        if (Main.dedServ) return;
        if (age == 1) FrostNovaNitrogenArea.BeginFixed(Projectile.Center, Projectile.ai[0].ToRotationVector2(), Size);
        if (FrostNovaVisuals.Visible(Projectile.Center, 800))
            FrostNovaColdMistSystem.EmitSnowFrame(Projectile.Center, age, Size);
    }

    public override bool PreDraw(ref Color lightColor) => false;
}
