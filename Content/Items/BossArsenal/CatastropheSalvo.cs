using System;
using ArknightsMod.Content.Items.Weapons;
using ArknightsMod.Content.Projectiles.BossArsenal;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Items.BossArsenal;

public sealed class CatastropheSalvo : BossArsenalWeapon
{
    public override void SetDefaults()
    {
        base.SetDefaults();
        Item.damage = 173;
    }

    internal const int Cycle = 59;
    public override int Kind => 1;
    public override Vector2? HoldoutOffset() => new(-23, -7);
    public override bool? CanChooseAmmo(Item ammo, Player player) => RocketPropellant.Accepts(ammo);
    public override bool AltFunctionUse(Player player) => true;
    public override void SetStaticDefaults() => ItemID.Sets.ItemsThatAllowRepeatedRightClick[Type] = true;

    public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity,
        int type, int damage, float knockback)
    {
        if (player.whoAmI != Main.myPlayer) return false;
        Vector2 aim = (Main.MouseWorld - player.MountedCenter).SafeNormalize(Vector2.UnitX * player.direction);
        Projectile.NewProjectile(source, player.MountedCenter, aim, ModContent.ProjectileType<CatastropheSalvoRecoil>(),
            0, 0f, player.whoAmI, player.itemAnimationMax > 0 ? player.itemAnimationMax : Cycle);
        if (player.altFunctionUse == 2)
        {
            Vector2 launch = aim.RotatedByRandom(MathHelper.ToRadians(10f)) * SalvoAdhesiveMissile.LaunchSpeed;
            int projectileIndex = Projectile.NewProjectile(source, player.MountedCenter + aim * 30f, launch,
                ModContent.ProjectileType<SalvoAdhesiveMissile>(), SalvoAdhesiveMissile.ContactDamage(damage),
                player.GetWeaponKnockback(Item), player.whoAmI);
            if ((uint)projectileIndex < Main.maxProjectiles)
                Main.projectile[projectileIndex].CritChance = player.GetWeaponCrit(Item);
        }
        else
            FirePair(player, Item, source, aim, damage);

        // The pose and both payloads share one ammo transaction.
        return false;
    }
    internal const float HalfSpreadDegrees = 0.9f;
    internal static int ShellDamage(int original) => Math.Max(1, (int)MathF.Round(original * 0.60f));
    internal static Vector2 ShellVelocity(Vector2 aim, float speed, int side) =>
        aim.RotatedBy(MathHelper.ToRadians(HalfSpreadDegrees) * side) * speed;

    internal static void FirePair(Player player, Item item, EntitySource_ItemUse_WithAmmo source, Vector2 aim, int damage)
    {
        Vector2 muzzle = player.MountedCenter + aim * 30;
        float speed = Main.rand.NextFloat(7, 9) * 1.35f;
        int shell = ModContent.ProjectileType<BossArsenalShot>();
        // The ammo only supplies damage. Keep the weapon's own knockback.
        float knockback = player.GetWeaponKnockback(item);
        for (int side = -1; side <= 1; side += 2)
        {
            Vector2 launch = ShellVelocity(aim, speed, side);
            int projectileIndex = Projectile.NewProjectile(source, muzzle, launch, shell, ShellDamage(damage), knockback, player.whoAmI, 1);
            if ((uint)projectileIndex < Main.maxProjectiles)
                Main.projectile[projectileIndex].CritChance = player.GetWeaponCrit(item);
        }
    }
}

// Drive the arms and the vanilla held sprite together. The shot keeps its launch direction.
public sealed class CatastropheSalvoRecoil : ModProjectile
{
    private static readonly float[] Lift = BuildLift();
    public override string Texture => "ArknightsMod/Assets/null";

    // Nanogun alt-fire timing: lift through tick 21, pause for reload, then settle from tick 30.
    private static float[] BuildLift()
    {
        float[] samples = new float[CatastropheSalvo.Cycle];
        Vector2 raised = MathHelper.ToRadians(117f).ToRotationVector2();
        Vector2 arm = Vector2.UnitX;
        for (int frame = 1; frame < samples.Length; frame++)
        {
            if (frame < 22 || frame >= 30)
                arm = Vector2.Normalize(arm * .795f + (frame < 22 ? raised : Vector2.UnitX) * .205f);
            samples[frame] = arm.ToRotation();
        }
        return samples;
    }

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 2;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = Projectile.hide = true;
        Projectile.timeLeft = CatastropheSalvo.Cycle;
    }
    public override bool? CanDamage() => false;
    public override bool ShouldUpdatePosition() => false;

    public override void AI()
    {
        Player player = Main.player[Projectile.owner];
        int duration = Math.Max(1, (int)Projectile.ai[0]);
        int tick = (int)Projectile.ai[1]++;
        if (!player.active || player.dead || player.HeldItem.ModItem is not CatastropheSalvo || tick >= duration)
        {
            Projectile.Kill();
            return;
        }

        int frame = tick * CatastropheSalvo.Cycle / duration;
        Projectile.timeLeft = duration - tick;
        Projectile.Center = player.MountedCenter;
        player.heldProj = Projectile.whoAmI;
        int facing = Projectile.velocity.X < 0 ? -1 : 1;
        player.ChangeDir(facing);
        Vector2 barrel = Projectile.velocity.RotatedBy(-Lift[frame] * facing * player.gravDir);
        player.itemRotation = (barrel * facing).ToRotation();
        float arm = barrel.ToRotation() * player.gravDir - MathHelper.PiOver2;
        player.SetCompositeArmFront(true, Player.CompositeArmStretchAmount.Full, arm);
        player.SetCompositeArmBack(true, Player.CompositeArmStretchAmount.Full, arm);
        if (frame >= 22 && Projectile.localAI[0] == 0f && !Main.dedServ)
        {
            Projectile.localAI[0] = 1f;
            SoundEngine.PlaySound(SoundID.Item149, Projectile.Center);
        }
    }
}
