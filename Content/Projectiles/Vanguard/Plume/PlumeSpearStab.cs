using System;
using ArknightsMod.Content.Items.Weapons.Vanguard;
using ArknightsMod.Content.Items.Weapons.Vanguard.Plume;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.Vanguard.Plume;

public sealed class PlumeSpearStab : ModProjectile
{
    private Vector2 hand, grip, tip;
    private float extension;
    private const float Length = 80;
    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 10;
        Projectile.friendly = Projectile.ownerHitCheck = Projectile.usesLocalNPCImmunity = true;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.penetrate = Projectile.localNPCHitCooldown = -1;
        Projectile.DamageType = DamageClass.Melee;
        Projectile.timeLeft = 90;
    }
    public override bool ShouldUpdatePosition() => false;
    public override bool? CanDamage() => extension > .26f ? null : false;
    public override void AI()
    {
        Player player = Main.player[Projectile.owner];
        if (!player.active || player.dead || player.noItems || player.CCed || player.HeldItem.ModItem is not PlumePike)
        { Projectile.Kill(); return; }
        if (Projectile.ai[1] == 0)
        {
            Projectile.ai[1] = Math.Clamp(player.itemAnimationMax, 11, 75);
            SoundEngine.PlaySound(SoundID.Item1 with { Volume = .48f }, player.Center);
            Projectile.netUpdate = true;
        }
        if (Projectile.ai[0] >= Projectile.ai[1]) { Projectile.Kill(); return; }
        extension = VanguardSpearRules.ThrustExtension(Projectile.ai[0]++, (int)Projectile.ai[1]);
        var axis = Projectile.velocity.SafeNormalize(Vector2.UnitX * player.direction);
        player.ChangeDir(axis.X < 0 ? -1 : 1);
        player.heldProj = Projectile.whoAmI;
        Projectile.Center = player.MountedCenter;
        float angle = player.gravDir * axis.ToRotation() - MathHelper.PiOver2;
        var stretch = extension < .5f ? Player.CompositeArmStretchAmount.Quarter : Player.CompositeArmStretchAmount.Full;
        player.SetCompositeArmFront(true, stretch, angle);
        hand = player.GetFrontHandPosition(stretch, angle);
        Projectile.scale = player.GetAdjustedItemScale(player.HeldItem);
        VanguardSpearRules.SlideShaft(hand, axis, extension, Length * Projectile.scale, out grip, out tip);
    }
    public override bool? Colliding(Rectangle hitbox, Rectangle target)
    {
        float point = 0;
        return Collision.CheckAABBvLineCollision(target.TopLeft(), target.Size(), hand, tip, 10 * Projectile.scale, ref point);
    }
    public override bool PreDraw(ref Color lightColor)
    {
        var art = TextureAssets.Projectile[Type].Value;
        Vector2 rail = new(art.Width - 2, 2 - art.Height);
        Vector2 origin = new Vector2(1, art.Height - 1) + rail * .22f;
        Main.EntitySpriteDraw(art, grip + Vector2.UnitY * Projectile.gfxOffY - Main.screenPosition, null, lightColor,
            Projectile.velocity.ToRotation() - rail.ToRotation(), origin, Length * Projectile.scale / rail.Length(), SpriteEffects.None);
        return false;
    }
}
