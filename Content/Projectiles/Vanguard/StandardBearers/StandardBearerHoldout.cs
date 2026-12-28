using System;
using ArknightsMod.Content.Items.Weapons.Vanguard.StandardBearers;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.Vanguard.StandardBearers;

public sealed class StandardBearerHoldout : ModProjectile
{
    public override string Texture => StandardBearerWeapon.FlagFolder + nameof(MyrtleStandard);
    public bool Idle => Projectile.ai[1] < 0;
    private Vector2 grip, tip;
    public static StandardBearerHoldout Find(Player player)
    {
        foreach (Projectile p in Main.ActiveProjectiles)
            if (p.owner == player.whoAmI && p.ModProjectile is StandardBearerHoldout held) return held;
        return null;
    }
    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 12;
        Projectile.friendly = true; Projectile.DamageType = DamageClass.Summon;
        Projectile.tileCollide = false; Projectile.ignoreWater = true; Projectile.penetrate = -1;
        Projectile.ownerHitCheck = true; Projectile.netImportant = true;
        Projectile.usesLocalNPCImmunity = true; Projectile.localNPCHitCooldown = -1;
    }
    public void Thrust(float angle)
    {
        if (!Idle) return;
        Projectile.ai[1] = 0; Projectile.ai[2] = angle;
        Array.Clear(Projectile.localNPCImmunity);
        Projectile.netUpdate = true;
    }
    public override bool ShouldUpdatePosition() => false;
    public override bool? CanDamage() => !Idle && StandardBearerRules.CanStrike(Projectile.ai[1] / StandardBearerRules.AttackDuration)
        && !StandardBearerPlayer.IsPhased(Main.player[Projectile.owner]) ? null : false;
    public override void AI()
    {
        Player owner = Main.player[Projectile.owner];
        if (!owner.active || owner.dead || ((owner.CCed || owner.noItems) && !StandardBearerPlayer.IsPhased(owner))
            || owner.HeldItem.ModItem is not StandardBearerWeapon weapon || (int)weapon.Kind != (int)Projectile.ai[0])
        { Projectile.Kill(); return; }
        Projectile.timeLeft = 2;
        if (StandardBearerPlayer.IsPhased(owner)) Projectile.ai[1] = -1;
        float progress = Idle ? 0 : Projectile.ai[1] / StandardBearerRules.AttackDuration;
        StandardBearerRules.Pose(progress, Projectile.ai[2], owner.gravDir, out float angle, out float extension);
        // The kite has a short reel, not a long shaft. Keep the rear rim in
        // the palm at full extension. The tip still drives collision and VFX.
        if (weapon.Kind == StandardBearerKind.Wanqing)
        {
            extension *= .5f;
            float restWeight = 1 - MathHelper.SmoothStep(0, 1, Math.Clamp(Math.Min(progress, 1 - progress) / .3f, 0, 1));
            angle += .18f * owner.direction * owner.gravDir * restWeight;
        }
        Vector2 aim = angle.ToRotationVector2();
        float restArm = new Vector2(owner.direction, -.65f * owner.gravDir).ToRotation();
        float arm = restArm + MathHelper.WrapAngle(angle - restArm) * MathHelper.SmoothStep(0, 1,
            MathHelper.Clamp(Math.Min(progress, 1 - progress) / .3f, 0, 1)) - MathHelper.PiOver2;
        owner.SetCompositeArmFront(true, Player.CompositeArmStretchAmount.Full, arm);
        // The pole slides through the hand during extension. Hit and wave share the painted tip.
        grip = owner.GetFrontHandPosition(Player.CompositeArmStretchAmount.Full, arm) + aim * extension;
        var pole = StandardBearerRules.Pole(weapon.Kind);
        Projectile.scale = owner.HeldItem.scale;
        tip = grip + aim * (Vector2.Distance(pole.Grip, pole.Head) * Projectile.scale);
        Projectile.Center = grip; Projectile.rotation = angle;
        Projectile.damage = owner.GetWeaponDamage(owner.HeldItem);
        owner.heldProj = Projectile.whoAmI;

        if (!Idle)
        {
            if (Projectile.ai[1] == StandardBearerRules.ThrustSoundFrame && !Main.dedServ) SoundEngine.PlaySound(SoundID.Item1 with { Volume = .3f }, grip);
            // One sheet at full extension; only the owning client creates the synced projectile.
            if (Projectile.ai[1] == StandardBearerRules.CrescentFrame && Projectile.owner == Main.myPlayer)
                Projectile.NewProjectile(Projectile.GetSource_FromThis(), tip, aim * StandardBearerRules.WaveSpeed,
                    ModContent.ProjectileType<StandardBearerCrescent>(), Projectile.damage, Projectile.knockBack,
                    Projectile.owner, (int)weapon.Kind, Projectile.identity);
            if (++Projectile.ai[1] >= StandardBearerRules.AttackFrames)
            { Projectile.ai[1] = -1; if (Projectile.owner == Main.myPlayer) Projectile.netUpdate = true; }
        }
    }
    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
    {
        if (CanDamage() == false) return false;
        float point = 0;
        return Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(), targetHitbox.Size(),
            Vector2.Lerp(grip, tip, .55f), tip, 12, ref point);
    }
    public override bool PreDraw(ref Color lightColor)
    {
        Player owner = Main.player[Projectile.owner];
        if (owner.HeldItem.ModItem is not StandardBearerWeapon item || (int)item.Kind != (int)Projectile.ai[0]) return false;
        Texture2D texture = ModContent.Request<Texture2D>(item.Texture).Value;
        // Native PNG coordinates (pole, not cloth). Preserve both endpoints under mirroring.
        var (origin, head) = StandardBearerRules.Pole(item.Kind);
        // Keep loose cloth above the shaft while thrusting, behind the player when upright.
        bool mirror = (owner.direction * owner.gravDir < 0) ^ (item.Kind is not (StandardBearerKind.Jacint or StandardBearerKind.Wanqing));
        if (mirror) { origin.X = texture.Width - origin.X; head.X = texture.Width - head.X; }
        Vector2 pole = head - origin;
        Main.EntitySpriteDraw(texture, grip + Vector2.UnitY * owner.gfxOffY - Main.screenPosition, null,
            lightColor * (StandardBearerPlayer.IsPhased(owner) ? .45f : 1),
            Projectile.rotation - pole.ToRotation(), origin, Projectile.scale,
            mirror ? SpriteEffects.FlipHorizontally : SpriteEffects.None);
        return false;
    }
}
