using System;
using ArknightsMod.Content.Buffs;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.Caster.Mostima;

public sealed class MostimaTimeLock : ModProjectile
{
    internal const int Side = 600;
    private int PulseTicks => Projectile.ai[2] == 60f ? 60 : 30;
    private int DropTicks => PulseTicks / 6;
    private bool Landing => Age >= 0 && Age < Duration && Age % PulseTicks == DropTicks;
    private int Age => (int)Projectile.ai[1] - 1;
    private int Duration => (int)Projectile.ai[0];
    private static readonly SoundStyle TickSound = new("ArknightsMod/Sounds/MostimaClockStrike")
        { Volume = .46f, MaxInstances = 2, SoundLimitBehavior = SoundLimitBehavior.ReplaceOldest };

    public override string Texture => MostimaVisuals.Assets + "TimeLock/mostma_03";
    public override void SetStaticDefaults() => ProjectileID.Sets.DrawScreenCheckFluff[Type] = Side;
    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = Side;
        Projectile.friendly = true;
        Projectile.DamageType = DamageClass.Magic;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.penetrate = -1;
        Projectile.timeLeft = 2;
        Projectile.usesLocalNPCImmunity = true;
        Projectile.localNPCHitCooldown = PulseTicks;
        Projectile.netImportant = true;
    }

    public override bool ShouldUpdatePosition() => false;
    public override bool? CanDamage() => Landing ? null : false;
    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
        => projHitbox.Intersects(targetHitbox);

    public override void AI()
    {
        Player caster = Main.player[Projectile.owner];
        if (!caster.active || caster.dead || Projectile.ai[1] >= Duration)
        {
            Projectile.Kill();
            return;
        }
        Projectile.timeLeft = 2;
        Projectile.localNPCHitCooldown = PulseTicks;
        Projectile.ai[1]++;
        // Friendly projectile hits are owned by the casting client. The server
        // applies the control effect on the same rectangle without a second hit.
        if (Main.netMode == NetmodeID.Server && Landing)
        {
            foreach (NPC npc in Main.ActiveNPCs)
                if (!npc.boss && npc.CanBeChasedBy(Projectile) && Projectile.Hitbox.Intersects(npc.Hitbox))
                    MostimaTimeStopNPC.Apply(npc, PulseTicks + 1);
        }
        if (Main.dedServ) return;
        if (Landing)
            SoundEngine.PlaySound(TickSound, Projectile.Center);
        Lighting.AddLight(Projectile.Center, new Vector3(.64f, .38f, .065f) * (Landing ? 1.8f : 1f));
    }

    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
    {
        if (Main.netMode == NetmodeID.SinglePlayer && !target.boss) MostimaTimeStopNPC.Apply(target, PulseTicks + 1);
        if (Projectile.owner == Main.myPlayer)
            Projectile.NewProjectile(Projectile.GetSource_FromThis(), target.Center, Vector2.Zero,
                ModContent.ProjectileType<MostimaClockHit>(), 0, 0f, Projectile.owner,
                MathHelper.Clamp(Math.Max(target.width, target.height) * .5f, 16f, 64f));
    }

    public override bool PreDraw(ref Color lightColor)
    {
        if (Age >= 0) MostimaGoldArt.Draw(Projectile.Center, Age, Duration, PulseTicks, Main.player[Projectile.owner].MountedCenter);
        return false;
    }
}
