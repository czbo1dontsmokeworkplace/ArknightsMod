using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Items.Weapons.Endfield.Tangtang;

// Each hand only animates its own shots. BrigandRound remains the sole bullet.
public sealed class BrigandPistol : ModProjectile, IEndfieldFx
{
    private const float Size = .88f;
    private int stamp, age = 30;
    private Vector2 lastAim;
    private bool Rear => Projectile.ai[0] == 1;
    private bool Heavy => Projectile.ai[2] >= 4;
    private Player Owner => Main.player[Projectile.owner];
    private float Facing => Owner.direction * Owner.gravDir;

    public override string Texture => "ArknightsMod/Content/Items/Weapons/Endfield/Tangtang/BrigandsCalling";
    public override string LocalizationCategory => "Projectiles.BrigandsCalling";

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 16;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.timeLeft = 4;
        Projectile.netImportant = true;
    }

    public override bool ShouldUpdatePosition() => false;
    public override bool? CanDamage() => false;

    public override void AI()
    {
        var owner = Owner;
        if (!owner.active || owner.dead || owner.HeldItem.ModItem is not BrigandsCalling)
        {
            Projectile.Kill();
            return;
        }
        Projectile.timeLeft = 4;
        Vector2 fallback = Vector2.UnitX * owner.direction;
        if (owner.whoAmI == Main.myPlayer)
        {
            Projectile.velocity = (Main.MouseWorld - owner.MountedCenter).SafeNormalize(fallback);
            if (Vector2.DistanceSquared(lastAim, Projectile.velocity) > .0005f)
            {
                lastAim = Projectile.velocity;
                Projectile.netUpdate = true;
            }
        }
        Vector2 axis = Projectile.velocity.SafeNormalize(fallback);
        if (stamp != (int)Projectile.ai[1])
        {
            stamp = (int)Projectile.ai[1];
            age = 0;
        }
        else if (age < 30) age++;

        owner.ChangeDir(axis.X < 0 ? -1 : 1);
        float kick = age is > 0 and < 18 ? MathF.Exp(-(age - 1) * (Heavy ? .23f : .31f)) : 0;
        Projectile.rotation = axis.ToRotation() - Facing * kick * (Heavy ? .4f : .21f);
        float arm = Projectile.rotation * owner.gravDir + (Rear ? -.58f : .50f) * Facing - MathHelper.PiOver2;
        var stretch = kick > .65f ? Player.CompositeArmStretchAmount.Quarter :
            kick > .18f ? Player.CompositeArmStretchAmount.ThreeQuarters : Player.CompositeArmStretchAmount.Full;
        if (Rear) owner.SetCompositeArmBack(true, stretch, arm);
        else
        {
            owner.heldProj = Projectile.whoAmI;
            owner.SetCompositeArmFront(true, stretch, arm);
            owner.itemRotation = (axis * owner.direction).ToRotation();
        }
        Projectile.Center = (Rear ? owner.GetBackHandPosition(stretch, arm) : owner.GetFrontHandPosition(stretch, arm))
            + Vector2.UnitY * owner.gfxOffY - axis * kick * (Heavy ? 7 : 4);
    }

    public override bool PreDraw(ref Color lightColor)
    {
        var texture = TextureAssets.Projectile[Type].Value;
        bool flip = Facing < 0;
        var grip = new Vector2(8, flip ? texture.Height - 18 : 18);
        Color tint = Color.Lerp(lightColor, Color.White, .46f) * (Rear ? .84f : 1f);
        Main.EntitySpriteDraw(texture, Projectile.Center - Main.screenPosition, null, tint,
            Projectile.rotation, grip, Size, flip ? SpriteEffects.FlipVertically : SpriteEffects.None);
        return false;
    }

    public void DrawEndfieldFx()
    {
        if (age >= 7) return;
        Vector2 axis = Projectile.rotation.ToRotationVector2();
        Vector2 muzzle = Projectile.Center + (axis * 46 - new Vector2(-axis.Y, axis.X) * (10 * Facing)) * Size;
        BrigandVisuals.Muzzle(muzzle, Projectile.rotation, age, Heavy);
    }
}
