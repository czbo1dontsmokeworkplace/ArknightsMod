using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.DataStructures;
using ArknightsMod.Players;
using ArknightsMod.Content;
namespace ArknightsMod.Content.Items.Weapons.Sniper.Archers;

internal static class ArcherRoute
{
    internal static bool Converts(int projectile) => projectile == ProjectileID.WoodenArrowFriendly;
}
public abstract class ArcherBow : ExpansionWeaponBase
{
    protected abstract bool Advanced { get; }
    public override string Texture => "Terraria/Images/Item_" + (Advanced ? ItemID.Tsunami : ItemID.Marrow);
    public override void SetStaticDefaults() => ItemID.Sets.ItemsThatAllowRepeatedRightClick[Type] = true;
    public override bool AltFunctionUse(Player player) => true;
    public override void SetDefaults() {
        Item.DamageType = DamageClass.Ranged;
        Item.width = 28; Item.height = 56; Item.noMelee = true; Item.autoReuse = true;
        Item.useStyle = ItemUseStyleID.Shoot; Item.useTime = Item.useAnimation = Advanced ? 14 : 17;
        Item.useAmmo = AmmoID.Arrow; Item.shoot = ProjectileID.WoodenArrowFriendly;
        Item.shootSpeed = Advanced ? 19 : 16; Item.knockBack = 3;
        Item.rare = Advanced ? ItemRarityID.Yellow : ItemRarityID.LightRed;
        Item.value = Item.sellPrice(gold: Advanced ? 7 : 3); Item.UseSound = SoundID.Item5;
    }
    public override void HoldItem(Player player) {
        base.HoldItem(player);
        var state = player.GetModPlayer<WeaponPlayer>();
        if ((!Advanced || state.Skill != 1) && ArknightsKeybinds.SkillActivatePressed(player) && !state.SkillActive && state.CurrentSkill != null && state.StockCount > 0) {
            state.SkillActive = true; state.SkillTimer = 0; state.DelStockCount();
            Terraria.Audio.SoundEngine.PlaySound(SoundID.Item4, player.Center);
        }
        Item.useTime = Item.useAnimation = state.SkillActive && (!Advanced || state.Skill == 0) ? (Advanced ? 9 : 13) : (Advanced ? 14 : 17);
    }
    public override void ModifyWeaponDamage(Player player, ref StatModifier damage) {
        base.ModifyWeaponDamage(player, ref damage);
        var state = player.GetModPlayer<WeaponPlayer>();
        if (state.SkillActive)
            damage *= Advanced && state.Skill == 2 ? ArchettoSalvo.StormPower(state) : Advanced ? 1.15f : 1.4f;
    }
    protected virtual int ResolveShotType(EntitySource_ItemUse_WithAmmo source, int projectileType) => projectileType;
    public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback) {
        if (player.whoAmI != Main.myPlayer) return false;
        type = ResolveShotType(source, type);
        WeaponPlayer state = player.GetModPlayer<WeaponPlayer>();
        int count = Advanced && state.SkillActive ? (state.Skill == 2 ? 3 : 2) : 1;
        for (int i = 0; i < count; i++) {
            Vector2 v = velocity.RotatedBy((i - (count - 1) * .5f) * .07f);
            int index=Projectile.NewProjectile(source, position, v, type, damage, knockback, player.whoAmI);
            if (Advanced && Main.projectile.IndexInRange(index))
            {
                Projectile q=Main.projectile[index];
                q.GetGlobalProjectile<global::ArknightsMod.Content.Projectiles.ArcherWake>().Mark(q,(byte)(count>1?3:2));
            }
        }
        return false;
    }
}
public sealed class PlatinumBow : ArcherBow
{
    public override void SetDefaults()
    {
        base.SetDefaults();
        Item.damage = 49;
    }

    protected override bool Advanced => false;
    protected override int ResolveShotType(EntitySource_ItemUse_WithAmmo source, int projectileType) =>
        ArcherBasicAmmo.Converts(source.AmmoItemIdUsed)
            ? ModContent.ProjectileType<global::ArknightsMod.Content.Projectiles.Sniper.Platinum.PlatinumMiracleArrow>()
            : projectileType;
    public override void AddRecipes() => CreateRecipe().AddIngredient<global::ArknightsMod.Content.Items.Weapons.Sniper.Meteor.MeteorBow>()
        .AddRecipeGroup("ArknightsMod:ArcherHardmodeBars", 12).AddIngredient(ItemID.SoulofLight, 8).AddTile(TileID.MythrilAnvil).Register();
}
public sealed class ArchettoBow : ArcherBow
{
    public override string Texture => "ArknightsMod/Content/Items/Weapons/Sniper/Adnachiel/AdnachielCrossbow";

    public override void SetDefaults()
    {
        base.SetDefaults();
        Item.damage = 100;
        Item.noUseGraphic = true;
    }

    public override bool CanUseItem(Player player)
    {
        if (player.GetModPlayer<WeaponPlayer>().Skill == 1 && ArknightsKeybinds.SkillActivatePressed(player))
            return false;
        return base.CanUseItem(player);
    }

    public override void HoldItem(Player player)
    {
        base.HoldItem(player);
        var state = player.GetModPlayer<WeaponPlayer>();
        if (player.whoAmI != Main.myPlayer || state.Skill != 1 || state.StockCount <= 0 || state.SkillActive
            || !ArknightsKeybinds.SkillActivateJustPressed(player)) return;
        NPC first = ArchettoSalvo.Target(player.MountedCenter, Main.MouseWorld, 880f);
        if (first == null) return;
        Vector2 axis = (first.Center - player.MountedCenter).SafeNormalize(Vector2.UnitX * player.direction);
        Vector2 muzzle = global::ArknightsMod.Content.Projectiles.Sniper.Crossbows.CrossbowRecovery.Begin(
            player, player.GetSource_ItemUse(Item), axis);
        ArchettoSalvo.Fire(player, player.GetSource_ItemUse(Item), muzzle, first, 5,
            (int)(player.GetWeaponDamage(Item) * ArchettoSalvo.HuntPower(state)), Item.knockBack, true);
        state.DelStockCount();
        Terraria.Audio.SoundEngine.PlaySound(SoundID.Item5, muzzle);
    }

    public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position,
        Vector2 velocity, int type, int damage, float knockback)
    {
        if (player.whoAmI != Main.myPlayer) return false;
        // Reuse Blue Poison's crossbow pose through the existing single-shot holdout.
        // The item still picks and spends one arrow per use, including twin volleys.
        Vector2 muzzle = global::ArknightsMod.Content.Projectiles.Sniper.Crossbows.CrossbowRecovery.Begin(player, source, velocity);
        var state = player.GetModPlayer<WeaponPlayer>();
        if (!state.SkillActive && state.Skill is 1 or 2) state.OffensiveRecovery();
        if (state.SkillActive && state.Skill == 2)
        {
            NPC first = ArchettoSalvo.Target(muzzle, Main.MouseWorld, 1040f);
            if (first != null)
            {
                ArchettoSalvo.Fire(player, source, muzzle, first, 3, damage, knockback, false);
                NPC second = ArchettoSalvo.Target(muzzle, Main.MouseWorld, 1040f, first.whoAmI);
                if (second != null) ArchettoSalvo.Fire(player, source, muzzle, second, 3, damage, knockback, false);
                return false;
            }
        }
        return base.Shoot(player, source, muzzle, velocity, type, damage, knockback);
    }

    protected override int ResolveShotType(EntitySource_ItemUse_WithAmmo source, int projectileType) =>
        ArcherBasicAmmo.Converts(source.AmmoItemIdUsed)
            ? ModContent.ProjectileType<global::ArknightsMod.Content.Projectiles.Sniper.BowAmmoPorts.ArchettoGeodeArrow>()
            : projectileType;

    protected override bool Advanced => true;
    public override void AddRecipes() => CreateRecipe().AddIngredient<PlatinumBow>().AddIngredient(ItemID.ChlorophyteBar, 14)
        .AddIngredient(ItemID.Ectoplasm, 8).AddTile(TileID.MythrilAnvil).Register();
}
public sealed class ArcherRecipes : ModSystem
{
    public override void AddRecipeGroups() => RecipeGroup.RegisterGroup("ArknightsMod:ArcherHardmodeBars",
        new RecipeGroup(() => Terraria.Localization.Language.GetTextValue("LegacyMisc.37") + " " + Terraria.Lang.GetItemNameValue(ItemID.CobaltBar), ItemID.CobaltBar, ItemID.PalladiumBar));
}
public sealed class ArcherArrow : ModProjectile
{
    public override string Texture => "Terraria/Images/Projectile_" + ProjectileID.WoodenArrowFriendly;
    public override void SetStaticDefaults() { ProjectileID.Sets.TrailCacheLength[Type] = 12; ProjectileID.Sets.TrailingMode[Type] = 0; }
    public override void SetDefaults() {
        Projectile.CloneDefaults(ProjectileID.WoodenArrowFriendly); Projectile.aiStyle = -1;
        Projectile.DamageType = DamageClass.Ranged; Projectile.arrow = true; Projectile.timeLeft = 180;
    }
    public override void AI() {
        Projectile.rotation = Projectile.velocity.ToRotation() + MathHelper.PiOver2;
        if (Projectile.ai[1]++ == 0 && Projectile.ai[0] >= 2) Projectile.penetrate = Projectile.ai[0] >= 3 ? 3 : 2;
        if (Projectile.ai[0] == 2 && Projectile.ai[1] > 12 && Projectile.ai[1] < 55) {
            NPC target = Projectile.FindTargetWithinRange(300, true);
            if (target != null) {
                float angle=Projectile.velocity.ToRotation().AngleTowards((target.Center-Projectile.Center).ToRotation(),.012f);
                Projectile.velocity=angle.ToRotationVector2()*Projectile.velocity.Length();
            }
        }
        if (Projectile.ai[0] == 4) { Projectile.timeLeft=Math.Min(Projectile.timeLeft,40); Projectile.penetrate=1; }
        if (Projectile.velocity.LengthSquared() < 24 * 24) Projectile.velocity *= 1.003f;
        if (!Main.dedServ && Projectile.timeLeft % 4 == 0) {
            var d = Dust.NewDustPerfect(Projectile.Center, DustID.TintableDustLighted, -Projectile.velocity * .06f, 110,
                Projectile.ai[0] >= 3 ? new Color(245, 190, 80) : new Color(130, 220, 185), .65f); d.noGravity = true;
        }
    }
    public override bool OnTileCollide(Vector2 oldVelocity) {
        // One forgiving terrain ricochet for the starter bow; never an infinite bounce.
        if (Projectile.ai[0] != 0 || Projectile.ai[2] != 0) return true;
        Projectile.ai[2] = 1;
        if (Projectile.velocity.X != oldVelocity.X) Projectile.velocity.X = -oldVelocity.X;
        if (Projectile.velocity.Y != oldVelocity.Y) Projectile.velocity.Y = -oldVelocity.Y;
        Projectile.velocity *= .8f; Projectile.damage = Math.Max(1,(int)(Projectile.damage*.8f));
        Projectile.netUpdate = true; return false;
    }
    public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers) {
        if (Projectile.ai[0] == 2) modifiers.ArmorPenetration += 8;
    }
    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone) {
        if (Projectile.ai[0] == 1 && Projectile.ai[2] == 0) {
            Projectile.ai[2] = 1; Projectile.netUpdate = true;
            if (Projectile.owner == Main.myPlayer) {
                Vector2 forward = Projectile.velocity.SafeNormalize(Vector2.UnitX);
                for(int side=-1;side<=1;side+=2)
                    Projectile.NewProjectile(Projectile.GetSource_FromThis(),Projectile.Center,forward.RotatedBy(side*.35f)*8,
                        Type,Math.Max(1,Projectile.damage/4),.5f,Projectile.owner,4);
            }
        }
        if (Projectile.ai[0] == 2) Projectile.velocity *= .9f;
    }
    public override bool PreDraw(ref Color lightColor) {
        var tex = Terraria.GameContent.TextureAssets.Projectile[ProjectileID.WoodenArrowFriendly].Value;
        for (int i = 2; i < Projectile.oldPos.Length; i += 2) {
            if (Projectile.oldPos[i] == Vector2.Zero) continue;
            Main.EntitySpriteDraw(tex, Projectile.oldPos[i] + Projectile.Size * .5f - Main.screenPosition, null,
                new Color(120, 215, 185) * (.35f * (1 - i / 12f)), Projectile.rotation, tex.Size() * .5f, Projectile.scale, Microsoft.Xna.Framework.Graphics.SpriteEffects.None);
        }
        return true;
    }
}
