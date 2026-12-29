using System;
using ArknightsMod.Content.Projectiles.Guard.Reaper.Phoenix;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Items.MaterialistArsenal;

// One centered plasma beam, with two independent piercing damage pulses per interval.
public sealed class PlasmaProjectorHoldout : ModProjectile
{
    internal const float Range = 60 * 16, Width = 28;
    internal const int DamageInterval = 8;
    private const float DamagePulseOffset = 11.3f;
    private PhoenixBeamFx beam;
    private ReaperSwarmVisualNode muzzle;
    private ReaperSwarmVisualNode contact;
    private Item boundItem;
    private Vector2 start, end, contactPoint;
    private bool blocked, started;
    private int damageClock;
    private Vector2 Axis => Projectile.velocity.SafeNormalize(Vector2.UnitX);
    public override string LocalizationCategory => "Projectiles.MaterialistArsenal";
    public override string Texture => "ArknightsMod/Content/Items/MaterialistArsenal/PlasmaProjector";
    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 6;
        Projectile.DamageType = DamageClass.Magic;
        Projectile.penetrate = -1; Projectile.timeLeft = 2;
        Projectile.tileCollide = false; Projectile.ignoreWater = true;
        Projectile.netImportant = true;
    }
    public override bool ShouldUpdatePosition() => false;
    public override bool? CanDamage() => false;
    public override void AI()
    {
        Player owner = Main.player[Projectile.owner];
        if (!owner.active || owner.dead || owner.CCed || owner.noItems || owner.silence
            || owner.HeldItem.ModItem is not PlasmaProjector)
        { Projectile.Kill(); return; }
        bool local = Projectile.owner == Main.myPlayer;
        if (local && (!owner.channel || boundItem != null && !ReferenceEquals(boundItem, owner.HeldItem)))
        { Projectile.Kill(); return; }
        boundItem ??= owner.HeldItem;
        // Native item use pays the first interval; only subsequent intervals
        // debit mana here, once on the owning client.
        if (local && ++Projectile.ai[0] >= PlasmaProjector.ManaInterval)
        {
            if (!owner.CheckMana(owner.HeldItem, -1, true)) { Projectile.Kill(); return; }
            Projectile.ai[0] = 0;
            if (Main.netMode == NetmodeID.MultiplayerClient)
                NetMessage.SendData(MessageID.PlayerMana, -1, -1, null, owner.whoAmI);
        }
        if (local)
        {
            Vector2 next = (Main.MouseWorld - owner.MountedCenter).SafeNormalize(Axis);
            if (Vector2.DistanceSquared(next, Projectile.velocity) > .0001f)
            { Projectile.velocity = next; Projectile.netUpdate = true; }
        }
        Vector2 axis = Axis;
        Projectile.rotation = axis.ToRotation();
        owner.ChangeDir(axis.X < 0 ? -1 : 1);
        Projectile.Center = owner.MountedCenter + axis * 18;
        owner.heldProj = Projectile.whoAmI;
        owner.itemTime = owner.itemAnimation = 2;
        owner.itemRotation = (axis * owner.direction).ToRotation();
        owner.SetCompositeArmFront(true, Player.CompositeArmStretchAmount.Full, Projectile.rotation - MathHelper.PiOver2);
        Projectile.timeLeft = 2; owner.manaRegenDelay = owner.maxRegenDelay;
        damageClock = damageClock % DamageInterval + 1;
        Trace(owner);
        if (local && damageClock == 1)
        {
            Vector2 offset = new Vector2(-axis.Y, axis.X) * DamagePulseOffset;
            for (int side = 0; side < 2; side++)
            {
                var pulse = Projectile.NewProjectileDirect(Projectile.GetSource_FromThis(), start + offset * (side == 0 ? -1 : 1), axis,
                    ModContent.ProjectileType<PlasmaProjectorPulse>(), Projectile.damage, Projectile.knockBack,
                    Projectile.owner, 0, Main.rand.Next(1 << 24));
                pulse.CritChance = Projectile.CritChance;
            }
        }
        if (Main.dedServ) return;
        if (!started)
        {
            started = true;
            SoundEngine.PlaySound(SoundID.Item15 with { Volume = .45f, MaxInstances = 2 }, Projectile.Center);
        }
        if (beam == null)
        {
            var style = PhoenixFx.Original();
            beam = new PhoenixBeamFx("projectile.player.75", () => start, () => end,
                () => Projectile.active, Range, style);
            muzzle = ReaperSwarmVisuals.Spawn("actor.player.weapon.75.muzzle", () => start,
                () => Axis, active: () => Projectile.active, style: style);
        }
        beam.Extend();
        if (blocked && contact == null)
            contact = ReaperSwarmVisuals.Spawn("actor.player.weapon.75.impact", () => contactPoint, () => -Axis,
                active: () => Projectile.active && blocked, style: PhoenixFx.Original());
        else if (!blocked) { contact?.Stop(); contact = null; }
    }
    private void Trace(Player owner)
    {
        Vector2 axis = Axis;
        start = owner.MountedCenter + axis * 48;
        end = start + axis * Range;
        blocked = false;
        float closest = Range;
        foreach (NPC npc in Main.ActiveNPCs)
        {
            if (!npc.CanBeChasedBy(Projectile)) continue;
            float distance = 0;
            if (!Collision.CheckAABBvLineCollision(npc.position, npc.Size, start,
                end, Width, ref distance)) continue;
            if (distance <= closest)
            { closest = MathF.Max(0, distance); blocked = true; }
        }
        contactPoint = start + axis * closest;
    }
    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
    {
        float distance = 0;
        return Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(), targetHitbox.Size(), start, end, Width, ref distance);
    }
    public override void OnKill(int timeLeft)
    {
        beam?.Stop();
        muzzle?.Stop();
        contact?.Stop();
    }
    public override bool PreDraw(ref Color lightColor)
    {
        Texture2D texture = TextureAssets.Projectile[Type].Value;
        Main.EntitySpriteDraw(texture, Projectile.Center - Main.screenPosition, null, lightColor,
            Projectile.rotation, texture.Size() * .5f, 1,
            Axis.X < 0 ? SpriteEffects.FlipVertically : SpriteEffects.None);
        return false;
    }
}
