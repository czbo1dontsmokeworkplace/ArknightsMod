using System;
using System.Collections.Generic;
using ArknightsMod.Content.Items.Weapons.Charged;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Items.Weapons.Endfield.Yvonne;

public sealed class ArtsTyrant : ModItem
{
    internal const string Sprite = "ArknightsMod/Content/Items/Weapons/Endfield/Yvonne/艺术暴君";
    private bool pickingAmmo;

    public override string Texture => Sprite;

    public override void SetDefaults()
    {
        Item.width = 48;
        Item.height = 26;
        Item.damage = 164;
        Item.DamageType = DamageClass.Ranged;
        Item.knockBack = 1.75f;
        Item.useStyle = ItemUseStyleID.Shoot;
        Item.useTime = Item.useAnimation = 11;
        Item.shoot = ProjectileID.Bullet;
        Item.shootSpeed = 9;
        Item.useAmmo = AmmoID.Bullet;
        Item.noMelee = true;
        Item.noUseGraphic = true;
        Item.autoReuse = true;
        Item.rare = ItemRarityID.Yellow;
        Item.value = Item.sellPrice(gold: 7);
    }

    public override void AddRecipes() => EndfieldRecipes.Register(this);

    public override bool AltFunctionUse(Player player) => true;
    public override bool CanUseItem(Player player) => false;
    public override bool CanConsumeAmmo(Item ammo, Player player) => pickingAmmo;

    internal bool PickRound(Player player, out int type, out float speed, out int damage, out float push, out int ammo)
    {
        pickingAmmo = true;
        try
        {
            return player.PickAmmo(Item, out type, out speed, out damage, out push, out ammo);
        }
        finally
        {
            pickingAmmo = false;
        }
    }

    public override void HoldItem(Player player)
    {
        if (player.whoAmI != Main.myPlayer || player.dead) return;
        int held = ModContent.ProjectileType<ArtsTyrantHoldout>();
        if (player.ownedProjectileCounts[held] == 0)
            Projectile.NewProjectile(player.GetSource_ItemUse(Item), player.MountedCenter,
                (Main.MouseWorld - player.MountedCenter).SafeNormalize(Vector2.UnitX * player.direction),
                held, 0, 0f, player.whoAmI, player.selectedItem);
    }

    public override void ModifyTooltips(List<TooltipLine> tooltips)
    {
        string key = ArknightsKeybinds.SkillActivateKeyDisplay;
        if (string.IsNullOrWhiteSpace(key)) key = Language.GetTextValue("Mods.ArknightsMod.ArtsTyrant.Unbound");
        foreach (var line in tooltips)
            if (line.Mod == "Terraria" && line.Name.StartsWith("Tooltip", StringComparison.Ordinal))
                line.Text = line.Text.Replace("{SkillKey}", key);
    }

    public override void Unload() => ArtsTyrantVisuals.Unload();
}

public sealed class ArtsTyrantHoldout : ModProjectile, IEndfieldFx
{
    private Item boundItem;
    private Vector2 lastSyncedAim;
    private int lastShot, winding, priming, spinning, finishing;
    private Pistol front, back;
    private struct Pistol
    {
        public Vector2 Grip, Muzzle;
        public Player.CompositeArmStretchAmount Stretch;
        public float Rotation;
        public int Age, Stamp;
        public ArtsShot Kind => (ArtsShot)(Stamp & 15);
    }

    // The synchronized event counter also tracks hand parity across five-shot cycles.
    private bool BackNext => ((int)Projectile.ai[1] & 16) != 0;
    private bool State(int bit) => ((int)Projectile.ai[2] & bit) != 0;
    private Player Owner => Main.player[Projectile.owner];
    private float Facing => Owner.direction * Owner.gravDir;
    private Vector2 Axis => Projectile.velocity.SafeNormalize(Vector2.UnitX);
    private float Arm(float rotation, bool rear, bool lowered) =>
        rotation * Owner.gravDir + ((rear ? -.44f : .22f) + (lowered ? .25f : 0)) * Facing - MathHelper.PiOver2;
    private Vector2 RestGrip(float rotation, bool rear, bool lowered, Player.CompositeArmStretchAmount stretch)
    {
        float arm = Arm(rotation, rear, lowered);
        return (rear ? Owner.GetBackHandPosition(stretch, arm) : Owner.GetFrontHandPosition(stretch, arm))
            + Vector2.UnitY * Owner.gfxOffY;
    }
    private Vector2 Offset(Vector2 axis, float forward, float up) =>
        axis * forward + new Vector2(-axis.Y, axis.X) * (up * Facing);

    public override string Texture => ArtsTyrant.Sprite;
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
        Player owner = Owner;
        bool local = owner.whoAmI == Main.myPlayer;
        if (!owner.active || owner.dead || owner.HeldItem.ModItem is not ArtsTyrant gun ||
            owner.selectedItem != (int)Projectile.ai[0] || local && boundItem != null && !ReferenceEquals(owner.HeldItem, boundItem))
        {
            Projectile.Kill();
            return;
        }
        boundItem ??= owner.HeldItem;
        if (local)
        {
            Vector2 aim = (Main.MouseWorld - owner.MountedCenter).SafeNormalize(Axis);
            if (Vector2.DistanceSquared(aim, lastSyncedAim) > .0003f)
            {
                lastSyncedAim = aim;
                Projectile.netUpdate = true;
            }
            Projectile.velocity = aim;
        }
        Vector2 axis = Axis;
        owner.ChangeDir(axis.X < 0 ? -1 : 1);
        if (local)
        {
            var state = owner.GetModPlayer<ArtsTyrantPlayer>();
            ArtsShot shot = state.Control(gun, owner.HeldItem, this, ChargedOperatorWeapon.WorldInputAllowed(owner));
            if (shot != ArtsShot.None)
            {
                // Execution has no projectile leaving the barrel. Keep the next hand.
                int advance = shot == ArtsShot.Execute ? 2 : 1;
                int serial = ((int)Projectile.ai[1] / 16 + advance) & 65535;
                Projectile.ai[1] = (serial << 4) | (int)shot;
                Projectile.netUpdate = true;
            }
            if ((int)Projectile.ai[2] != state.HoldoutFrame)
            {
                Projectile.ai[2] = state.HoldoutFrame;
                Projectile.netUpdate = true;
            }
        }
        front.Age++;
        back.Age++;
        winding = State(8) ? winding + 1 : 0;
        priming = State(128) || State(32) ? priming + 1 : 0;
        spinning = State(16) ? spinning + 1 : 0;
        finishing = State(256) ? finishing + 1 : 0;
        if (lastShot != (int)Projectile.ai[1])
        {
            lastShot = (int)Projectile.ai[1];
            var kind = (ArtsShot)(lastShot & 15);
            if (kind != ArtsShot.Execute)
            {
                ref Pistol fired = ref (BackNext ? ref front : ref back);
                fired.Stamp = lastShot;
                fired.Age = 0;
            }
            if (!Main.dedServ) ArtsTyrantVisuals.Report(owner.MountedCenter, kind);
        }

        Pose(ref front, axis, false);
        Pose(ref back, axis, true);
        Projectile.Center = front.Grip;
        Projectile.rotation = front.Rotation;
        owner.heldProj = Projectile.whoAmI;
        owner.itemRotation = (axis * owner.direction).ToRotation();
        owner.SetCompositeArmFront(true, front.Stretch, Arm(front.Rotation, false, State(512)));
        owner.SetCompositeArmBack(true, back.Stretch, Arm(back.Rotation, true, State(512)));
        Projectile.timeLeft = 4;
    }

    internal void Aim(bool lowered, out Vector2 muzzle, out Vector2 direction)
    {
        Vector2 axis = Axis;
        Vector2 origin = Owner.MountedCenter;
        Vector2 wanted = RestGrip(axis.ToRotation(), BackNext, lowered, Player.CompositeArmStretchAmount.Full) + Offset(axis, 38, -12);
        muzzle = origin + Collision.TileCollision(origin - new Vector2(3), wanted - origin, 6, 6, true, true);
        // Both barrels fire parallel to the player's aim, even with the cursor inside the grip.
        direction = axis;
    }

    private void Pose(ref Pistol pistol, Vector2 axis, bool rear)
    {
        bool heavy = pistol.Kind is ArtsShot.Heavy or ArtsShot.Finish;
        bool rapid = pistol.Kind == ArtsShot.Rapid;
        // Begin recoil after the firing frame so the flash and the projectile share a muzzle.
        float kick = pistol.Stamp != 0 && pistol.Age is > 0 and < 36
            ? MathF.Exp(-(pistol.Age - 1) * (heavy ? .17f : .32f)) : 0;
        float recoil = (heavy ? 11 : rapid ? 3 : 6) * kick;
        float lift = (heavy ? .36f : rapid ? .07f : .18f) * kick;
        if (rear == BackNext && winding > 0) lift = .92f * MathF.Sin(Math.Min(1, winding / 23f) * MathHelper.Pi);
        else if (spinning is > 0 and < 6) lift = 1.25f * (1 - spinning / 6f);
        else if (rear == BackNext && priming > 0) lift = .16f * MathF.Sin(priming * .15f);
        pistol.Stretch = recoil > 6 ? Player.CompositeArmStretchAmount.Quarter :
            recoil > 1.6f ? Player.CompositeArmStretchAmount.ThreeQuarters : Player.CompositeArmStretchAmount.Full;
        pistol.Rotation = axis.ToRotation() - lift * Facing;
        pistol.Grip = RestGrip(pistol.Rotation, rear, State(512), pistol.Stretch);
        pistol.Muzzle = pistol.Grip + Offset(pistol.Rotation.ToRotationVector2(), 38, -12);
        if (pistol.Stamp != 0 && pistol.Age < 6 && !Main.dedServ)
            Lighting.AddLight(pistol.Muzzle, new Vector3(.55f, .27f, .55f) * (pistol.Age == 0 ? 1 : kick));
    }

    private static void DrawFlash(in Pistol pistol)
    {
        if (pistol.Stamp != 0 && pistol.Age < 13)
            ArtsTyrantVisuals.Muzzle(pistol.Muzzle, pistol.Rotation.ToRotationVector2(), pistol.Kind, pistol.Age, pistol.Stamp);
    }

    public void DrawEndfieldFx()
    {
        Vector2 muzzle = BackNext ? back.Muzzle : front.Muzzle;
        Vector2 c = Owner.MountedCenter;
        if (Owner.whoAmI == Main.myPlayer) Owner.GetModPlayer<ArtsTyrantPlayer>().DrawStatus();
        DrawFlash(front);
        DrawFlash(back);
        if (winding > 0)
        {
            ArtsTyrantVisuals.Orb(muzzle, 12 + winding * .88f, winding * .27f);
            ArtsTyrantVisuals.Swirl(c, new Vector2(54, 14), winding * .3f, .12f * Facing, 13,
                ArtsTyrantVisuals.Aqua, .8f, 5.8f);
        }
        if (priming > 0 || finishing > 0)
            ArtsTyrantVisuals.Windup(muzzle, Axis, Math.Min(1, Math.Max(priming, finishing) / 23f));
        if (spinning > 0) ArtsTyrantVisuals.Barrage(c, spinning, finishing);
        if (front.Kind == ArtsShot.Finish && front.Age < 24) ArtsTyrantVisuals.Pillar(c, 165, front.Age / 24f);
        if (back.Kind == ArtsShot.Finish && back.Age < 24) ArtsTyrantVisuals.Pillar(c, 165, back.Age / 24f);
    }

    public override bool PreDraw(ref Color lightColor)
    {
        var texture = TextureAssets.Projectile[Type].Value;
        bool flip = Facing < 0;
        Vector2 grip = new(9, flip ? 6 : 20);
        var orientation = flip ? SpriteEffects.FlipVertically : SpriteEffects.None;
        Color tint = Color.Lerp(lightColor, Color.White, .36f);
        Main.EntitySpriteDraw(texture, back.Grip - Main.screenPosition, null, tint * .83f,
            back.Rotation, grip, 1f, orientation);
        Main.EntitySpriteDraw(texture, front.Grip - Main.screenPosition, null, tint,
            front.Rotation, grip, 1f, orientation);
        if (winding > 0) ArtsTyrantVisuals.Device(BackNext ? back.Muzzle : front.Muzzle,
            .52f + winding * .031f, winding * .18f);
        if (spinning > 0) ArtsTyrantVisuals.Assistants(Owner.MountedCenter, spinning, finishing);
        return false;
    }
}

