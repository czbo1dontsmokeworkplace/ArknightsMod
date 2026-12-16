using System;
using ArknightsMod.Content.Items.Weapons.Specialist.Ethan;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.Specialist.Ethan;

public sealed class EthanOrbitDelay : ModPlayer
{
    internal int Remaining;
    public override void PostUpdate() { if (Remaining > 0) Remaining--; }
}

public sealed class EthanOrbit : ModProjectile
{
    private const int Release = 32, Cycle = 106;
    private Vector2 hand, previous;
    public override string Texture => "Terraria/Images/Projectile_" + ProjectileID.Chik;
    private static readonly int[] Frames=[0,8,16,24,32,38,44,56,80,104,128,152,176,200,210];
    private static readonly Vector2[] Front=[new(-52.53f,159.30f), new(-45.09f,225.81f), new(-61.13f,256.77f), new(-60.93f,262.36f),
        new(-110.56f,167.53f), new(-26.52f,148.38f), new(-28.25f,195.24f), new(-22.76f,189.54f), new(-39.48f,216.30f),new(-37.98f,216.85f),
        new(-34.92f,212.99f),new(-44.77f,227.53f),new(-42.72f,224.94f),new(-52.53f,158.81f),new(-52.53f,159.30f)];
    private static readonly Vector2[] Back=[new(-40.92f,160.32f),new(-42.12f,196.74f),new(-45.17f,249.70f),new(-46.03f,260.72f),
        new(-100.33f,208.99f),new(-85.91f,148.05f),new(-104.9f,171.53f),new(-100.13f,161.15f),new(-109.44f,180.96f),new(-93.56f,156.52f),
        new(-110.77f,210.57f),new(-21.56f,200.99f),new(-41.80f,157.61f),new(-40.92f,160.32f),new(-40.92f,160.32f)];


    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 28;
        Projectile.friendly = true; Projectile.DamageType = DamageClass.MeleeNoSpeed;
        Projectile.timeLeft = Cycle; Projectile.tileCollide = false; Projectile.ignoreWater = true;
        Projectile.penetrate = -1; Projectile.usesLocalNPCImmunity = true;
        Projectile.localNPCHitCooldown = 18;
    }
    public override bool ShouldUpdatePosition() => false;
    public override bool? Colliding(Rectangle box, Rectangle target)
    {
        float t = 0;
        return box.Intersects(target) || Collision.CheckAABBvLineCollision(target.TopLeft(), target.Size(),
            previous, Projectile.Center, 28, ref t);
    }
    public override void AI()
    {
        Player owner = Main.player[Projectile.owner];
        if (!owner.active || owner.dead || owner.CCed || owner.noItems || owner.HeldItem.ModItem is not EthanYoyo)
        { Projectile.Kill(); return; }
        int age = Cycle - Projectile.timeLeft + 1;
        var aim = CastAim.From(Projectile.ai[0].ToRotationVector2(), owner.direction, owner.gravDir);
        owner.ChangeDir(aim.Face);
        Vector2[] keys = aim.Face > 0 ? Front : Back;
        float sample = age <= Release ? 38f * age / Release : 38f + (age - Release) * 172f / (Cycle - Release);
        int i = 0;
        while (i < Frames.Length - 2 && sample > Frames[i+1]) i++;
        Vector2 pt = Vector2.Lerp(keys[i], keys[i+1], (sample - Frames[i]) / (Frames[i+1] - Frames[i]));
        Vector2 reach = aim.Map(new Vector2(pt.X * .24f + 20, (171 - pt.Y) * .23f));
        float arm = owner.gravDir * reach.ToRotation() - MathHelper.PiOver2;
        owner.SetCompositeArmFront(true, Player.CompositeArmStretchAmount.Full, arm);
        hand = owner.GetFrontHandPosition(Player.CompositeArmStretchAmount.Full, arm);
        float radius = age <= Release ? MathHelper.SmoothStep(.18f, 1, age / (float)Release) :
            MathHelper.SmoothStep(1, 0, (age - Release) / (float)(Cycle - Release));
        float theta = (age - Release) * .173f;
        previous = age == 1 ? hand : Projectile.Center;
        Projectile.Center = hand + aim.Map(new Vector2(126 * MathF.Cos(theta), 53 * MathF.Sin(theta)) * radius);
        Projectile.rotation = theta * aim.Face;
        if (age == Cycle) owner.GetModPlayer<EthanOrbitDelay>().Remaining = 10;
        if (!Main.dedServ && age % 3 == 0) EthanVisuals.Scatter(Projectile.Center, 1, 1f);
    }
    public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers)
        => modifiers.SourceDamage *= Main.player[Projectile.owner].GetModPlayer<EthanYoyoPlayer>().AttackMultiplier;
    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
    {
        EthanCombat.Hit(Projectile, target);
        if (Projectile.owner == Main.myPlayer) EthanSpinningYoyo.Pulse(Projectile, Projectile.damage / 3);
    }
    public override bool PreDraw(ref Color light)
    {
        var middle = Vector2.Lerp(hand, Projectile.Center, .57f) + Vector2.UnitY * 8f;
        var tint = new Color(111,223,169) * .78f;
        global::ArknightsMod.Content.Projectiles.Charged.ChargedOperatorVfx.Line(hand, middle, tint, 1.6f);
        global::ArknightsMod.Content.Projectiles.Charged.ChargedOperatorVfx.Line(middle, Projectile.Center, tint, 1.6f);
        var tex = TextureAssets.Projectile[ProjectileID.Chik].Value;
        Main.EntitySpriteDraw(tex, Projectile.Center - Main.screenPosition, null, Color.Lerp(light, Color.White, .38f),
            Projectile.rotation, tex.Size() * .5f, 1.15f, Microsoft.Xna.Framework.Graphics.SpriteEffects.None);
        return false;
    }
}
