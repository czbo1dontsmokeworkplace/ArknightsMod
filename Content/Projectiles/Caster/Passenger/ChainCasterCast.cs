using System;
using ArknightsMod.Content.Items.Weapons.Caster;
using ArknightsMod.Players;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.Caster.Passenger;

// One cast animation per item use. The fractions are OnAttack / clip duration in the Front tracks.
public sealed class ChainCasterCast : ModProjectile
{
    private Item source;
    private Vector2 hand, tip, aim;
    private float angle, scale, phase;
    private int age, targetType;
    private Vector2 grip;
    private int Mode => (int)Projectile.ai[1];
    public override string Texture => "Terraria/Images/Projectile_0";
    public override bool? CanDamage() => false;
    public override bool ShouldUpdatePosition() => false;
    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 8;
        Projectile.timeLeft = 180;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
    }

    public override void AI()
    {
        Player p = Main.player[Projectile.owner];
        int id = (int)Projectile.ai[0];
        if (!p.active || p.dead || p.noItems || p.CCed || p.HeldItem.ModItem is not ChainCasterStaff staff ||
            source != null && source != p.HeldItem || age >= Projectile.ai[2] || !Main.npc.IndexInRange(id))
        { Projectile.Kill(); return; }
        source ??= p.HeldItem;
        NPC target = Main.npc[id];
        if (age == 0) targetType = target.type;
        bool valid = target.type == targetType && target.CanBeChasedBy(Projectile);
        int duration = Math.Clamp((int)Projectile.ai[2], 1, 180);
        float fraction = staff.Kind switch
        {
            ChainKind.Pudding => .4f / 1.333f,
            ChainKind.Leizi => .333f,
            _ => Mode == 2 ? .1f / 1.333f : .433f / 2.333f
        };
        int release = Math.Min(duration - 1, (int)MathF.Round(duration * fraction));
        if (age <= release && valid) aim = target.Center;
        if (age == 0 && !valid) aim = p.MountedCenter + Vector2.UnitX * p.direction;
        int dir = aim.X >= p.Center.X ? 1 : -1;
        p.ChangeDir(dir);
        p.heldProj = Projectile.whoAmI;
        Projectile.Center = p.MountedCenter;
        phase = (age - release) / (float)duration;
        float wind = age < release ? MathF.Sin(MathHelper.Pi * age / release) : 0;
        float snap = phase >= 0 ? MathF.Sin(phase * 12f) * MathF.Exp(-phase * 6f) : 0;
        float direction = (aim - p.MountedCenter).SafeNormalize(Vector2.UnitX * dir).ToRotation();
        float swing = (.43f + wind * .6f - snap * .5f) * dir * p.gravDir;
        float arm = direction - swing * .65f;
        p.SetCompositeArmFront(true, Player.CompositeArmStretchAmount.Full, arm * p.gravDir - MathHelper.PiOver2);
        hand = p.MountedCenter + arm.ToRotationVector2() * 12;
        bool vertical = staff.Kind == ChainKind.Leizi;
        grip = vertical ? new(.5f,.73f) : new(.19f,.81f);
        scale = vertical ? .39f : 1f;
        float shaft = direction - swing;
        angle = shaft + (vertical ? MathHelper.PiOver2 : MathHelper.PiOver4) * dir * p.gravDir;
        if (dir < 0) angle -= MathHelper.Pi;
        tip = hand + shaft.ToRotationVector2() * (staff.Kind switch
        {
            ChainKind.Leizi => 44, ChainKind.Pudding => 48, _ => 51
        });

        if (age++ != release || p.whoAmI != Main.myPlayer) return;
        if (!valid || !PassengerTargeting.ClearPath(p.MountedCenter, target.Center))
            target = PassengerTargeting.FindInitialTarget(p, aim, staff.Reach(Mode));
        if (target == null) return;
        var wp = p.GetModPlayer<WeaponPlayer>();
        int mode = Mode;
        int damage = Projectile.damage;
        if (staff.Kind == ChainKind.Passenger && mode == 1)
        {
            if (wp.Skill != 0 || wp.StockCount <= 0) mode = 0;
            else
            {
                int rank = ChainCasterStaff.Rank(wp);
                damage = (int)MathF.Round(damage * (rank == 9 ? 2.5f : 1.5f + rank * .1f));
                wp.DelStockCount();
            }
        }
        PassengerChainDischarge.Start(Projectile, staff, mode, tip, target, damage);
    }

    public override bool PreDraw(ref Color lightColor)
    {
        Player p = Main.player[Projectile.owner];
        if (age == 0 || p.HeldItem.ModItem is not ChainCasterStaff staff) return false;
        var sprite = TextureAssets.Item[p.HeldItem.type].Value;
        var flip = (p.direction < 0 ? SpriteEffects.FlipHorizontally : SpriteEffects.None) |
            (p.gravDir < 0 ? SpriteEffects.FlipVertically : SpriteEffects.None);
        Vector2 origin = sprite.Size() * new Vector2(p.direction < 0 ? 1 - grip.X : grip.X,
            p.gravDir < 0 ? 1 - grip.Y : grip.Y);
        Main.EntitySpriteDraw(sprite, hand - Main.screenPosition, null, Color.White, angle, origin, scale, flip);
        ChainArt.Charge(staff.Kind, tip, phase, Mode);
        return false;
    }
}
