using System;
using ArknightsMod.Content.Items.Weapons.Sniper;
using ArknightsMod.Content.Items.Weapons.Sniper.Adnachiel;
using ArknightsMod.Content.Items.Weapons.Sniper.Meteorite;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.Sniper.Crossbows;

// Front arm, support arm and weapon tilt in radians. Only the release-to-rest
// joint angles from Lost and Found's Blue Poison are used here (frames 15–30).
internal static class CrossbowPose
{
    internal const int Recovery = 20;
    private static readonly Vector3[] Release =
    [
        new(0.226799f, 0.278300f, -0.000067f),
        new(0.163166f, 0.391000f, -0.080901f),
        new(0.105597f, 0.514924f, -0.151053f),
        new(0.074329f, 0.648297f, -0.188616f),
        new(0.052358f, 0.776326f, -0.209170f),
        new(0.046404f, 0.887139f, -0.206363f),
        new(0.041874f, 0.995364f, -0.200371f),
        new(0.043214f, 1.077067f, -0.198163f),
        new(0.049996f, 1.075587f, -0.200507f),
        new(0.059849f, 1.030517f, -0.205332f),
        new(0.071163f, 0.957164f, -0.211475f),
        new(0.083221f, 0.864380f, -0.218204f),
        new(0.095124f, 0.759546f, -0.224961f),
        new(0.105782f, 0.649509f, -0.231339f),
        new(0.114025f, 0.551758f, -0.236660f),
        new(0.118325f, 0.502748f, -0.239527f),
    ];

    // Source pixels, including the alternate Kroos holdout and both vanilla bows.
    private static FirearmMount For(Item item) => item.ModItem switch
    {
        AdnachielCrossbow => new(20, 19, 51, 11, 55f / 52),
        MeteoriteCannon => new(22, 33, 93, 19, 60f / 94),
        CrossbowWeaponBase weapon => weapon.Kind switch
        {
            CrossbowKind.Kroos => new(8, 18, 38, 10, 47f / 40),
            CrossbowKind.KroosAlter => new(21, 19, 59, 14),
            CrossbowKind.Schwarz => new(22, 29, 70, 20, 61f / 72),
            CrossbowKind.Pozemka => new(19, 33, 79, 25, 61f / 80),
            CrossbowKind.Provence => new(13, 23, 43, 13, 54f / 44),
            CrossbowKind.Melanite => new(24, 21, 69, 10, 61f / 70),
            CrossbowKind.GreyThroat => new(13, 16, 52, 12, 60f / 56),
            _ => new(14, 15, 54, 12, 60f / 54)
        },
        _ => new(18, 16, 54, 10)
    };

    private static Vector3 Sample(int age)
    {
        float index = Math.Clamp(age / (float)Recovery, 0, 1) * (Release.Length - 1);
        int i = Math.Min((int)index, Release.Length - 2);
        return Vector3.Lerp(Release[i], Release[i + 1], index - i);
    }

    private static float ArmAngle(Player player, Vector2 aim, float bend)
    {
        int face = aim.X < 0 ? -1 : 1;
        return aim.ToRotation() * player.gravDir + bend * face - MathHelper.PiOver2;
    }

    private static Vector2 Hand(Player player, Vector2 aim, float bend) =>
        player.GetFrontHandPosition(Player.CompositeArmStretchAmount.Full, ArmAngle(player, aim, bend))
        + new Vector2(0, player.gfxOffY);

    internal static void Apply(Player player, Vector2 aim, int age)
    {
        Vector3 pose = Sample(age);
        player.ChangeDir(aim.X < 0 ? -1 : 1);
        player.itemRotation = (aim * player.direction).ToRotation() + pose.Z * player.direction * player.gravDir;
        player.SetCompositeArmFront(true, Player.CompositeArmStretchAmount.Full, ArmAngle(player, aim, pose.X));
        player.SetCompositeArmBack(true, Player.CompositeArmStretchAmount.ThreeQuarters, ArmAngle(player, aim, pose.Y));
    }

    internal static Vector2 Barrel(Player player, Vector2 aim, int age)
    {
        FirearmMount grip = For(player.HeldItem);
        Vector3 pose = Sample(age);
        Vector2 forward = aim.RotatedBy(pose.Z * (aim.X < 0 ? -1 : 1) * player.gravDir);
        return grip.Tip(Hand(player, aim, pose.X), forward.ToRotation(), (aim.X < 0 ? -1 : 1) * player.gravDir < 0);
    }

    internal static Vector2 Muzzle(Player player, Vector2 aim)
    {
        Vector2 start = player.MountedCenter;
        Vector2 muzzle = Barrel(player, aim, 0);
        // Start at the player for point-blank targets, without jumping past enemies or a wall.
        Vector2 safe = start + Collision.TileCollision(start - new Vector2(4), muzzle - start, 8, 8, true, true);
        foreach (NPC target in Main.ActiveNPCs)
        {
            if (!target.CanBeChasedBy(player)) continue;
            float along = 0;
            if (Collision.CheckAABBvLineCollision(target.position, target.Size, start, safe, 4f, ref along)) return start;
        }
        return safe;
    }

    internal static void Draw(Player player, Vector2 aim, int age, Texture2D texture, Color lightColor)
    {
        Vector3 pose = Sample(age);
        FirearmMount grip = For(player.HeldItem);
        int face = aim.X < 0 ? -1 : 1;
        float rotation = aim.ToRotation() + pose.Z * face * player.gravDir;
        bool flip = face * player.gravDir < 0;
        Vector2 pivot = grip.Origin(texture, flip);
        Main.EntitySpriteDraw(texture, Hand(player, aim, pose.X) - Main.screenPosition, null, lightColor,
            rotation, pivot, grip.Scale, flip ? SpriteEffects.FlipVertically : SpriteEffects.None);
    }
}

// Single-shot crossbows retain their own item animation, projectile, ammo and damage rules.
public sealed class CrossbowRecovery : ModProjectile
{
    public override string Texture => "Terraria/Images/MagicPixel";

    internal static Vector2 Begin(Player player, IEntitySource source, Vector2 velocity)
    {
        Vector2 aim = velocity.SafeNormalize(Vector2.UnitX * player.direction);
        CrossbowPose.Apply(player, aim, 0);
        int type = ModContent.ProjectileType<CrossbowRecovery>();
        if (player.ownedProjectileCounts[type] > 0)
            foreach (Projectile old in Main.ActiveProjectiles)
                if (old.owner == player.whoAmI && old.type == type) old.Kill();
        Projectile.NewProjectile(source, player.MountedCenter, aim, type, 0, 0, player.whoAmI, player.HeldItem.type);
        return CrossbowPose.Muzzle(player, aim);
    }

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 2;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.timeLeft = CrossbowPose.Recovery;
    }

    public override bool? CanDamage() => false;
    public override bool ShouldUpdatePosition() => false;
    public override void AI()
    {
        Player player = Main.player[Projectile.owner];
        if (!player.active || player.dead || player.noItems || player.CCed || player.HeldItem.type != (int)Projectile.ai[0])
        {
            Projectile.Kill();
            return;
        }
        Projectile.Center = player.MountedCenter;
        player.heldProj = Projectile.whoAmI;
        CrossbowPose.Apply(player, Projectile.velocity, CrossbowPose.Recovery - Projectile.timeLeft);
    }

    public override bool PreDraw(ref Color lightColor)
    {
        Player player = Main.player[Projectile.owner];
        if (player.HeldItem.type != (int)Projectile.ai[0]) return false;
        Main.instance.LoadItem(player.HeldItem.type);
        CrossbowPose.Draw(player, Projectile.velocity, CrossbowPose.Recovery - Projectile.timeLeft,
            TextureAssets.Item[player.HeldItem.type].Value, lightColor);
        return false;
    }
}
