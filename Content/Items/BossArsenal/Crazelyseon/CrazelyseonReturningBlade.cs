using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Items.BossArsenal.Crazelyseon;

public sealed class CrazelyseonReturningBlade : ModProjectile
{
    private const int Life = 56;
    private const int StaggerTicks = 2;
    private const int FanTicks = 9;
    private const int TurnTicks = 7;
    private const int ThrustTicks = 9;
    private const int ReturnTicks = 12;
    private const int ThrustStart = FanTicks + TurnTicks;
    private const int ReturnStart = ThrustStart + ThrustTicks;
    private const float TargetRadius = 152f;
    private const float MaxTrackingAdjustment = .40f;
    private const float MaxTrackingOffset = TargetRadius + 32f;

    private bool initialized, committed, struck, previousWasThrust, thrusting;
    private Vector2 anchor, click, previous, fanOffset, thrustFrom, thrustTo;
    private float rotation;

    public override string Texture => CrazelyseonLootWeapon.AssetRoot + "CrazelyseonSplitEdge";
    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 20;
        Projectile.friendly = true;
        Projectile.DamageType = DamageClass.Melee;
        Projectile.penetrate = -1; // The blade must still visibly return after hitting.
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.timeLeft = Life;
        Projectile.usesLocalNPCImmunity = true;
        Projectile.localNPCHitCooldown = -1;
    }

    internal static int Encode(int target, int blade) => (target + 1) * CrazelyseonReaverPlayer.BladeCount + blade;
    internal bool Launched { get; private set; }
    internal int Blade => (int)Projectile.ai[2] % CrazelyseonReaverPlayer.BladeCount;
    private int Target => (int)Projectile.ai[2] / CrazelyseonReaverPlayer.BladeCount - 1;
    private int Age => Life - Projectile.timeLeft - Blade * StaggerTicks;
    private bool InThrust => thrusting;
    private Player Owner => Main.player[Projectile.owner];
    private bool IsShattered => Owner.GetModPlayer<CrazelyseonReaverPlayer>().Locked;

    internal static int PickTarget(Vector2 at)
    {
        int result = -1;
        float best = TargetRadius * TargetRadius;
        foreach (NPC npc in Main.ActiveNPCs)
        {
            if (!npc.CanBeChasedBy()) continue;
            float distance = Vector2.DistanceSquared(npc.Hitbox.ClosestPointInRect(at), at);
            if (distance >= best) continue;
            best = distance;
            result = npc.whoAmI;
        }
        return result;
    }

    public override bool ShouldUpdatePosition() => false;
    public override bool? CanDamage() => InThrust && !struck && !IsShattered ? null : false;
    public override bool? CanHitNPC(NPC target) => InThrust && !struck && !IsShattered ? null : false;
    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
    {
        struck = true;
        CrazelyseonGnawingRRVisualSystem.Shadow(Projectile.Center, (Projectile.Center - previous) * .08f, true);
    }

    private Vector2 AimPoint(Vector2 from)
    {
        Vector2 target = click;
        int index = Target;
        if ((uint)index >= Main.maxNPCs || !Main.npc[index].CanBeChasedBy() ||
            Vector2.DistanceSquared(Main.npc[index].Hitbox.ClosestPointInRect(click), click) > MaxTrackingOffset * MaxTrackingOffset)
            index = PickTarget(click);
        if ((uint)index < Main.maxNPCs && Main.npc[index].CanBeChasedBy())
        {
            NPC npc = Main.npc[index];
            Vector2 lead = npc.velocity * 6f;
            if (lead.LengthSquared() > 29f * 29f) lead = lead.SafeNormalize(Vector2.Zero) * 29f;
            Vector2 tracked = Vector2.Lerp(npc.Hitbox.ClosestPointInRect(click), npc.Center, .32f) + lead;
            Vector2 delta = tracked - click;
            if (delta.LengthSquared() > MaxTrackingOffset * MaxTrackingOffset)
                tracked = click + delta.SafeNormalize(Vector2.Zero) * MaxTrackingOffset;
            Vector2 baseline = (click - from).SafeNormalize(-fanOffset.SafeNormalize(Vector2.UnitX));
            Vector2 desired = tracked - from;
            float difference = MathHelper.WrapAngle(desired.ToRotation() - baseline.ToRotation());
            target = from + baseline.RotatedBy(MathHelper.Clamp(difference, -MaxTrackingAdjustment, MaxTrackingAdjustment))
                * Math.Max(desired.Length(), 12f);
        }
        return target;
    }

    public override void AI()
    {
        Player owner = Owner;
        var formation = owner.GetModPlayer<CrazelyseonReaverPlayer>();
        if (!owner.active || owner.dead || formation.Guarding || formation.Locked || Age >= ReturnStart + ReturnTicks)
        {
            Projectile.Kill();
            return;
        }

        if (!initialized)
        {
            initialized = true;
            anchor = Projectile.Center;
            click = new Vector2(Projectile.ai[0], Projectile.ai[1]);
            Vector2 dir = (click - anchor).SafeNormalize(new Vector2(owner.direction, 0f));
            // All seven start from the same cast anchor and cover a full circle.
            float sector = dir.ToRotation() + (Blade + .5f) * MathHelper.TwoPi / CrazelyseonReaverPlayer.BladeCount;
            fanOffset = sector.ToRotationVector2() * (78f + 11f * ((Blade * 2) % 3));
            rotation = sector + MathHelper.PiOver4;
        }

        previous = Projectile.Center;
        thrusting = Age >= ThrustStart && Age < ReturnStart;
        previousWasThrust = Age > ThrustStart && Age < ReturnStart;
        if (Age < 0) return;
        Launched = true;
        if (Age < FanTicks)
        {
            float t = (Age + 1) / (float)FanTicks;
            Vector2 from = owner.MountedCenter + formation.At(Blade).Offset;
            Projectile.Center = Vector2.Lerp(from, anchor + fanOffset, 1f - (1f - t) * (1f - t));
            if (Age == 0) previous = from;
        }
        else if (Age < ThrustStart)
        {
            Projectile.Center = anchor + fanOffset;
            Vector2 toward = AimPoint(Projectile.Center) - Projectile.Center;
            rotation = rotation.AngleLerp(toward.ToRotation() + MathHelper.PiOver4, .53f);
        }
        else if (Age < ReturnStart)
        {
            if (!committed)
            {
                committed = true;
                thrustFrom = anchor + fanOffset;
                Vector2 aim = AimPoint(thrustFrom);
                Vector2 forward = (aim - thrustFrom).SafeNormalize(-fanOffset.SafeNormalize(Vector2.UnitX));
                // Push the tip just through the locked point, then pull back to the player.
                thrustTo = aim + forward * 13f;
                rotation = forward.ToRotation() + MathHelper.PiOver4;
            }

            float t = (Age - ThrustStart + 1) / (float)ThrustTicks;
            Projectile.Center = Vector2.Lerp(thrustFrom, thrustTo, t * (1.16f - .16f * t));
            if (!Main.dedServ && !IsShattered && Age % 2 == 0)
            {
                Dust mote = Dust.NewDustPerfect(Projectile.Center - Projectile.rotation.ToRotationVector2() * 5f,
                    DustID.Shadowflame, (previous - Projectile.Center) * .09f, 135, default, .66f);
                mote.noGravity = true;
            }
        }
        else
        {
            float t = (Age - ReturnStart + 1) / (float)ReturnTicks;
            Vector2 pull = owner.MountedCenter + formation.At(Blade).Offset;
            Projectile.Center = Vector2.Lerp(thrustTo, pull, t * t * (3f - 2f * t));
            rotation = rotation.AngleLerp(formation.At(Blade).Angle, .34f);
        }
        if (!Main.dedServ && Age % 3 == 0)
            CrazelyseonGnawingRRVisualSystem.Shadow(Projectile.Center, (previous - Projectile.Center) * .035f);
        Projectile.rotation = rotation;
    }

    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
    {
        if (!InThrust || struck || IsShattered) return false;
        if (projHitbox.Intersects(targetHitbox)) return true;
        // Swept tests cover the rapid straight stab; they never include an earlier phase.
        float contact = 0f;
        return Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(), targetHitbox.Size(),
                previous, Projectile.Center, 17f, ref contact);
    }

    public override bool PreDraw(ref Color lightColor)
    {
        if (!Launched || IsShattered) return false;
        Texture2D blade = TextureAssets.Projectile[Type].Value;
        Vector2 origin = blade.Size() * .5f;
        Vector2 axis = (Projectile.rotation - MathHelper.PiOver4).ToRotationVector2();
        if ((previous - Projectile.Center).LengthSquared() > 4f)
        {
            CrazelyseonLootFx.Line(previous - axis * 18f, Projectile.Center + axis * 20f, new Color(14, 3, 28) * .85f, InThrust ? 15f : 7f);
            CrazelyseonLootFx.Line(previous - axis * 16f, Projectile.Center + axis * 21f, new Color(179, 89, 255) * .81f, InThrust ? 4f : 1.6f);
        }
        if (previousWasThrust)
            Main.EntitySpriteDraw(blade, previous - Main.screenPosition, null,
                new Color(110, 70, 164) * .38f, Projectile.rotation, origin, .9f, SpriteEffects.None);

        Main.EntitySpriteDraw(blade, Projectile.Center - Main.screenPosition, null, new Color(168, 77, 238, 0) * .72f,
            Projectile.rotation, origin, 1.12f, SpriteEffects.None);
        Color tint = Color.Lerp(lightColor, new Color(229, 199, 255), InThrust ? .73f : .49f);
        Main.EntitySpriteDraw(blade, Projectile.Center - Main.screenPosition, null, tint,
            Projectile.rotation, origin, 1f, SpriteEffects.None);
        return false;
    }
}
