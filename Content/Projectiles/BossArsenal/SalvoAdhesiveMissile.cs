using System;
using System.IO;
using ArknightsMod.Content.Projectiles.Guard.Reaper.Phoenix;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.BossArsenal;

// Gameplay reference: Calamity's AcidRocket/SulphuricAcidCannonExplosion,
// Azafure, LLC, https://github.com/CalamityTeam/CalamityModPublic.
// Rendering is the same rocket, Phoenix effect profile and orange blast used by AACT's left click.
public sealed class SalvoAdhesiveMissile : ModProjectile
{
    internal const int BaseUpdates = 3, FuseUpdates = 200, WarningUpdates = 40;
    internal const int FlightLife = 600;
    internal const float SearchDistance = 720f, LaunchSpeed = 16f;
    private const float AactStrength = .70f;
    private int fuse = FuseUpdates;
    private short targetNetId;
    private uint ownerTargetGeneration;
    private Vector2 direction;
    private bool detonated;
    private PhoenixMotionFx fx;
    private bool Attached => Projectile.ai[0] > 0f;
    private Vector2 Offset => new(Projectile.ai[1], Projectile.ai[2]);

    public override string Texture => "Terraria/Images/MagicPixel";

    public override void SetStaticDefaults()
    {
        ProjectileID.Sets.TrailCacheLength[Type] = 18;
        ProjectileID.Sets.TrailingMode[Type] = 2;
        ProjectileID.Sets.CultistIsResistantTo[Type] = true;
    }
    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 36;
        Projectile.friendly = true;
        Projectile.DamageType = DamageClass.Ranged;
        Projectile.ignoreWater = true;
        Projectile.tileCollide = false;
        Projectile.penetrate = -1;
        Projectile.MaxUpdates = BaseUpdates;
        Projectile.timeLeft = FlightLife;
        Projectile.usesLocalNPCImmunity = true;
        Projectile.localNPCHitCooldown = BaseUpdates * 11;
    }

    internal static int ContactDamage(int damage) => Math.Max(1, (int)(damage * AactStrength));
    internal static Vector2 Guide(Vector2 velocity, Vector2 destinationDelta, int updates)
    {
        float inertia = updates * 20f;
        return (velocity * inertia + destinationDelta.SafeNormalize(Vector2.UnitY) * LaunchSpeed) / (inertia + 1f);
    }
    internal static Vector2 AttachmentOffset(Vector2 missile, Vector2 target, Vector2 forward) =>
        missile - target + forward * 8f;

    public override bool ShouldUpdatePosition() => !Attached;
    public override bool? CanDamage() => Attached ? false : null;
    public override bool? CanHitNPC(NPC target) => Attached ? false : null;

    public override void AI()
    {
        if (Attached)
        {
            Projectile.velocity = Vector2.Zero;
            int id = (int)Projectile.ai[0] - 1;
            NPC target = Main.npc.IndexInRange(id) ? Main.npc[id] : null;
            if (target is { active: true, life: > 0 } && target.netID == targetNetId
                && (Projectile.owner != Main.myPlayer || target.GetGlobalNPC<SalvoAttachmentGeneration>().Value == ownerTargetGeneration))
                Projectile.Center = target.Center + Offset;
            else if (Projectile.owner == Main.myPlayer)
            {
                Projectile.Kill();
                return;
            }
            if (--fuse == WarningUpdates && !Main.dedServ)
                SoundEngine.PlaySound(SoundID.Item92 with { Volume = .40f, PitchVariance = .20f }, Projectile.Center);
            if (fuse <= 0 && Projectile.owner == Main.myPlayer)
            {
                Projectile.Kill();
                return;
            }
        }
        else
        {
            NPC selected = null;
            float closest = 25000f;
            foreach (NPC npc in Main.ActiveNPCs)
            {
                float extra = npc.width / 2 + npc.height / 2;
                float distance = Vector2.Distance(npc.Center, Projectile.Center);
                if (!npc.CanBeChasedBy(Projectile) || distance > SearchDistance + extra || distance >= closest)
                    continue;
                closest = distance;
                selected = npc;
            }
            int updates = Projectile.MaxUpdates;
            Projectile.MaxUpdates = BaseUpdates + (selected != null ? 1 : 0);
            if (selected != null)
                Projectile.velocity = Guide(Projectile.velocity, selected.Center - Projectile.Center, updates);
            direction = Projectile.velocity.SafeNormalize(Vector2.UnitX);
        }

        Projectile.rotation = direction.ToRotation();
        if (Main.dedServ) return;
        if (fx == null)
        {
            var style = PhoenixFx.Original();
            style.Opacity = static () => .7f;
            style.SuppressShake = true;
            fx = new PhoenixMotionFx(36, Projectile, style, () => direction);
            fx.Activate("actor.player.weapon.36.activation");
        }
        Lighting.AddLight(Projectile.Center, BossArsenalFx.Tint(1).ToVector3() * .28f);
    }

    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
    {
        if (Attached || Projectile.owner != Main.myPlayer) return;
        direction = Projectile.velocity.SafeNormalize(Vector2.UnitX);
        Vector2 relative = AttachmentOffset(Projectile.Center, target.Center, direction);
        Projectile.ai[0] = target.whoAmI + 1f;
        Projectile.ai[1] = relative.X;
        Projectile.ai[2] = relative.Y;
        targetNetId = (short)target.netID;
        ownerTargetGeneration = target.GetGlobalNPC<SalvoAttachmentGeneration>().Value;
        Projectile.velocity = Vector2.Zero;
        Projectile.netUpdate = true;
    }

    public override void SendExtraAI(BinaryWriter writer)
    {
        writer.Write((short)fuse);
        writer.Write(targetNetId);
        writer.Write(direction.ToRotation());
        writer.Write((byte)Projectile.MaxUpdates);
    }

    public override void ReceiveExtraAI(BinaryReader reader)
    {
        fuse = reader.ReadInt16();
        targetNetId = reader.ReadInt16();
        direction = reader.ReadSingle().ToRotationVector2();
        Projectile.MaxUpdates = reader.ReadByte();
    }

    public override bool PreDraw(ref Color lightColor)
    {
        Vector2 actualVelocity = Projectile.velocity;
        if (Attached) Projectile.velocity = direction;
        BossArsenalPolishVisuals.Missile(Projectile);
        Projectile.velocity = actualVelocity;
        return false;
    }

    public override void OnKill(int timeLeft)
    {
        fx?.Stop();
        if (detonated || Projectile.owner != Main.myPlayer) return;
        detonated = true;
        Projectile burst = Projectile.NewProjectileDirect(Projectile.GetSource_Death(), Projectile.Center, Vector2.Zero,
            ModContent.ProjectileType<SalvoAdhesiveBlast>(), SalvoAdhesiveBlast.InitialDamage(Projectile.damage),
            Projectile.knockBack, Projectile.owner);
        burst.CritChance = Projectile.CritChance;
    }
}

public sealed class SalvoAdhesiveBlast : ModProjectile
{
    internal const int Radius = 200, DamageTicks = 20, VisualTicks = 36;
    private int Age => VisualTicks - Projectile.timeLeft;
    public override string Texture => "Terraria/Images/MagicPixel";
    public override void SetDefaults()
    {
        Projectile.width = Radius * 2;
        Projectile.height = 365;
        Projectile.friendly = true;
        Projectile.DamageType = DamageClass.Ranged;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = false;
        Projectile.penetrate = -1;
        Projectile.timeLeft = VisualTicks;
        Projectile.usesLocalNPCImmunity = true;
        Projectile.localNPCHitCooldown = -1;
    }

    public override bool ShouldUpdatePosition() => false;
    public override bool? CanDamage() => Age < DamageTicks ? null : false;
    internal static int InitialDamage(int damage) => Math.Max(1, 2 * damage);
    internal static int FollowingDamage(int damage) => Math.Max(1, (int)(damage * .8f));
    internal static bool InBlast(Vector2 center, Rectangle target) =>
        Vector2.DistanceSquared(center, target.ClosestPointInRect(center)) <= Radius * Radius;

    public override bool? Colliding(Rectangle proj, Rectangle target) => InBlast(Projectile.Center, target);
    public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers)
    {
        if (Projectile.numHits > 0) Projectile.damage = FollowingDamage(Projectile.damage);
    }
    public override void AI()
    {
        if (Main.dedServ || Projectile.localAI[0]++ != 0) return;
        SoundEngine.PlaySound(SoundID.Item14, Projectile.Center);
        SalvoExplosionVisuals.Burst(Projectile.Center);
    }
    public override bool PreDraw(ref Color lightColor)
    {
        // Preserve the same screen-space effect, including its radius and duration, independent of hitbox.
        SalvoExplosionVisuals.Draw(Projectile.Center, Projectile.localAI[0] / 36f, 280f, Projectile.identity);
        return false;
    }
}

// A dead NPC's array slot may be reused for another NPC of the same net type.
// The projectile owner keeps this local token; spectators receive only the actual attachment state.
public sealed class SalvoAttachmentGeneration : GlobalNPC
{
    private static uint sequence;
    public override bool InstancePerEntity => true;
    internal uint Value { get; private set; }
    public override void OnSpawn(NPC npc, IEntitySource source) => Value = ++sequence;
}
