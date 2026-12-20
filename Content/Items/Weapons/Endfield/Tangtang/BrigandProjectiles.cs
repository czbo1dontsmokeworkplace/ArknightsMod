using System;
using System.Collections.Generic;
using System.IO;
using ArknightsMod.Content.Items.Weapons.Endfield.Perlica;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.Graphics.CameraModifiers;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Items.Weapons.Endfield.Tangtang;

public abstract class BrigandAttack : ModProjectile, IEndfieldFx
{
    protected abstract int Lifetime { get; }
    protected int Age => Lifetime - Projectile.timeLeft;
    protected Player Owner => Main.player[Projectile.owner];
    protected bool IsOwner => Projectile.owner == Main.myPlayer;
    protected BrigandPlayer State => Owner.GetModPlayer<BrigandPlayer>();
    private HashSet<int> roots;
    private int savedImmunity;
    private bool awarded;
    public override string Texture => "Terraria/Images/MagicPixel";
    public override string LocalizationCategory => "Projectiles.BrigandsCalling";
    public override void SetStaticDefaults() => ProjectileID.Sets.DrawScreenCheckFluff[Type] = 480;

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 12;
        Projectile.DamageType = DamageClass.Ranged;
        Projectile.friendly = true;
        Projectile.ignoreWater = true;
        Projectile.tileCollide = false;
        Projectile.penetrate = -1;
        Projectile.usesLocalNPCImmunity = true;
        Projectile.localNPCHitCooldown = -1;
        Projectile.timeLeft = Lifetime;
    }

    public override void SendExtraAI(BinaryWriter writer) => writer.Write((ushort)Projectile.timeLeft);
    public override void ReceiveExtraAI(BinaryReader reader) => Projectile.timeLeft = Math.Clamp((int)reader.ReadUInt16(), 1, Lifetime);
    public override bool CanHitPvp(Player target) => false;
    public override bool ShouldUpdatePosition() => false;
    public override bool PreDraw(ref Color lightColor) => false;
    public abstract void DrawEndfieldFx();

    protected static bool Clear(Vector2 at, Rectangle hitbox)
    {
        Vector2 near = Vector2.Clamp(at, hitbox.TopLeft(), hitbox.BottomRight());
        return Vector2.DistanceSquared(at, near) < 2 || Collision.CanHitLine(at, 1, 1, near, 1, 1);
    }

    public override bool? CanHitNPC(NPC target)
    {
        if (roots?.Contains(WandererTargeting.Root(target).whoAmI) == true) return false;
        if (!Projectile.usesLocalNPCImmunity) return null;
        if (target.friendly || target.townNPC || target.dontTakeDamage || !Clear(Projectile.Center, target.Hitbox)) return false;
        // A local pulse must still land when an unrelated hit started a shared cooldown.
        if (Projectile.owner < Main.maxPlayers && target.immune[Projectile.owner] > 0)
            return Owner.CanNPCBeHitByPlayerOrPlayerProjectile(target, Projectile);
        return null;
    }

    public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers)
    {
        if (Projectile.usesLocalNPCImmunity) savedImmunity = target.immune[Projectile.owner];
    }

    protected void NextPulse()
    {
        roots?.Clear();
        Array.Clear(Projectile.localNPCImmunity);
    }

    protected bool Register(NPC target, int charge)
    {
        if (savedImmunity > 0)
            target.immune[Projectile.owner] = Math.Max(target.immune[Projectile.owner], savedImmunity);
        NPC root = WandererTargeting.Root(target);
        if (!(roots ??= []).Add(root.whoAmI) || !IsOwner || root.type == NPCID.TargetDummy ||
            root.SpawnedFromStatue || root.lifeMax <= 5 || !Owner.active || Owner.dead) return false;
        if (charge > 0 && !awarded)
        {
            awarded = true;
            State.Gain(charge);
        }
        return true;
    }

    protected void Play(SoundStyle sound, float volume, float pitch)
    {
        if (!Main.dedServ) SoundEngine.PlaySound(sound with
            { Volume = volume, Pitch = pitch, PitchVariance = .07f, MaxInstances = 4 }, Projectile.Center);
    }

    protected void Slow(float radius, float factor)
    {
        if (Main.netMode == NetmodeID.MultiplayerClient) return;
        foreach (NPC npc in Main.ActiveNPCs)
        {
            if (npc.boss || npc.realLife >= 0 || npc.knockBackResist <= 0 || !npc.CanBeChasedBy() ||
                !npc.WithinRange(Projectile.Center, radius) || !Clear(Projectile.Center, npc.Hitbox)) continue;
            npc.velocity *= factor;
            if (Main.netMode == NetmodeID.Server && Age % 15 == 0) npc.netUpdate = true;
        }
    }
}

public sealed class BrigandRound : BrigandAttack
{
    internal const int Breaker = 5;
    protected override int Lifetime => 144;
    private int Beat => (int)Projectile.ai[0];
    private Vector2 start, muzzle;
    private float distance;
    public override void SetDefaults()
    {
        base.SetDefaults();
        Projectile.tileCollide = true;
        Projectile.penetrate = 1;
        Projectile.usesLocalNPCImmunity = false;
        Projectile.extraUpdates = 1;
    }
    public override bool ShouldUpdatePosition() => true;
    public override void AI()
    {
        start = Projectile.Center;
        if (Age == 0)
        {
            muzzle = start;
            Play(EndfieldSound.TideShot, Beat >= 4 ? .67f : .48f, Beat >= 4 ? -.19f : .055f * Beat);
        }
        else distance += Projectile.velocity.Length();
        if (Beat == Breaker && distance >= Projectile.ai[1])
        {
            Projectile.velocity = Vector2.Zero;
            Projectile.Kill();
            return;
        }
        if (!Main.dedServ && Projectile.numUpdates == 0) Lighting.AddLight(start, .03f, .27f, .23f);
    }

    public override bool? Colliding(Rectangle projHitbox, Rectangle box)
    {
        Vector2 from = start;
        if (Age == 0 && IsOwner && Vector2.DistanceSquared(muzzle, Owner.MountedCenter) < 60 * 60 &&
            Collision.CanHitLine(Owner.MountedCenter, 1, 1, muzzle, 1, 1)) from = Owner.MountedCenter;
        float travel = 0;
        return box.Intersects(projHitbox) || Collision.CheckAABBvLineCollision(
            box.TopLeft(), box.Size(), from, Projectile.Center, Beat >= 4 ? 20f : 12f, ref travel);
    }

    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
    {
        if (!Register(target, Beat >= 4 ? 8 : 4)) return;
        if (Beat >= 4) EndfieldCombat.AddStagger(target, 12);
        if (Beat != Breaker && Owner.HeldItem.ModItem is BrigandsCalling && State.Combo.CanPulse &&
            BrigandVortex.Plant(Projectile))
            State.Combo.Pulse(120);
    }

    public override void OnKill(int timeLeft)
    {
        if (Beat == Breaker && IsOwner && Owner.active && !Owner.dead)
            BrigandSpout.Cast(Projectile, Projectile.Center);
        if (Main.dedServ || timeLeft <= 0) return;
        for (int i = 0; i < (Beat >= 4 ? 11 : 5); i++)
        {
            var d = Dust.NewDustPerfect(Projectile.Center, DustID.Water,
                (i * 2.4f).ToRotationVector2() * (2 + i % 4) - Vector2.UnitY * 1.8f, 65, BrigandVisuals.Jade, 1.25f);
            d.noGravity = i % 3 == 0;
        }
    }

    public override void DrawEndfieldFx() => BrigandVisuals.Round(Projectile.Center,
        Projectile.velocity.SafeNormalize(Vector2.UnitX), Math.Min(188, distance), Beat, Age);
}

public sealed class BrigandVortex : BrigandAttack
{
    protected override int Lifetime => 480;
    public override bool? CanDamage() => false;
    public override void SetDefaults()
    {
        base.SetDefaults();
        Projectile.friendly = false;
        Projectile.netImportant = true;
    }

    internal static bool Plant(Projectile shot)
    {
        Projectile oldest = null;
        int count = 0;
        foreach (Projectile p in Main.ActiveProjectiles)
        {
            if (p.owner != shot.owner || p.ModProjectile is not BrigandVortex) continue;
            count++;
            if (oldest == null || oldest.timeLeft > p.timeLeft) oldest = p;
        }
        int id = Projectile.NewProjectile(shot.GetSource_FromThis(), shot.Center, Vector2.Zero,
            ModContent.ProjectileType<BrigandVortex>(), 0, 0, shot.owner);
        if (!Main.projectile.IndexInRange(id)) return false;
        if (count >= 2) oldest?.Kill();
        return true;
    }

    internal static void Release(Projectile shot)
    {
        foreach (Projectile p in Main.ActiveProjectiles)
            if (p.owner == shot.owner && p.ModProjectile is BrigandVortex &&
                Vector2.DistanceSquared(shot.Center, p.Center) <= 620 * 620 &&
                Collision.CanHitLine(shot.Center, 1, 1, p.Center, 1, 1) && BrigandSpout.Cast(shot, p.Center))
                p.Kill();
    }

    public override void AI()
    {
        if (!Owner.active || Owner.dead) Projectile.Kill();
        else if (Age % 5 == 0) Slow(92, .75f);
    }
    public override void DrawEndfieldFx() => BrigandVisuals.Vortex(Projectile.Center, Age, Projectile.timeLeft, Projectile.identity);
}

public sealed class BrigandSpout : BrigandAttack
{
    protected override int Lifetime => 74;
    internal static bool Cast(Projectile source, Vector2 center)
    {
        int id = Projectile.NewProjectile(source.GetSource_FromThis(), center, Vector2.Zero,
            ModContent.ProjectileType<BrigandSpout>(), Math.Max(1, (int)(source.damage * .65f)), 1f, source.owner);
        if (!Main.projectile.IndexInRange(id)) return false;
        Main.projectile[id].CritChance = source.CritChance;
        Main.projectile[id].ArmorPenetration = source.ArmorPenetration;
        return true;
    }
    public override bool? CanDamage() => Age is >= 8 and <= 52 && (Age - 8) % 14 < 3 ? null : false;
    public override bool? Colliding(Rectangle projHitbox, Rectangle box)
    {
        Vector2 mid = Projectile.Center - Vector2.UnitY * 54;
        Vector2 v = (Vector2.Clamp(mid, box.TopLeft(), box.BottomRight()) - mid) / new Vector2(65, 96);
        return v.LengthSquared() <= 1;
    }
    public override void AI()
    {
        if (Age == 8) Play(EndfieldSound.TideWave, .6f, .13f);
        if (Age is >= 8 and <= 50 && (Age - 8) % 14 == 0) NextPulse();
        if (!Main.dedServ) Lighting.AddLight(Projectile.Center, .03f, .3f, .34f);
    }
    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
    {
        if (Register(target, 6) && Age < 11) EndfieldCombat.AddStagger(target, 6);
        target.AddBuff(BuffID.Frostburn, 90);
    }
    public override void DrawEndfieldFx() => BrigandVisuals.Spout(Projectile.Center, Age, Projectile.identity);
}

public sealed class BrigandFlood : BrigandAttack
{
    internal const int Duration = 141;
    internal const int Impact = 96;
    internal const int Radius = 238;
    protected override int Lifetime => Duration;
    public override bool? CanDamage() => Age >= Impact && Age < Impact + 4 ? null : false;
    public override bool? Colliding(Rectangle projHitbox, Rectangle box) =>
        Vector2.DistanceSquared(Projectile.Center, Vector2.Clamp(Projectile.Center, box.TopLeft(), box.BottomRight())) <= Radius * Radius;

    public override void AI()
    {
        if (Age == 0) Play(EndfieldSound.TideEye, .78f, -.12f);
        if (Age < Impact && Age % 3 == 0) Slow(Radius, .38f);
        if (Age == Impact)
        {
            Play(EndfieldSound.TideWave, .96f, -.32f);
            if (!Main.dedServ && Main.instance != null)
                Main.instance.CameraModifiers.Add(new PunchCameraModifier(Projectile.Center, -Vector2.UnitY,
                    5f, 4f, 12, 670f, "BrigandFlood"));
        }
        if (!Main.dedServ)
            Lighting.AddLight(Projectile.Center, new Vector3(.19f, .47f, .41f) * Math.Clamp(Projectile.timeLeft / 45f, 0, 1));
    }
    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
    {
        if (Register(target, 0)) EndfieldCombat.AddStagger(target, 28);
        target.AddBuff(BuffID.Frostburn, 180);
    }
    public override void DrawEndfieldFx() => BrigandVisuals.Flood(Projectile.Center, Age, Projectile.identity);
}
