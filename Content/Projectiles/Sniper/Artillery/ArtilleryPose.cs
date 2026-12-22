using System;
using ArknightsMod.Content.Items.Weapons.Sniper.Catapult;
using ArknightsMod.Content.Items.Weapons.Sniper.Meteorite;
using ArknightsMod.Content.Projectiles.Sniper.Catapult;
using ArknightsMod.Content.Projectiles.Sniper.Meteorite;
using ArknightsMod.Content.Projectiles.Sniper.Fiammetta;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.Sniper.Artillery;

// Both launchers use the hand track and release frame of Fiammetta's ordinary shot.
// ai[0..1] store the selected world point, ai[2] is the blast radius or skill mode.
public abstract class ArtilleryPose : ModProjectile
{
    protected abstract bool Meteorite { get; }
    protected abstract float LaunchSpeed { get; }
    protected abstract float Drop { get; }
    private const int Release = 12;
    public override void SetDefaults()
    {
        Projectile.width = 48; Projectile.height = 24;
        Projectile.timeLeft = Release + 38; Projectile.penetrate = -1;
        Projectile.tileCollide = false; Projectile.ignoreWater = true;
        Projectile.netImportant = true;
    }
    public override bool? CanDamage() => false;
    public override bool ShouldUpdatePosition() => false;

    public override void AI()
    {
        Player owner = Main.player[Projectile.owner];
        if (!owner.active || owner.dead || owner.noItems || owner.CCed ||
            (Meteorite ? owner.HeldItem.ModItem is not MeteoriteCannon : owner.HeldItem.ModItem is not CatapultLauncher))
        { Projectile.Kill(); return; }

        int age = (int)Projectile.localAI[0]++;
        Vector2 target = new(Projectile.ai[0], Projectile.ai[1]);
        Vector2 aim = Projectile.velocity.SafeNormalize(Vector2.UnitX * owner.direction);
        var basis = CastAim.From(aim, target.X < owner.Center.X ? -1 : 1, owner.gravDir);
        Vector3 motion = FiammettaMotion.Pose(0, FiammettaMotion.Clock(0, age < Release, age, age - Release));
        Vector2 offset = basis.Map(new Vector2(16 + motion.X, .8f + motion.Y));
        float arm = owner.gravDir * offset.SafeNormalize(aim).ToRotation() - MathHelper.PiOver2;
        owner.ChangeDir(basis.Face);
        owner.heldProj = Projectile.whoAmI;
        const Player.CompositeArmStretchAmount stretch = Player.CompositeArmStretchAmount.Full;
        owner.SetCompositeArmFront(true, stretch, arm);
        owner.SetCompositeArmBack(true, Player.CompositeArmStretchAmount.ThreeQuarters, arm - .31f * basis.Face);
        Projectile.Center = owner.GetFrontHandPosition(stretch, arm) + Vector2.UnitY * owner.gfxOffY;
        float tilt = age < Release ? motion.Z : Math.Max(motion.Z, -MathHelper.PiOver2 - basis.Pitch + .035f);
        Projectile.rotation = basis.Axis(tilt).ToRotation();
        Projectile.spriteDirection = basis.Face * basis.GravitySign;
        if (age != Release) return;
        Vector2 muzzle = Mount.Tip(Projectile.Center, Projectile.rotation, Projectile.spriteDirection < 0);
        if (!Main.dedServ)
        {
            ArtilleryMuzzleVisuals.Emit(muzzle, aim, Meteorite ? 1 : 0);
            SoundEngine.PlaySound(Meteorite ? MeteoriteCannon.FireSound :
                Terraria.ID.SoundID.Item61 with { Volume = .55f, Pitch = -.15f, MaxInstances = 3 }, muzzle);
        }
        if (Projectile.owner != Main.myPlayer) return;
        float gravity = Drop * owner.gravDir;
        Vector2 velocity = aim * LaunchSpeed;
        int shell = Projectile.NewProjectile(Projectile.GetSource_FromThis(), FirearmMount.Safe(owner, muzzle), velocity,
            Meteorite ? ModContent.ProjectileType<MeteoriteShell>() : ModContent.ProjectileType<CatapultShell>(),
            Projectile.damage, Projectile.knockBack, Projectile.owner, gravity, Math.Max(8,Vector2.Distance(muzzle,target)/LaunchSpeed), Projectile.ai[2]);
        if (Main.projectile.IndexInRange(shell)) Main.projectile[shell].CritChance = owner.GetWeaponCrit(owner.HeldItem);
    }
    private FirearmMount Mount => Meteorite ? new(22, 33, 93, 19, 54f / 94) : new(11, 19, 36, 11, 48f / 36);

    public override bool PreDraw(ref Color lightColor)
    {
        Texture2D texture = TextureAssets.Projectile[Type].Value;
        SpriteEffects flip = SpriteEffects.None;
        if (Projectile.spriteDirection < 0) flip |= SpriteEffects.FlipVertically;
        Main.EntitySpriteDraw(texture, Projectile.Center - Main.screenPosition, null, lightColor,
            Projectile.rotation, Mount.Origin(texture, Projectile.spriteDirection < 0), Mount.Scale, flip);
        return false;
    }
}
