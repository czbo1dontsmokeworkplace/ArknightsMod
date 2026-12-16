using System;
using ArknightsMod.Content.Items.Evolution.Arsenal;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Items.Evolution.BloodstoneLongblade;

public sealed class DragonbloodThrust : ModProjectile
{
    private bool proc;
    private Vector2 grip, tip;
    private int age;
    internal const int CoreSize = 90;
    public override string Texture => DragonbloodLongblade.Root + "DragonbloodLongblade";
    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 24;
        Projectile.friendly = Projectile.ignoreWater = true;
        Projectile.tileCollide = false;
        Projectile.penetrate = -1;
        Projectile.timeLeft = 45;
        Projectile.DamageType = DamageClass.Melee;
        Projectile.usesLocalNPCImmunity = true;
        Projectile.localNPCHitCooldown = -1;
    }
    public override bool ShouldUpdatePosition() => false;

    internal static Vector2 Offset(Vector2 aim, float progress)
    {
        float t = MathHelper.Clamp(progress, 0f, 1f);
        float extend = t <= .45f ? MathHelper.SmoothStep(0, 1, t / .45f)
            : 1f - MathHelper.SmoothStep(0, 1, (t - .45f) / .55f);
        return aim * (29f + 38f * extend);
    }
    public override void AI()
    {
        Player owner = Main.player[Projectile.owner];
        int duration = Math.Max(6, (int)Projectile.ai[1]);
        if (!owner.active || owner.dead || owner.HeldItem.ModItem is not DragonbloodLongblade || age >= duration)
        { Projectile.Kill(); return; }

        Vector2 aim = Projectile.velocity.SafeNormalize(Vector2.UnitX * owner.direction);
        int face = aim.X < 0f ? -1 : 1;
        Vector2 offset = Offset(aim, (age + .8f) / duration);
        Vector2 axis = offset.SafeNormalize(aim);
        owner.ChangeDir(face);
        owner.heldProj = Projectile.whoAmI;
        owner.SetCompositeArmFront(true, Player.CompositeArmStretchAmount.Full, axis.ToRotation() - MathHelper.PiOver2);
        grip = owner.MountedCenter + axis * 15f;
        Projectile.Center = grip + offset;
        Projectile.rotation = axis.ToRotation() + MathHelper.PiOver4;
        tip = Projectile.Center + axis * 51f;
        if (!Main.dedServ && age < duration * .58f && age % 2 == 0)
            DragonbloodFx.FlightSpark(tip, axis * 3.0f, .95f);
        age++;
    }

    public override bool? Colliding(Rectangle hitbox, Rectangle target)
    {
        if (age == 0) return false;
        float motion = 0;
        return Collision.CheckAABBvLineCollision(target.TopLeft(), target.Size(), grip, tip, 15f, ref motion);
    }

    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
    {
        if (proc || Projectile.owner != Main.myPlayer) return;
        proc = true;
        Vector2 at = Vector2.Clamp(tip, target.position, target.position + target.Size);
        Projectile boom = Projectile.NewProjectileDirect(Projectile.GetSource_OnHit(target), at, Vector2.Zero,
            ModContent.ProjectileType<DragonbloodCoreBlast>(), Math.Max(1, (int)(Projectile.damage * .70f)),
            Projectile.knockBack * .58f, Projectile.owner);
        boom.CritChance = Projectile.CritChance;
    }

    public override bool PreDraw(ref Color lightColor)
    {
        DragonbloodFx.DrawSpear(Projectile, lightColor, false, true);
        return false;
    }
}

public sealed class DragonbloodChargeToss : ModProjectile
{
    internal const int Updates = 2, PullbackFrames = 30, ChargeUpdates = 60, MaximumCharge = 15, HealthCost = 15;
    internal const float DashSpeed = 31f;
    private int totalHealed, healLimit = -1;
    private int hitCounter;
    private ulong lastBurstTick = ulong.MaxValue;
    private int lastChargeFx;
    internal bool Thrown => Projectile.ai[0] == 1;
    private int Charge => (int)Projectile.ai[2];
    public override string Texture => DragonbloodLongblade.Root + "DragonbloodLongblade";

    public override void SetStaticDefaults()
    {
        ProjectileID.Sets.TrailingMode[Type] = 2;
        ProjectileID.Sets.TrailCacheLength[Type] = 7;
    }

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 32;
        Projectile.friendly = false;
        Projectile.DamageType = DamageClass.Melee;
        Projectile.penetrate = -1;
        Projectile.timeLeft = 300;
        Projectile.ignoreWater = true;
        Projectile.tileCollide = false;
        Projectile.MaxUpdates = Updates;
        Projectile.usesLocalNPCImmunity = true;
        Projectile.localNPCHitCooldown = 14;
    }
    public override bool ShouldUpdatePosition() => Thrown;
    public override bool? CanDamage() => Thrown ? null : false;
    internal static bool CanSpendLife(int hp) => hp > HealthCost;
    internal static int ThrownDamageMultiplier(int charge) => (int)(1f + Math.Clamp(charge, 0, MaximumCharge) * .3f);
    internal static int PierceCount(int charge) => 1 + Math.Clamp(charge, 0, MaximumCharge);
    internal static int LifeSteal(int damageDone, int charge, int remaining, int missing) => Math.Max(0, Math.Min(Math.Min(remaining, missing),
        Math.Min(60, (int)(damageDone * (.10f + Math.Clamp(charge, 0, MaximumCharge) * .01f)))));

    public override void AI()
    {
        Player owner = Main.player[Projectile.owner];
        if (Thrown)
        {
            Projectile.tileCollide = true;
            Projectile.friendly = true;
            Projectile.velocity = Projectile.velocity.SafeNormalize(Vector2.UnitX * owner.direction) * DashSpeed;
            Projectile.rotation = Projectile.velocity.ToRotation() + MathHelper.PiOver4;
            if (!Main.dedServ)
            {
                Lighting.AddLight(Projectile.Center, Color.DarkRed.ToVector3() * .55f);
                DragonbloodFx.TossFlight(Projectile, (int)Projectile.localAI[0]++);
            }
            return;
        }

        if (!owner.active || owner.dead || owner.noItems || owner.CCed || owner.HeldItem.ModItem is not DragonbloodLongblade)
        { Projectile.Kill(); return; }
        Projectile.timeLeft = 300;
        bool local = Projectile.owner == Main.myPlayer;
        if (local)
        {
            Vector2 desired = (Main.MouseWorld - owner.MountedCenter).SafeNormalize(Vector2.UnitX * owner.direction);
            Vector2 previous = Projectile.velocity.SafeNormalize(desired);
            Projectile.velocity = Vector2.Lerp(previous, desired, .10f).SafeNormalize(desired);
            if (Projectile.numUpdates == 0 && Main.GameUpdateCount % 6 == 0) Projectile.netUpdate = true;
        }
        Vector2 aim = Projectile.velocity.SafeNormalize(Vector2.UnitX * owner.direction);
        int face = aim.X >= 0f ? 1 : -1;
        owner.ChangeDir(face);
        float pull = MathHelper.Clamp(Projectile.ai[1] / (PullbackFrames * Updates), 0f, 1f);
        float arm = aim.ToRotation() - pull * face * .74f + (face > 0 ? MathHelper.Pi : 0f);
        Projectile.Center = owner.MountedCenter + (arm + MathHelper.PiOver2).ToRotationVector2() * 16f + aim * Projectile.width;
        Projectile.rotation = aim.ToRotation() + MathHelper.PiOver4;
        owner.heldProj = Projectile.whoAmI;
        owner.SetDummyItemTime(2);
        owner.SetCompositeArmFront(true, Player.CompositeArmStretchAmount.Full, arm);

        if (local && (int)Projectile.ai[1] % ChargeUpdates == 0 && Charge < MaximumCharge && CanSpendLife(owner.statLife))
        {
            owner.statLife -= HealthCost;
            CombatText.NewText(owner.Hitbox, Color.Red, -HealthCost);
            if (Main.netMode == NetmodeID.MultiplayerClient) NetMessage.SendData(MessageID.PlayerLifeMana, number: owner.whoAmI);
            Projectile.ai[2]++;
            Projectile.netUpdate = true;
        }
        if (!Main.dedServ && lastChargeFx != Charge)
        {
            lastChargeFx = Charge;
            DragonbloodFx.Charge(Projectile.Center + aim * 32f, aim);
        }
        if (local && !Main.mouseRight && pull >= 1f)
        {
            Projectile.ai[0] = 1f;
            Projectile.penetrate = PierceCount(Charge);
            Projectile.velocity = aim * DashSpeed;
            Projectile.damage *= ThrownDamageMultiplier(Charge);
            Projectile.friendly = Projectile.tileCollide = true;
            Projectile.netUpdate = true;
        }
        Projectile.ai[1]++;
    }

    public override void SendExtraAI(System.IO.BinaryWriter writer) => writer.Write((short)Projectile.penetrate);
    public override void ReceiveExtraAI(System.IO.BinaryReader reader) => Projectile.penetrate = reader.ReadInt16();

    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
    {
        if (!Main.dedServ) SoundEngine.PlaySound(SoundID.Item110 with { Volume = 1.2f, Pitch = -.2f }, Projectile.Center);
        if (!Thrown || Projectile.owner != Main.myPlayer) return;
        Player owner = Main.player[Projectile.owner];
        if (healLimit < 0) healLimit = (int)(400f * Main.rand.NextFloat(.8f, 1.2f));
        int healed = LifeSteal(damageDone, Charge, healLimit - totalHealed, owner.statLifeMax2 - owner.statLife);
        if (healed > 0 && owner.active && !owner.dead)
        {
            totalHealed += healed;
            owner.Heal(healed);
        }

        if (++hitCounter % 4 == 0 && Charge > 0) Explode();
    }
    public override void OnKill(int timeLeft)
    {
        if (!Thrown) return;
        if (!Main.dedServ) SoundEngine.PlaySound(SoundID.Item110 with { Volume = 1.2f, Pitch = -.2f }, Projectile.Center);
        if (Projectile.owner == Main.myPlayer) Explode();
    }

    private void Explode()
    {
        if (lastBurstTick == Main.GameUpdateCount) return;
        lastBurstTick = Main.GameUpdateCount;
        Projectile.NewProjectile(Projectile.GetSource_FromThis(), Projectile.Center, Vector2.Zero,
            ModContent.ProjectileType<DragonbloodTossBlast>(), Math.Max(1, (int)(Projectile.damage * .75f)),
            Projectile.knockBack * 4, Projectile.owner);
    }

    public override bool PreDraw(ref Color lightColor)
    {
        DragonbloodFx.DrawSpear(Projectile, lightColor, Thrown, !Thrown);
        return false;
    }
}

public sealed class DragonbloodCoreBlast : ModProjectile
{
    internal const int Life = 5;
    public override string Texture => "ArknightsMod/Assets/null";
    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = DragonbloodThrust.CoreSize;
        Projectile.friendly = true;
        Projectile.DamageType = DamageClass.Melee;
        Projectile.tileCollide = false;
        Projectile.penetrate = -1;
        Projectile.timeLeft = Life;
        Projectile.usesLocalNPCImmunity = true;
        Projectile.localNPCHitCooldown = -1;
    }
    public override bool ShouldUpdatePosition() => false;
    public override void AI()
    {
        if (!Main.dedServ && Projectile.localAI[0]++ == 0)
            DragonbloodFx.CoreBurst(Projectile.Center);
    }
    public override bool PreDraw(ref Color lightColor) => false;
}

public sealed class DragonbloodTossBlast : ModProjectile
{
    public override string Texture => "ArknightsMod/Assets/null";
    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 250;
        Projectile.friendly = true;
        Projectile.DamageType = DamageClass.Melee;
        Projectile.tileCollide = false;
        Projectile.penetrate = -1;
        Projectile.timeLeft = 40;
        Projectile.usesLocalNPCImmunity = true;
        Projectile.localNPCHitCooldown = -1;
    }
    public override bool ShouldUpdatePosition() => false;
    public override void AI()
    {
        if (!Main.dedServ && Projectile.localAI[0]++ == 0)
            DragonbloodFx.TossBurst(Projectile.Center);
    }
    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
    {
        if (!ModLoader.TryGetMod("CalamityMod", out var cal)) return;
        foreach (string name in new[] { "BurningBlood", "Laceration" })
            if (cal.TryFind<ModBuff>(name, out var buff)) target.AddBuff(buff.Type, 150);
    }
    public override bool PreDraw(ref Color lightColor) => false;
}
