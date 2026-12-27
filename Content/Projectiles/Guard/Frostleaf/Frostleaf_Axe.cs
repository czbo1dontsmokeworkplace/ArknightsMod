using System;
using ArknightsMod.Content.Items.Weapons.Guard.Frostleaf;
using ArknightsMod.Content.Projectiles.BasePROJ;
using ArknightsMod.Content.Projectiles.Guard.BladeRoutes;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.Guard.Frostleaf;

public sealed class Frostleaf_Axe : ModProjectile
{
    private BladeRouteCombat.FrostleafAttack attack;
    private Vector2 hand, tip;
    private float angle;
    private bool released;
    private Player Owner => Main.player[Projectile.owner];
    public override string Texture => "ArknightsMod/Content/Items/Weapons/Guard/Frostleaf/FrostleafAxe";

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 12;
        Projectile.friendly = true;
        Projectile.DamageType = DamageClass.Melee;
        Projectile.penetrate = -1;
        Projectile.tileCollide = false;
        Projectile.ownerHitCheck = true;
        Projectile.usesLocalNPCImmunity = true;
        Projectile.localNPCHitCooldown = -1;
    }

    public override void OnSpawn(IEntitySource source)
    {
        Projectile.timeLeft = Math.Max(4, (int)Projectile.ai[1]) + 2;
        if (Owner.active) attack = new BladeRouteCombat.FrostleafAttack(Owner);
    }

    public override bool ShouldUpdatePosition() => false;
    public override void AI()
    {
        Player player = Owner;
        if (!player.active || player.dead || player.CCed || player.noItems || player.HeldItem.ModItem is not FrostleafAxe)
        {
            Projectile.Kill();
            return;
        }
        int duration = Math.Max(4, (int)Projectile.ai[1]);
        float progress = MathHelper.Clamp(Projectile.localAI[0]++ / duration, 0, 1);
        bool stab = Projectile.ai[2] == 1;
        float aim = Projectile.ai[0];
        int facing = MathF.Cos(aim) >= 0 ? 1 : -1;
        player.ChangeDir(facing);
        float eased = MathHelper.SmoothStep(0, 1, progress);
        angle = stab ? aim : aim + facing * MathHelper.Lerp(-2.05f, 2.05f, eased);
        Vector2 axis = angle.ToRotationVector2();
        float reach = stab ? 8 + 24 * MathF.Sin(progress * MathHelper.Pi) : 10;
        hand = player.MountedCenter + axis * reach;
        tip = hand + axis * (62 * Projectile.scale);
        Projectile.Center = hand;
        Projectile.rotation = angle;
        player.heldProj = Projectile.whoAmI;
        player.SetCompositeArmFront(true, Player.CompositeArmStretchAmount.Full,
            player.gravDir * angle - MathHelper.PiOver2);
        if (!released && progress >= .45f)
        {
            released = true;
            if (!stab && Projectile.owner == Main.myPlayer &&
                player.GetModPlayer<LordShotClock>().TryRelease(Main.GameUpdateCount))
            {
                Vector2 aimDir = Projectile.ai[0].ToRotationVector2();
                FrostleafQueenWave.Spawn(Projectile, player.MountedCenter + aimDir * 26,
                    aimDir * 8, Math.Max(1, (int)(Projectile.damage * .8f)), attack);
            }
        }
        if (progress >= 1) Projectile.Kill();
    }

    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
    {
        float point = 0;
        return Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(), targetHitbox.Size(),
            hand, tip, 18 * Projectile.scale, ref point);
    }

    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
    {
        if (attack != null) BladeRouteCombat.FrostleafHit(Owner, target, attack);
    }

    public override bool PreDraw(ref Color lightColor)
    {
        if (Main.dedServ) return false;
        var texture = TextureAssets.Item[ModContent.ItemType<FrostleafAxe>()].Value;
        var profile = new WeaponSpriteProfile(new Vector2(.12f, .88f), new Vector2(.88f, .12f),
            -MathHelper.PiOver4, 62, 18);
        BaseHeldMeleeSupport.DrawHeld(texture, hand, angle, MathF.Cos(Projectile.ai[0]) < 0,
            profile, Projectile.scale, lightColor);
        return false;
    }
}
