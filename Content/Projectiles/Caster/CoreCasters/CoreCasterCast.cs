using System;
using ArknightsMod.Common.VisualEffects;
using ArknightsMod.Content.Items.Weapons.Caster.CoreCasters;
using ArknightsMod.Content.OperatorSupport;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.Caster.CoreCasters;

// One visible casting motion per animation. Only its originating player has the release callback.
// The weapon's original Shoot arguments (including crit source and mana cost) stay with that cast.
public sealed class CoreCasterCast : ModProjectile
{
    private Action<Vector2, Vector2> release;
    private Vector2 hand, axis;
    private float charge;
    private int age;
    public override string Texture => "Terraria/Images/Projectile_0";
    public override bool? CanDamage() => false;
    public override bool ShouldUpdatePosition() => false;

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 4;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.penetrate = -1;
        Projectile.timeLeft = 180;
    }

    internal static bool Begin(Player owner, EntitySource_ItemUse_WithAmmo source, Vector2 velocity,
        Action<Vector2, Vector2> fire)
    {
        if (owner.whoAmI != Main.myPlayer) return false;
        Item item = owner.HeldItem;
        Vector2 aim = velocity.SafeNormalize(Vector2.UnitX * owner.direction);
        // Deployed operators have their own timed launch and their surrogate only exists during this call.
        if (OperatorWeaponRuntime.IsSurrogate(owner))
        {
            fire(owner.MountedCenter, aim);
            return false;
        }
        var pose = CoreCasterCadence.For(item.ModItem);
        bool rapid = item.useLimitPerAnimation > 1 || item.useAnimation <= 8;
        bool volcano = pose.Kind == CoreCasterKind.Eyjafjalla && rapid;
        if (volcano) aim = -Vector2.UnitY * owner.gravDir;
        int duration = Math.Clamp(owner.itemAnimationMax > 0 ? owner.itemAnimationMax : item.useAnimation, 2, 175);
        int key = rapid ? 0 : Math.Clamp((int)MathF.Round(pose.Release * duration / (float)pose.Duration), 1, duration - 1);
        int type = ModContent.ProjectileType<CoreCasterCast>();
        if (!rapid || owner.ownedProjectileCounts[type] == 0)
        {
            int id = Projectile.NewProjectile(source, owner.MountedCenter, aim, type, 0, 0, owner.whoAmI, item.type, duration, key);
            if (Main.projectile.IndexInRange(id) && Main.projectile[id].ModProjectile is CoreCasterCast cast && !rapid)
            {
                cast.release = fire;
                return false;
            }
        }
        // Keep the original item-driven timing and mana payment of burst, salvo and volcano skills.
        Vector2 tip = PoseHand(owner, aim, 0, out _) + aim * pose.Reach;
        fire(ClearTip(owner, tip), aim);
        return false;
    }

    private static Vector2 ClearTip(Player owner, Vector2 tip)
    {
        Vector2 start = owner.MountedCenter;
        if (Collision.CanHitLine(start, 1, 1, tip, 1, 1)) return tip;
        // Never spawn beyond the near face of an obstruction.
        for (int i = 3; i > 0; --i)
        {
            Vector2 near = Vector2.Lerp(start, tip, i * .25f);
            if (Collision.CanHitLine(start, 1, 1, near, 1, 1)) return near;
        }
        return start;
    }

    private static Vector2 PoseHand(Player owner, Vector2 aim, float rotation, out Vector2 axis)
    {
        if (Math.Abs(aim.X) > .01f) owner.ChangeDir(aim.X < 0 ? -1 : 1);
        axis = aim.RotatedBy(rotation * owner.direction * owner.gravDir);
        float arm = axis.ToRotation() - MathHelper.PiOver2;
        owner.SetCompositeArmFront(true, Player.CompositeArmStretchAmount.Full, arm);
        return owner.GetFrontHandPosition(Player.CompositeArmStretchAmount.Full, arm);
    }

    public override void AI()
    {
        if (!Main.player.IndexInRange(Projectile.owner)) { Projectile.Kill(); return; }
        Player owner = Main.player[Projectile.owner];
        if (!owner.active || owner.dead || owner.CCed || owner.HeldItem.type != (int)Projectile.ai[0]
            || ++age > (int)Projectile.ai[1]) { Projectile.Kill(); return; }
        var pose = CoreCasterCadence.For(owner.HeldItem.ModItem);
        int key = (int)Projectile.ai[2];
        int duration = (int)Projectile.ai[1];
        // Expire at the end of this animation, before the next automatic volley counts its holdouts.
        Projectile.timeLeft = Math.Min(Projectile.timeLeft, duration - age + 1);
        Vector2 aim = Projectile.velocity.SafeNormalize(Vector2.UnitX * owner.direction);
        if (owner.whoAmI == Main.myPlayer && (key == 0 || age <= key) &&
            !(key == 0 && pose.Kind == CoreCasterKind.Eyjafjalla))
        {
            Vector2 next = (Main.MouseWorld - owner.MountedCenter).SafeNormalize(aim);
            if (age == key || age % 5 == 0 && Vector2.DistanceSquared(aim, next) > .002f)
                Projectile.netUpdate = true;
            aim = Projectile.velocity = next;
        }
        float t = age / (float)Math.Max(1, key);
        float recovery = (age - key) / (float)Math.Max(1, duration - key);
        float lift = key == 0 ? 0 : t <= 1
            ? -pose.Lift * MathF.Sin(MathHelper.Pi * MathF.Pow(t, 1.65f))
            : .24f * MathF.Sin(recovery * MathHelper.Pi) - .13f * MathF.Sin(Math.Min(1, recovery * 5) * MathHelper.Pi);
        charge = key == 0 ? .6f : t <= 1 ? t : MathF.Max(0, 1 - recovery * 3);
        owner.heldProj = Projectile.whoAmI;
        hand = PoseHand(owner, aim, lift, out axis);
        Projectile.Center = hand + axis * pose.Reach;
        if (age != key || release == null || owner.whoAmI != Main.myPlayer) return;
        var fire = release;
        release = null;
        fire(ClearTip(owner, Projectile.Center), aim);
    }

    public override bool PreDraw(ref Color lightColor)
    {
        if (age == 0 || !Main.player.IndexInRange(Projectile.owner)) return false;
        Player owner = Main.player[Projectile.owner];
        int type = (int)Projectile.ai[0];
        if (owner.HeldItem.type != type) return false;
        var pose = CoreCasterCadence.For(owner.HeldItem.ModItem);
        Main.instance.LoadItem(type);
        Texture2D texture = TextureAssets.Item[type].Value;
        int sign = owner.direction;
        bool book = pose.Kind == CoreCasterKind.Haze;
        bool feather = pose.Kind == CoreCasterKind.Hoolheyak;
        Vector2 grip = book ? new(.5f, .78f) : feather ? new(.20f, .86f) : new(.23f, .77f);
        if (sign < 0) grip.X = 1 - grip.X;
        // The feather staff has a tall canvas. Its focal gem lies above the diagonal of the shaft.
        float tilt = feather ? 1.025f : MathHelper.PiOver4;
        float angle = book ? -.15f * sign : axis.ToRotation() + sign * tilt - (sign < 0 ? MathHelper.Pi : 0);
        float scale = book ? 1 : pose.Reach / (texture.Size().Length() * (feather ? .60f : .71f));
        Main.EntitySpriteDraw(texture, hand - Main.screenPosition, null, Color.Lerp(lightColor, Color.White, .3f),
            angle, grip * texture.Size(), scale, sign < 0 ? SpriteEffects.FlipHorizontally : SpriteEffects.None);
        CoreCastArt.Focus(Projectile.Center, axis, pose.Kind, charge);
        return false;
    }
}
