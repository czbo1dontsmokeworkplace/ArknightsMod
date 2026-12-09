using Microsoft.Xna.Framework;
using ArknightsMod.Content.NPCs.Enemy.Chapter6.FrostNova;
using Terraria;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.BossArsenal;

/// <summary>Winter Scar's contact proc: fixed collision and two synchronized damage pulses.</summary>
public sealed class WinterScarNitrogenZone : ModProjectile
{
    internal const int Size = 100;
    internal const int Lifetime = 30;
    internal const int PulseInterval = 15;

    public override string Texture => FrostNovaNitrogenArea.Art + "BloomCircle";

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = Size;
        Projectile.friendly = true;
        Projectile.DamageType = DamageClass.Melee;
        Projectile.penetrate = -1;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.timeLeft = Lifetime;
        Projectile.usesLocalNPCImmunity = true;
        Projectile.localNPCHitCooldown = PulseInterval;
    }

    public override bool ShouldUpdatePosition() => false;

    internal static bool IsPulse(int age) => age > 0 && age <= Lifetime && (age - 1) % PulseInterval == 0;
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
