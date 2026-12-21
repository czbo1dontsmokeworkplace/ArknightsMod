using System;
using ArknightsMod.Content.Items.Weapons.BlastCasters;
using ArknightsMod.Players;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.BlastCasters;

public sealed partial class BlastCasterHoldout : ModProjectile
{
    private float shotClock;
    private int volley, ticks;
    // Game ticks of continuous left-click spraying by this holdout. Drives the flame -> laser sequence.
    private int sprayTicks;
    private int ItemType = -1;
    private BlastCasterWeapon chargeWeapon;
    internal void BindCharge(BlastCasterWeapon weapon) => chargeWeapon = weapon;
    internal bool IsBoundToOther(BlastCasterWeapon weapon) => chargeWeapon != null && !ReferenceEquals(chargeWeapon, weapon);
    public override string Texture => BlastCasterRules.GunTexture;
    internal BlastCasterKind Kind => (BlastCasterKind)(int)Projectile.ai[0];
    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 16; Projectile.tileCollide = false;
        Projectile.ignoreWater = true; Projectile.penetrate = -1; Projectile.timeLeft = 2;
        Projectile.netImportant = true;
    }
    public override bool? CanDamage() => false;
    public override bool ShouldUpdatePosition() => false;
    internal static Vector2 GripPosition(Player owner, Vector2 aim) => owner.RotatedRelativePoint(owner.MountedCenter) + aim * 8f;
    internal static Vector2 Muzzle(Player owner, Vector2 aim, BlastCasterKind kind)
        => GripPosition(owner, aim) + BlastCasterRules.MuzzleOffset(kind == BlastCasterKind.Ifrit ? new Vector2(108, 24) : new Vector2(72, 24), kind,
            aim.ToRotation(), aim.X >= 0 ? 1 : -1);
    public override void AI()
    {
        Player owner = Main.player[Projectile.owner];
        if (!owner.active || owner.dead || owner.noItems || owner.CCed
            || owner.HeldItem.ModItem is not BlastCasterWeapon weapon || weapon.Kind != Kind
            || (ItemType >= 0 && owner.HeldItem.type != ItemType))
        { Projectile.Kill(); return; }
        ItemType = owner.HeldItem.type;
        bool local = owner.whoAmI == Main.myPlayer;
        if (local && (Quasar ? IsBoundToOther(weapon) || !BlastCasterPlayer.WorldReady(owner)
            : !owner.channel || !Main.hasFocus || Main.playerInventory || Main.blockInput || Main.drawingPlayerChat))
        { Projectile.Kill(); return; }
        ticks++;
        if (!Quasar) sprayTicks++;
        Vector2 aim = Projectile.velocity.SafeNormalize(Vector2.UnitX * owner.direction);
        if (local && Quasar)
        {
            if (Projectile.ai[2] >= 0)
            {
                aim = (Main.MouseWorld - owner.MountedCenter).SafeNormalize(aim);
                Projectile.velocity = aim;
                if (ticks % 5 == 0) Projectile.netUpdate = true;
            }
        }
        else if (local)
        {
            Projectile relay = Kind == BlastCasterKind.Aphrissa ? AphrissaRelay.Find(owner) : null;
            Vector2 target = relay?.Center ?? Main.MouseWorld;
            Vector2 next = (target - owner.MountedCenter).SafeNormalize(aim);
            int mode = owner.GetModPlayer<BlastCasterPlayer>().Mode(weapon);
            int rank = owner.GetModPlayer<BlastCasterPlayer>().Rank;
            if (Vector2.DistanceSquared(next, aim) > .0004f || Projectile.ai[1] != mode || Projectile.ai[2] != rank)
            {
                Projectile.velocity = next; Projectile.ai[1] = mode; Projectile.ai[2] = rank;
                if (ticks % 4 == 0 || Projectile.localAI[2] != mode)
                { Projectile.netUpdate = true; Projectile.localAI[2] = mode; }
            }
            aim = next;
            if (ticks % 6 == 0) Projectile.netUpdate = true;
        }
        owner.ChangeDir(aim.X >= 0 ? 1 : -1);
        Projectile.Center = GripPosition(owner, aim); Projectile.rotation = aim.ToRotation();
        Projectile.direction = owner.direction; Projectile.timeLeft = 2;
        owner.heldProj = Projectile.whoAmI;
        if (!Quasar || Projectile.ai[2] >= 0) owner.itemTime = owner.itemAnimation = 2;
        owner.itemRotation = (aim * owner.direction).ToRotation();
        owner.SetCompositeArmFront(true, Player.CompositeArmStretchAmount.Full, Projectile.rotation - MathHelper.PiOver2);
        Vector2 muzzle = Muzzle(owner, aim, Kind);
        if (Quasar) { UpdateQuasar(owner, weapon, muzzle, aim, local); return; }
        if (local)
        {
            if (!owner.HasAmmo(weapon.Item)) { Projectile.Kill(); return; }
            shotClock -= owner.GetWeaponAttackSpeed(weapon.Item) * BlastCasterRules.RateMultiplier(Kind, (int)Projectile.ai[1], (int)Projectile.ai[2]);
            if (shotClock <= 0)
            {
                Fire(owner, weapon, muzzle, aim);
                shotClock += Math.Max(1, weapon.Item.useTime);
            }
        }
        if (ticks % 18 == 1 && BlastCasterVisuals.Visible(muzzle))
            SoundEngine.PlaySound((Kind == BlastCasterKind.Aphrissa && sprayTicks > BlastCasterRules.FlameLeadTicks ? SoundID.Item93 : SoundID.Item34)
                with { Volume = .22f, Pitch = Kind == BlastCasterKind.Ifrit ? -.15f : .12f, MaxInstances = 3 }, muzzle);
    }
    private void Fire(Player owner, BlastCasterWeapon weapon, Vector2 muzzle, Vector2 aim)
    {
        if (!weapon.PickGel(owner, BlastCasterRules.ConsumesGel(volley), out int damage, out float knockback, out int ammo))
        { Projectile.Kill(); return; }
        volley++;
        var skills = owner.GetModPlayer<WeaponPlayer>();
        var runtime = owner.GetModPlayer<BlastCasterPlayer>();
        int rank = runtime.Rank, mode = runtime.Mode(weapon);
        if (skills.CurrentSkill?.Key.Item == weapon.Name && BlastCasterRules.ChargedShot(Kind, skills.Skill) && skills.StockCount > 0)
        { mode = 2; skills.DelStockCount(); }
        damage = Math.Max(1, (int)(damage * BlastCasterRules.DamageMultiplier(Kind, mode, rank)));
        var source = owner.GetSource_ItemUse_WithPotentialAmmo(weapon.Item, ammo);
        FireFlame(owner, weapon, source, muzzle, aim, damage, knockback, mode);
        if (sprayTicks <= BlastCasterRules.FlameLeadTicks) return;
        float brightness = BlastCasterRules.LaserBrightness(sprayTicks);
        if (Kind == BlastCasterKind.Aphrissa)
        {
            Vector2 offset = muzzle - owner.MountedCenter;
            Vector2 barrelAxis = offset.SafeNormalize(aim);
            if (AphrissaTerrainRay.Hit(owner.MountedCenter, barrelAxis, offset.Length(), out float wall, out _))
                muzzle = owner.MountedCenter + barrelAxis * Math.Max(0f, wall - .05f);
            Projectile beam = Projectile.NewProjectileDirect(source, muzzle, aim * BlastCasterRules.OpticalStep,
                ModContent.ProjectileType<AphrissaBeamPacket>(), damage, knockback, owner.whoAmI, mode);
            if (beam.ModProjectile is AphrissaBeamPacket refracted) refracted.SetBrightness(brightness);
            beam.CritChance = owner.GetWeaponCrit(weapon.Item);
            return;
        }
        if (Kind == BlastCasterKind.Ifrit && mode == 3)
        {
            int size = (int)MathF.Ceiling(BlastCasterRules.FluxContactRadius * 2 * BlastCasterRules.ShotSize(Kind, mode));
            muzzle = owner.MountedCenter + Collision.TileCollision(owner.MountedCenter - new Vector2(size * .5f),
                muzzle - owner.MountedCenter, size, size, true, true);
        }
        Projectile shot = Projectile.NewProjectileDirect(source, muzzle, aim * BlastCasterRules.ShotStep(Kind, mode),
            ModContent.ProjectileType<BlastCasterFluxPacket>(), damage, knockback, owner.whoAmI, mode, -1, -1);
        if (shot.ModProjectile is BlastCasterFluxPacket packet)
        {
            packet.Configure(Kind, Main.MouseWorld, -1);
            packet.SetBrightness(brightness);
        }
        shot.CritChance = owner.GetWeaponCrit(weapon.Item);
    }
    private void FireFlame(Player owner, BlastCasterWeapon weapon, Terraria.DataStructures.IEntitySource source,
        Vector2 muzzle, Vector2 aim, int damage, float knockback, int mode)
    {
        // Do not let the barrel spawn a flame on the far side of a thin wall.
        if (!BlastCasterRules.FlamePassesWalls(Kind, mode))
        {
            Vector2 offset = muzzle - owner.MountedCenter;
            Vector2 barrel = offset.SafeNormalize(aim);
            if (AphrissaTerrainRay.Hit(owner.MountedCenter, barrel, offset.Length(), out float wall, out _))
                muzzle = owner.MountedCenter + barrel * Math.Max(0f, wall - 1f);
        }
        Vector2 velocity = aim.RotatedByRandom(Kind == BlastCasterKind.Ifrit ? .061f : .028f) * BlastCasterRules.FlameSpeed(Kind);
        float spacing = BlastCasterRules.Interval(Kind) / Math.Max(.1f, owner.GetWeaponAttackSpeed(weapon.Item)
            * BlastCasterRules.RateMultiplier(Kind, (int)Projectile.ai[1], (int)Projectile.ai[2]));
        Projectile flame = Projectile.NewProjectileDirect(source, muzzle, velocity,
            ModContent.ProjectileType<BlastCasterSprayFlame>(), damage, knockback, owner.whoAmI, (int)Kind, mode, spacing);
        flame.CritChance = owner.GetWeaponCrit(weapon.Item);
        if (Kind == BlastCasterKind.Ifrit && mode == 2)
            IfritScorchField.Ignite(flame, muzzle, aim);
    }
    public override bool PreDraw(ref Color lightColor)
    {
        if (Main.player[Projectile.owner].HeldItem.ModItem is not BlastCasterWeapon weapon || weapon.Kind != Kind)
            return false;
        Texture2D texture = TextureAssets.Item[weapon.Type].Value;
        int facing = Projectile.direction;
        // Follow the rendered grip, including charge vibration and the exact flip at vertical aim.
        Vector2 DrawMuzzle(Vector2 aim) => Kind == BlastCasterKind.Ifrit
            ? Projectile.Center + BlastCasterRules.MuzzleOffset(texture.Size(), Kind, Projectile.rotation, facing)
            : Muzzle(Main.player[Projectile.owner], aim, Kind);
        if (!Quasar && Kind != BlastCasterKind.Aphrissa)
        {
            Player user=Main.player[Projectile.owner];
            Vector2 axis=Projectile.rotation.ToRotationVector2();
            Vector2 start=DrawMuzzle(axis);
            int mode=(int)Projectile.ai[1];
            float reach=Math.Min(BlastCasterRules.FlightRange(Kind,mode),
                ticks*BlastCasterRules.OpticalStep*BlastCasterRules.OpticalUpdates);
            if(Kind==BlastCasterKind.Ifrit && mode==3 || !BlastCasterRules.LaserPassesWalls(Kind))
            {
                var offset=start-user.MountedCenter;
                float radius=BlastCasterRules.FluxContactRadius*BlastCasterRules.ShotSize(Kind,mode);
                int diameter=(int)MathF.Ceiling(radius*2);
                start=user.MountedCenter+Collision.TileCollision(user.MountedCenter-new Vector2(radius),offset,diameter,diameter,true,true);
                if(AphrissaTerrainRay.Hit(start,axis,reach,out float stop,out _))reach=Math.Min(reach,stop);
            }
            float laserLight = BlastCasterRules.LaserBrightness(sprayTicks);
            if (laserLight > 0f)
                BlastCasterFluxTrail.Stream(start,axis,reach,Kind,BlastCasterRules.ShotSize(Kind,mode),ticks,laserLight);
        }
        if (!Quasar)
            BlastCasterSprayFlame.DrawNozzleJet(DrawMuzzle(Projectile.velocity.SafeNormalize(Vector2.UnitX)),
                Projectile.rotation.ToRotationVector2(), Kind, sprayTicks);
        Vector2 origin = BlastCasterRules.Grip * texture.Size();
        if (facing < 0) origin.Y = texture.Height - origin.Y;
        Main.spriteBatch.End();
        Main.spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.NonPremultiplied, SamplerState.LinearClamp,
            DepthStencilState.None, RasterizerState.CullNone, null, Main.GameViewMatrix.TransformationMatrix);
        Main.spriteBatch.Draw(texture, Projectile.Center - Main.screenPosition, null, lightColor,
            Projectile.rotation, origin, BlastCasterRules.GunWidth(Kind) / texture.Width,
            facing < 0 ? SpriteEffects.FlipVertically : SpriteEffects.None, 0);
        BlastCasterVisuals.RestoreBatch();
        if (Quasar && Projectile.ai[2] > 0)
            DrawQuasar(DrawMuzzle(Projectile.velocity) - Main.screenPosition);
        return false;
    }
}
