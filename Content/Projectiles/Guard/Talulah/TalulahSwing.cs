using System;
using ArknightsMod.Content.Items.Weapons.Guard.Talulah;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.Guard.Talulah;

public sealed class TalulahSwing : ModProjectile
{
    private const float WindupEnd = .20f;
    private const float CutEnd = .65f;
    internal const float Reach = 100f;

    private float age;
    private float previousAngle;
    private float angle;
    private Vector2 previousGrip;
    private Vector2 grip;
    private int direction;
    private bool landed;
    private bool hitReported;
    private bool playedSound;

    public override string Texture => TalulahVisuals.BladeTexture;
    private float Duration => Math.Clamp(Projectile.ai[1], 12f, 100f);
    private float Progress => Math.Clamp(age / Duration, 0f, 1f);
    private bool WhiteNight => Projectile.ai[0] == 1f;
    private Vector2 Forward => Projectile.velocity.SafeNormalize(Vector2.UnitX);

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 2;
        Projectile.friendly = true;
        Projectile.DamageType = DamageClass.Melee;
        Projectile.tileCollide = false;
        Projectile.penetrate = -1;
        Projectile.usesLocalNPCImmunity = true;
        Projectile.localNPCHitCooldown = -1;
        Projectile.timeLeft = 240;
        Projectile.MaxUpdates = 2;
    }

    public override bool ShouldUpdatePosition() => false;
    public override bool? CanDamage() => !landed && Progress >= WindupEnd && Progress <= CutEnd ? null : false;
    public override bool? CanHitNPC(NPC target) => landed ? false : null;

    private float AngleAt(float progress)
    {
        float windup = MathHelper.SmoothStep(0f, .36f, Math.Clamp(progress / WindupEnd, 0f, 1f));
        float cut = Math.Clamp((progress - WindupEnd) / (CutEnd - WindupEnd), 0f, 1f);
        float offset = -1.39f - windup + 3.19f * (1f - MathF.Pow(1f - cut, 3))
            - .25f * MathHelper.SmoothStep(0f, 1f, Math.Clamp((progress - CutEnd) / (1f - CutEnd), 0f, 1f));
        return Forward.ToRotation() + offset * direction * Main.player[Projectile.owner].gravDir;
    }

    public override void AI()
    {
        Player player = Main.player[Projectile.owner];
        if (!player.active || player.dead || player.CCed || player.HeldItem.ModItem is not TalulahSword
            || player.GetModPlayer<TalulahCombatPlayer>().CoronaChanneling)
        {
            Projectile.Kill();
            return;
        }

        if (direction == 0)
        {
            direction = MathF.Abs(Forward.X) > .08f ? Math.Sign(Forward.X) : player.direction;
            angle = AngleAt(0f);
            grip = player.MountedCenter;
        }

        previousAngle = angle;
        previousGrip = grip;
        age += .5f;
        angle = AngleAt(Progress);
        player.ChangeDir(direction);
        player.heldProj = Projectile.whoAmI;
        player.itemRotation = angle + (direction < 0 ? MathHelper.Pi : 0f);
        player.SetCompositeArmFront(true, Player.CompositeArmStretchAmount.Full, angle - MathHelper.PiOver2);
        grip = player.GetFrontHandPosition(Player.CompositeArmStretchAmount.Full, angle - MathHelper.PiOver2)
            + new Vector2(0f, player.gfxOffY);
        Projectile.Center = grip;

        if (!playedSound && Progress >= WindupEnd)
        {
            playedSound = true;
            if (!Main.dedServ)
                SoundEngine.PlaySound(SoundID.Item1 with { Pitch = -.13f, Volume = .62f, MaxInstances = 3 }, grip);
        }
        if (age >= Duration)
            Projectile.Kill();
    }

    public override bool? Colliding(Rectangle projHitbox, Rectangle box)
    {
        Player player = Main.player[Projectile.owner];
        if (!Collision.CanHitLine(player.MountedCenter, 1, 1, box.TopLeft(), box.Width, box.Height))
            return false;

        int samples = Math.Clamp(1 + (int)(MathF.Abs(angle - previousAngle) * 15f), 1, 12);
        for (int i = 0; i <= samples; i++)
        {
            float t = i / (float)samples;
            Vector2 hand = Vector2.Lerp(previousGrip, grip, t);
            Vector2 tip = hand + MathHelper.Lerp(previousAngle, angle, t).ToRotationVector2() * Reach;
            float distance = 0f;
            if (Collision.CheckAABBvLineCollision(box.TopLeft(), box.Size(), hand, tip, 13f, ref distance))
                return true;
        }
        return false;
    }

    public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers) =>
        modifiers.ArmorPenetration += 14;

    internal bool AcceptHitReport()
    {
        if (hitReported)
            return false;
        hitReported = true;
        return true;
    }

    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
    {
        if (landed || Projectile.owner != Main.myPlayer)
            return;

        landed = true;
        TalulahHitNet.Report(Projectile, target, damageDone);
        var combat = Main.player[Projectile.owner].GetModPlayer<TalulahCombatPlayer>();
        if (WhiteNight && combat.TriggerWhiteNight())
            TalulahImpact.Spawn(Projectile.GetSource_FromThis(), target.Center, Projectile.owner,
                TalulahImpactKind.WhiteNight, (int)(Projectile.damage * 1.65f));
    }

    internal void DrawArc()
    {
        if (direction != 0)
            TalulahVisuals.Arc(grip, angle, AngleAt, Progress, WindupEnd, CutEnd, Reach, false, WhiteNight);
    }

    public override bool PreDraw(ref Color lightColor)
    {
        if (age > 0 && Progress>WindupEnd && Progress<CutEnd+.20f)
        {
            float t=Math.Clamp((Progress-WindupEnd)/(CutEnd-WindupEnd),0,1);
            float f=Math.Clamp(t*4,0,1)*Math.Clamp(1-(Progress-CutEnd)*5,0,1);
            float sweep=AngleAt(WindupEnd+(CutEnd-WindupEnd)*(.32f+.35f*t));
            StrikeLight.Slash(grip,Reach*1.08f,sweep,new Color(181,33,8),new Color(255,135,44),f);
            StrikeLight.Slash(grip,Reach*.97f,sweep,new Color(239,77,24),Color.White,f*.72f);
            StrikeLight.Star(grip+angle.ToRotationVector2()*Reach,31,angle,ArtsPulse.Flame,f);
        }
        if (age > 0)
            TalulahVisuals.Blade(grip, angle, Reach, direction < 0, WhiteNight ? .70f : .38f, lightColor);
        return false;
    }
}
