using System;
using System.IO;
using ArknightsMod.Content.Items.Weapons.Vanguard;
using ArknightsMod.Common.VisualEffects;
using ArknightsMod.Content.Projectiles.Vanguard.Bagpipe;
using ArknightsMod.Players;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.Vanguard.Spears;

// Left-click only. Right-click creates a player-bound lance charge.
public sealed class VanguardSpearHoldout : ModProjectile
{
    public override string Texture => "Terraria/Images/MagicPixel";
    public VanguardSpearKind Kind => (VanguardSpearKind)(int)Projectile.ai[0];
    private int duration = 28, skill, slot, echoTargets;
    private float size = 1, poseProgress;
    private bool accent, configured, soundPlayed;
    private Item boundItem;
    private Vector2 grip, tip;
    private bool IsBagpipe => Kind == VanguardSpearKind.Bagpipe;
    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 12;
        Projectile.friendly = true; Projectile.DamageType = DamageClass.Melee;
        Projectile.tileCollide = false; Projectile.ignoreWater = true; Projectile.penetrate = -1;
        Projectile.ownerHitCheck = true; Projectile.timeLeft = 150; Projectile.netImportant = true;
        Projectile.usesLocalNPCImmunity = true; Projectile.localNPCHitCooldown = -1;
    }
    public void Configure(Player player, Item item, int activeSkill, bool accented)
    {
        skill = activeSkill; accent = accented; slot = player.selectedItem; boundItem = item;
        size = Math.Clamp(player.GetAdjustedItemScale(item), .65f, 1.6f);
        if (Kind == VanguardSpearKind.Grani && skill == 2) size *= .85f;
        if (Kind == VanguardSpearKind.WildMane && skill == 2) size *= 1.2f;
        duration = VanguardSpearRules.ThrustDuration(Kind, skill,
            player.GetTotalAttackSpeed(DamageClass.Melee) * 28f / Math.Max(1, item.useTime));
        configured = true;
    }
    public override void SendExtraAI(BinaryWriter writer)
    {
        writer.Write(configured); writer.Write((byte)skill); writer.Write((short)duration);
        writer.Write((short)slot); writer.Write(size); writer.Write(accent);
    }
    public override void ReceiveExtraAI(BinaryReader reader)
    {
        configured = reader.ReadBoolean(); skill = Math.Clamp((int)reader.ReadByte(), 0, 3);
        duration = Math.Clamp((int)reader.ReadInt16(), 11, 55); slot = reader.ReadInt16();
        float received = reader.ReadSingle(); size = float.IsFinite(received) ? Math.Clamp(received, .5f, 1.92f) : 1;
        accent = reader.ReadBoolean();
    }
    public override bool ShouldUpdatePosition() => false;
    public override bool? CanDamage() => configured && (IsBagpipe ? VanguardSpearRules.BagpipeStrikeActive(poseProgress)
        : VanguardSpearRules.Active(poseProgress)) ? null : false;
    public override void AI()
    {
        Player owner = Main.player[Projectile.owner];
        if (!VanguardSpearRules.ValidKind((int)Kind) || !owner.active || owner.dead || owner.CCed || owner.noItems
            || owner.HeldItem.ModItem is not VanguardSpearWeapon weapon || weapon.Kind != Kind)
        { Projectile.Kill(); return; }
        if (!configured) return;
        if (Projectile.owner == Main.myPlayer && (owner.selectedItem != slot || boundItem != null && !ReferenceEquals(boundItem, owner.HeldItem)))
        { Projectile.Kill(); return; }
        Vector2 direction = Projectile.velocity.SafeNormalize(Vector2.UnitX * owner.direction);
        Projectile.Center = owner.MountedCenter; Projectile.direction = direction.X < 0 ? -1 : 1;
        owner.ChangeDir(Projectile.direction);
        poseProgress = Projectile.ai[2] / duration;
        MeleePose(owner, poseProgress, out grip, out tip, out _, out var stretch, out float armRotation);
        if (VanguardSpearVfx.Classic(Kind))
        {
            owner.itemTime = 2;
            if (owner.itemAnimation <= 1) owner.itemAnimation = 2;
        }
        else
        {
            owner.heldProj = Projectile.whoAmI;
            owner.itemTime = owner.itemAnimation = 2;
            owner.itemRotation = (direction * owner.direction).ToRotation();
            owner.SetCompositeArmFront(true, stretch, armRotation);
        }
        bool release = IsBagpipe ? poseProgress >= VanguardSpearRules.BagpipeVentProgress : VanguardSpearRules.Active(poseProgress);
        if (release && !soundPlayed)
        {
            soundPlayed = true;
            if (!Main.dedServ) SoundEngine.PlaySound(SoundID.Item1 with { Volume = .45f, Pitch = -.1f }, grip);
            if (!Main.dedServ && Kind is (VanguardSpearKind.Grani or VanguardSpearKind.Vigna))
                OperatorDust.Scatter(tip, Kind == VanguardSpearKind.Grani ? DustID.IceTorch : DustID.Torch, 4);
            if (IsBagpipe && !Main.dedServ)
            {
                if (global::ArknightsMod.Content.OperatorSupport.OperatorWeaponRuntime.Performance(Projectile.owner)==null)
                    BagpipeVfx.Thrust(tip, direction, skill);
                SoundEngine.PlaySound(SoundID.Item40 with { Volume = .3f, Pitch = .1f, MaxInstances = 4 }, tip);
            }
        }
        if (IsBagpipe && skill == 1 && VanguardSpearRules.BagpipeStrikeActive(poseProgress) && !Main.dedServ)
            OperatorReworkVfx.Spawn(RfxKind.Bloom, tip, Vector2.Zero, new Vector2(18), BagpipeVfx.Flame * .7f, 8);
        if (++Projectile.ai[2] >= duration) Projectile.Kill();
    }
    private void MeleePose(Player owner, float progress, out Vector2 artAnchor, out Vector2 head, out Vector2 hand,
        out Player.CompositeArmStretchAmount stretch, out float armRotation)
    {
        Vector2 direction = Projectile.velocity.SafeNormalize(Vector2.UnitX * owner.direction);
        float extension = IsBagpipe ? VanguardSpearRules.BagpipeExtension(progress)
            : VanguardSpearRules.ThrustExtension(progress * duration, duration);
        if (Kind is VanguardSpearKind.Grani or VanguardSpearKind.Vigna)
            extension = MathHelper.SmoothStep(0, 1, MathHelper.Clamp((extension - .14f) / .73f, 0, 1));
        stretch = extension switch
        {
            < .23f => Player.CompositeArmStretchAmount.None,
            < .51f => Player.CompositeArmStretchAmount.Quarter,
            < .83f => Player.CompositeArmStretchAmount.ThreeQuarters,
            _ => Player.CompositeArmStretchAmount.Full
        };
        float brace = (IsBagpipe ? .20f : .38f) * (1f - extension);
        armRotation = owner.gravDir * direction.ToRotation() + brace * owner.direction - MathHelper.PiOver2;
        hand = owner.GetFrontHandPosition(stretch, armRotation);
        float artLength = VanguardSpearRules.Length(Kind) * size;
        // Match Vigna/Wild Mane's thrust stroke without resizing Bagpipe's longer sprite.
        float strokeLength = (IsBagpipe ? VanguardSpearRules.Length(VanguardSpearKind.Vigna) * size : artLength);
        VanguardSpearRules.SlideShaft(hand, direction, extension, strokeLength, out artAnchor, out head);
        if (Kind is VanguardSpearKind.Grani or VanguardSpearKind.Vigna)
        {
            float shift = MathHelper.Lerp(-.09f, .045f, extension) * artLength;
            artAnchor += direction * shift;
            head += direction * shift;
        }
        if (IsBagpipe) artAnchor = head - direction * (artLength * .78f);
    }
    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
    {
        if (CanDamage() == false) return false;
        Player owner = Main.player[Projectile.owner];
        for (int i = 0; i <= 4; i++)
        {
            float p = Math.Max(.2f, poseProgress - i / (4f * duration));
            if (IsBagpipe && !VanguardSpearRules.BagpipeStrikeActive(p)) break;
            MeleePose(owner, p, out _, out Vector2 b, out Vector2 a, out _, out _);
            float point = 0;
            if (Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(), targetHitbox.Size(), a, b, 12 * size, ref point)) return true;
        }
        return false;
    }
    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
    {
        if (target.friendly || target.immortal || damageDone <= 0) return;
        Vector2 impact = target.Hitbox.ClosestPointInRect(tip);
        if (!IsBagpipe || global::ArknightsMod.Content.OperatorSupport.OperatorWeaponRuntime.Performance(Projectile.owner) == null)
            VanguardSpearVfx.Impact(impact, (tip - grip).SafeNormalize(Vector2.UnitX), Kind, false);
        if (Projectile.owner != Main.myPlayer) return;
        VanguardSpearSpark.Release(Projectile, target.Center, Kind, false);
        if (Kind == VanguardSpearKind.Bagpipe && skill is 2 or 3 && echoTargets++ < 6)
        {
            int echoes = skill == 3 ? 2 : 1;
            // S3 Burst Fire reads as three shots ~6 ticks apart (was 4/8); S2 keeps its 4-tick extra hit.
            for (int i = 0; i < echoes; i++)
            {
                Projectile follow = Projectile.NewProjectileDirect(Projectile.GetSource_FromThis(), impact, Vector2.Zero,
                    ModContent.ProjectileType<VanguardFollowupStrike>(), Projectile.damage, Projectile.knockBack,
                    Projectile.owner, target.whoAmI, skill == 3 ? 6 + i * 6 : 4, target.type);
                follow.CritChance = Projectile.CritChance;
            }
        }
    }
    public override bool PreDraw(ref Color lightColor)
    {
        if (configured)
        {
            // Vanilla applies the owner's graphical step-up offset to a held projectile.
            // The shader uses world positions, so carry the same visual offset to its endpoints.
            Vector2 gfxOffset = new(0f, Projectile.gfxOffY);
            VanguardSpearVfx.DrawSpear(grip + gfxOffset, tip + gfxOffset, Kind, lightColor, accent);
            if (Kind is VanguardSpearKind.Grani or VanguardSpearKind.Vigna)
            {
                Vector2 axis = (tip - grip).SafeNormalize(Vector2.UnitX);
                Color tint = Kind == VanguardSpearKind.Grani ? new Color(76, 204, 252) : new Color(255, 113, 125);
                float progress = MathHelper.Clamp(Projectile.ai[2] / Math.Max(1f, duration), 0, 1);
                OperatorStroke.Prism(tip + gfxOffset - axis * 38, tip + gfxOffset + axis * 7,
                    tint, 5, MathF.Sin(progress * MathHelper.Pi) * .87f);
            }
        }
        return false;
    }
}
