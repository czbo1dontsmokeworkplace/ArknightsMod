using System;
using ArknightsMod.Content.Items.Weapons.Caster.Gitano;
using ArknightsMod.Content.Items.Weapons.Caster.Lava;
using ArknightsMod.Content.Items.Weapons.Caster.Mostima;
using ArknightsMod.Content.Items.Weapons.Caster.Skyfire;
using ArknightsMod.Players;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.Caster.SpreadArts;

// A visual-only cast. Mostima reuses the same poses inside her existing channel.
public sealed class StaffCast : ModProjectile
{
    public override string Texture => "Terraria/Images/MagicPixel";
    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 2;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.timeLeft = 121;
    }
    public override bool? CanDamage() => false;
    public override bool? CanCutTiles() => false;
    public override bool ShouldUpdatePosition() => false;

    internal static void Begin(Player owner, IEntitySource source)
    {
        if (owner.whoAmI != Main.myPlayer) return;
        int type = ModContent.ProjectileType<StaffCast>();
        if (owner.ownedProjectileCounts[type] > 0)
            foreach (var prior in Main.ActiveProjectiles)
                if (prior.owner == owner.whoAmI && prior.type == type) prior.Kill();
        Vector2 axis = (Main.MouseWorld - owner.MountedCenter).SafeNormalize(Vector2.UnitX * owner.direction);
        Projectile.NewProjectile(source, owner.MountedCenter, axis, type, 0, 0, owner.whoAmI,
            owner.HeldItem.type, Math.Clamp(owner.itemAnimationMax, 6, 120), owner.GetModPlayer<WeaponPlayer>().SkillActive ? 1 : 0);
    }

    public override void AI()
    {
        Player owner = Main.player[Projectile.owner];
        if (!owner.active || owner.noItems || owner.CCed || owner.dead || owner.HeldItem.type != (int)Projectile.ai[0] ||
            ++Projectile.localAI[0] > Projectile.ai[1])
        { Projectile.Kill(); return; }
        Projectile.Center = owner.MountedCenter;
        owner.heldProj = Projectile.whoAmI;
        Apply(owner, Projectile.velocity, Projectile.localAI[0] / Projectile.ai[1], Projectile.ai[2] > 0, null);
    }
    public override bool PreDraw(ref Color lightColor)
    {
        Player owner = Main.player[Projectile.owner];
        if (owner.HeldItem.type == (int)Projectile.ai[0])
            Apply(owner, Projectile.velocity, Projectile.localAI[0] / Projectile.ai[1], Projectile.ai[2] > 0, lightColor);
        return false;
    }

    internal static void Apply(Player owner, Vector2 direction, float progress, bool skill, Color? light)
    {
        var item = owner.HeldItem;
        bool high = item.ModItem is SkyfireStaff or GitanoOrb or MostimaStaff;
        var aim = CastAim.From(direction, owner.direction, owner.gravDir);
        aim = aim with { Pitch = aim.Pitch * .7f };
        var k = StaffMotion.Sample(high, skill, progress);
        float Arm(Vector2 point) => aim.Map(point).ToRotation() * aim.GravitySign - MathHelper.PiOver2;
        float front = Arm(k.Front);
        const Player.CompositeArmStretchAmount stretch = Player.CompositeArmStretchAmount.Full;
        if (light == null)
        {
            owner.ChangeDir(aim.Face);
            owner.SetCompositeArmFront(true, stretch, front);
            owner.SetCompositeArmBack(true, Player.CompositeArmStretchAmount.ThreeQuarters, Arm(k.Back));
            return;
        }
        var tex = TextureAssets.Item[item.type].Value;
        Vector2 grip = tex.Size() * (item.ModItem switch
        {
            GitanoOrb => new Vector2(.42f, .71f),
            Lava_Dagger => new Vector2(.34f, .65f),
            MostimaStaff => new Vector2(.22f, .78f),
            _ => new Vector2(.35f, .69f)
        });
        Vector2 hand = owner.GetFrontHandPosition(stretch, front) + Vector2.UnitY * owner.gfxOffY;
        Main.EntitySpriteDraw(tex, hand - Main.screenPosition, null, light.Value, aim.SpriteRotation(k.Tilt, 0),
            aim.TextureGrip(grip, tex.Width, tex.Height), item.scale, aim.Effects);
    }
}
