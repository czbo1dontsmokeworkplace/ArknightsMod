using System;
using ArknightsMod.Content.OperatorSupport;
using ArknightsMod.Content.Projectiles.Charged;
using ArknightsMod.Content.Projectiles;
using ArknightsMod.Players;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.Localization;
using Terraria.Audio;

namespace ArknightsMod.Content.Items.Weapons.Charged;

public abstract class ChargedOperatorWeapon : ExpansionWeaponBase
{
    public abstract ChargedOperatorKind Kind { get; }
    protected abstract int PlaceholderItem { get; }
    protected abstract int Rarity { get; }
    // Explicit placeholder: only vanilla textures, replaced here when original art is available.
    public override string Texture => "Terraria/Images/Item_" + PlaceholderItem;
    internal bool Melee => ChargedOperatorRules.IsMelee(Kind);
    private bool consumingAmmo;
    private Vector2 remoteAim;
    private int lastRemoteAnimation;
    public override void SetStaticDefaults()
    {
        Item.ResearchUnlockCount = 1;
        if (Melee) ItemID.Sets.ItemsThatAllowRepeatedRightClick[Type] = true;
    }
    public override void SetDefaults()
    {
        Item.width = 52; Item.height = 52;
        Item.damage = EliteDamage[0];
        Item.DamageType = Melee ? DamageClass.Melee : DamageClass.Ranged;
        Item.useStyle = Melee ? ItemUseStyleID.Swing : ItemUseStyleID.Shoot;
        Item.useTime = Item.useAnimation = Melee ? DreadnoughtRules.BaseSwingTicks : 60;
        Item.noMelee = true; Item.noUseGraphic = Melee;
        Item.channel = false;
        Item.autoReuse = true;
        Item.useTurn = Melee;
        Item.knockBack = Melee ? 6f : 4f;
        Item.shootSpeed = 16f;
        Item.shoot = Melee ? ModContent.ProjectileType<DreadnoughtSwing>() : ProjectileID.Bullet;
        Item.useAmmo = Melee ? 0 : AmmoID.Bullet;
        Item.rare = Rarity;
        Item.value = Item.sellPrice(silver: 30 * (Rarity + 1));
        if (!Melee) Item.UseSound = new SoundStyle("ArknightsMod/Assets/Sounds/ChargedSniper/NitroFire") { Volume = .55f };
    }
    public override ModItem Clone(Item newEntity)
    {
        var clone = (ChargedOperatorWeapon)base.Clone(newEntity);
        clone.consumingAmmo = false;
        clone.lastRemoteAnimation = 0;
        clone.remoteAim = Vector2.Zero;
        return clone;
    }
    public override bool CanConsumeAmmo(Item ammo, Player player) => consumingAmmo || !Melee && player.altFunctionUse != 2;
    public override bool AltFunctionUse(Player player) => true;
    public override float UseSpeedMultiplier(Player player)
    {
        if (!Melee) return 1f;
        int skill = ChargedOperatorPlayer.ActiveSkill(player);
        bool swift = Kind is ChargedOperatorKind.Franka or ChargedOperatorKind.NearlRadiant && skill == 1;
        return swift ? 4f / 3f : 1f;
    }
    public override bool MeleePrefix() => Melee;
    public override void ModifyWeaponCrit(Player player, ref float crit)
    {
        if (Melee) crit = player.GetModPlayer<DreadnoughtPlayer>().CritChance(crit);
    }
    internal static bool WorldInputAllowed(Player player)
    {
        if (player.dead || player.noItems || player.CCed) return false;
        // Remote and deployed operators do not use the local cursor or local UI.
        if (player.whoAmI != Main.myPlayer || OperatorWeaponRuntime.IsSurrogate(player)) return true;
        // An open inventory is not itself a UI click. Vanilla marks actual hovered panels on the player.
        return Main.hasFocus && !Main.gameMenu && !Main.mapFullscreen && !Main.blockInput
            && !Main.drawingPlayerChat && !player.mouseInterface
            && player.talkNPC < 0 && player.sign < 0;
    }

    internal static bool SecondaryHeld(Player player) => player.whoAmI == Main.myPlayer
        && (player.controlUseTile || Main.mouseRight || Terraria.GameInput.PlayerInput.Triggers.Current.MouseRight);
    public override void HoldItem(Player player)
    {
        base.HoldItem(player);
        if (!Melee)
        {
            Item.noUseGraphic = false;
            foreach (Projectile p in Main.ActiveProjectiles)
                if (p.owner == player.whoAmI && p.ModProjectile is ChargedOperatorHoldout)
                { Item.noUseGraphic = true; break; }
        }
        if (Melee) return;
        if (player.whoAmI != Main.myPlayer) return;
        var state = player.GetModPlayer<ChargedOperatorPlayer>();
        bool world = WorldInputAllowed(player);
        bool right = SecondaryHeld(player);
        if (!right) state.SuppressSniperRight = false;
        else if (!world || player.tileInteractionHappened) state.SuppressSniperRight = true;
        if (!world || state.Recovery > 0 || ArknightsKeybinds.SkillActivatePressed(player)) return;
        if (!right || state.SuppressSniperRight || player.itemAnimation > 0 || !player.HasAmmo(Item)) return;
        int holdoutType = ModContent.ProjectileType<ChargedOperatorHoldout>();
        foreach (Projectile held in Main.ActiveProjectiles)
        {
            if (held.owner != player.whoAmI || held.type != holdoutType) continue;
            return;
        }
        Vector2 aim = (Main.MouseWorld - player.MountedCenter).SafeNormalize(Vector2.UnitX * player.direction);
        Projectile.NewProjectile(player.GetSource_ItemUse(Item), player.MountedCenter, aim,
            holdoutType, player.GetWeaponDamage(Item), player.GetWeaponKnockback(Item),
            player.whoAmI, (int)Kind);
        Item.noUseGraphic = true;
    }
    public override string GetSkillActivateKeyHint() => string.IsNullOrEmpty(ArknightsKeybinds.SkillActivateKeyDisplay)
        ? Language.GetTextValue("Mods.ArknightsMod.ChargedArsenal.Unbound")
        : Language.GetTextValue("Mods.ArknightsMod.ChargedArsenal.SkillKey", ArknightsKeybinds.SkillActivateKeyDisplay);
    public override void ModifyTooltips(System.Collections.Generic.List<TooltipLine> tooltips)
    {
        base.ModifyTooltips(tooltips);
        if (!Melee && Kind != ChargedOperatorKind.Fartooth)
            tooltips.Add(new TooltipLine(Mod, "ChargedPlaceholder", Language.GetTextValue("Mods.ArknightsMod.ChargedArsenal.Placeholder")));
    }
    // Either button swings a dreadnought weapon. Rifles reserve right hold for the charge projectile.
    public override bool CanUseItem(Player player)
    {
        if (ArknightsKeybinds.SkillActivatePressed(player) || !WorldInputAllowed(player)) return false;
        if (Melee)
        {
            foreach (Projectile swing in Main.ActiveProjectiles)
                if (swing.owner == player.whoAmI && swing.ModProjectile is DreadnoughtSwing) return false;
            return true;
        }
        return player.altFunctionUse != 2 && !SecondaryHeld(player)
            && player.GetModPlayer<ChargedOperatorPlayer>().Recovery == 0
            && player.ownedProjectileCounts[ModContent.ProjectileType<ChargedOperatorHoldout>()] == 0;
    }
    public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position,
        Vector2 velocity, int type, int damage, float knockback)
    {
        if (!Melee)
        {
            if (player.whoAmI == Main.myPlayer)
            {
                int skill = ChargedOperatorPlayer.ActiveSkill(player);
                Vector2 aim = velocity.SafeNormalize(Vector2.UnitX * player.direction);
                var mount = ChargedOperatorHoldout.RifleFor(Kind) with { Scale = player.GetAdjustedItemScale(Item) };
                var tip = mount.Tip(FirearmMount.Hand(player, aim.ToRotation()), aim.ToRotation(), (aim.X < 0 ? -1 : 1) * player.gravDir < 0);
                Vector2 muzzle = FirearmMount.Safe(player, tip);
                int index = Projectile.NewProjectile(source, muzzle, aim * 22, ModContent.ProjectileType<ChargedOperatorShot>(),
                    Math.Max(1, (int)(damage * ChargedOperatorPlayer.DamageMultiplier(Kind, skill))), knockback, player.whoAmI, (int)Kind, 0, skill);
                if (Main.projectile.IndexInRange(index)) Main.projectile[index].CritChance = player.GetWeaponCrit(Item);
                ChargedSniperVisuals.MuzzleBurst(tip, aim, Kind, false);
            }
            return false;
        }
        if (player.whoAmI == Main.myPlayer)
        {
            var state = player.GetModPlayer<DreadnoughtPlayer>();
            int crit = player.GetWeaponCrit(Item);
            bool ready = state.BeginAttack(crit);
            var blade = Projectile.NewProjectileDirect(source, player.MountedCenter, velocity.SafeNormalize(Vector2.UnitX * player.direction),
                ModContent.ProjectileType<DreadnoughtSwing>(),
                Math.Max(1, (int)(damage * ChargedOperatorPlayer.DamageMultiplier(Kind, ChargedOperatorPlayer.ActiveSkill(player)))),
                knockback, player.whoAmI, (int)Kind, 0, ready ? 1 : 0);
            blade.CritChance = crit;
        }
        return false;
    }
    public override Vector2? HoldoutOffset() => Melee ? null : new Vector2(-ChargedOperatorHoldout.RifleFor(Kind).X, 0);
    // UseStyle can run before the composite arm has been set on the first firing frame.
    // Calculate the same angle from input and animation for both hooks.
    private float RifleRotation(Player player)
    {
        if (player.whoAmI != Main.myPlayer)
        {
            // Cache the received aim once per animation; never feed recoil back into next frame's aim.
            if (lastRemoteAnimation == 0 || player.itemAnimation > lastRemoteAnimation)
                remoteAim = (player.itemRotation + (player.direction < 0 ? MathHelper.Pi : 0)).ToRotationVector2();
            lastRemoteAnimation = player.itemAnimation;
        }
        Vector2 aim = player.whoAmI == Main.myPlayer
            ? (Main.MouseWorld - player.Center).SafeNormalize(Vector2.UnitX * player.direction)
            : remoteAim.SafeNormalize(Vector2.UnitX * player.direction);
        if (player.whoAmI == Main.myPlayer) player.ChangeDir(aim.X < 0 ? -1 : 1);
        int age = Math.Max(0, player.itemAnimationMax - player.itemAnimation);
        float decay = Math.Max(0f, 1f - age * 2f / Math.Max(1, player.itemAnimationMax));
        float recoil = Math.Min(1f, age / 3f) * decay * decay;
        return aim.ToRotation() - .45f * recoil * player.direction * player.gravDir;
    }
    public override void UseItemFrame(Player player)
    {
        if (Melee || Item.noUseGraphic) return;
        float rotation = RifleRotation(player) * player.gravDir - MathHelper.PiOver2;
        float progress = 1 - player.itemAnimation / (float)Math.Max(1, player.itemAnimationMax);
        player.SetCompositeArmFront(true, Player.CompositeArmStretchAmount.Full, rotation);
        if (progress > .5f)
            player.SetCompositeArmBack(true, MathF.Sin(MathHelper.Pi * (progress - .5f) / .36f) > .5f
                ? Player.CompositeArmStretchAmount.Full : Player.CompositeArmStretchAmount.Quarter, rotation + .52f * player.direction);
    }
    public override void UseStyle(Player player, Rectangle heldItemFrame)
    {
        if (Melee || Item.noUseGraphic) return;
        float rotation = RifleRotation(player);
        // Vanilla Shoot mirrors X around HoldoutOffset and anchors Y at half height.
        player.itemRotation = rotation + (player.direction < 0 ? MathHelper.Pi : 0);
        var mount = ChargedOperatorHoldout.RifleFor(Kind);
        float half = heldItemFrame.Height / 2;
        var hand = player.GetFrontHandPosition(Player.CompositeArmStretchAmount.Full,
            rotation * player.gravDir - MathHelper.PiOver2);
        player.itemLocation = hand - Vector2.UnitY * half - Vector2.UnitY.RotatedBy(player.itemRotation)
            * ((mount.Y - half) * player.gravDir * player.GetAdjustedItemScale(Item));
    }
    internal bool ReleaseAmmo(Player player, out int damage, out float knockback, out int ammo)
    {
        damage = player.GetWeaponDamage(Item); knockback = player.GetWeaponKnockback(Item); ammo = 0;
        if (Melee) return true;
        consumingAmmo = true;
        try { return player.PickAmmo(Item, out _, out _, out damage, out knockback, out ammo); }
        finally { consumingAmmo = false; }
    }
}
