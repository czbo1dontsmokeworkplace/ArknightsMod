using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Items.Weapons.Endfield.Arsenal;

public sealed class ForgeScathe : FieldBlade { }
public sealed class Khravengger : FieldBlade { }

public abstract class FieldBlade : ModItem
{
    public override string LocalizationCategory => "Items.FieldBlades";
    internal bool Frost => this is Khravengger;
    public override void SetStaticDefaults() => ItemID.Sets.ItemsThatAllowRepeatedRightClick[Type] = true;
    public override void SetDefaults()
    {
        Item.width = 54;
        Item.height = Frost ? 24 : 18;
        Item.damage = Frost ? 29 : 21;
        Item.DamageType = DamageClass.Melee;
        Item.knockBack = Frost ? 5 : 3;
        Item.useStyle = ItemUseStyleID.Shoot;
        Item.useTime = Item.useAnimation = Frost ? 30 : 21;
        Item.shootSpeed = 1;
        Item.shoot = ModContent.ProjectileType<FieldSlash>();
        Item.autoReuse = Item.noMelee = Item.noUseGraphic = true;
        Item.value = Item.sellPrice(silver: 68);
        Item.rare = ItemRarityID.Green;
    }

    public override void ModifyWeaponDamage(Player player, ref StatModifier damage) =>
        damage.Base += (NPC.downedPlantBoss ? Frost ? 66 : 48 : 0) + (NPC.downedMoonlord ? Frost ? 122 : 89 : 0);

    public override void AddRecipes() => CreateRecipe()
        .AddRecipeGroup(RecipeGroupID.IronBar, 10)
        .AddIngredient(Frost ? ItemID.Sapphire : ItemID.Ruby, 3)
        .AddIngredient(Frost ? ItemID.IceBlock : ItemID.Obsidian, 12)
        .AddTile(TileID.Anvils).Register();

    public override bool AltFunctionUse(Player player) => true;

    public override bool PreDrawInInventory(Microsoft.Xna.Framework.Graphics.SpriteBatch batch, Vector2 position,
        Rectangle frame, Color drawColor, Color itemColor, Vector2 origin, float scale)
    {
        var tex = Terraria.GameContent.TextureAssets.Item[Type].Value;
        batch.Draw(tex, position, frame, drawColor, -MathHelper.PiOver4, origin, scale * 1.22f,
            Microsoft.Xna.Framework.Graphics.SpriteEffects.None, 0f);
        return false;
    }

    public override bool CanUseItem(Player player)
    {
        var s = player.GetModPlayer<BladePlayer>().State(Frost);
        bool skill = player.altFunctionUse == 2;
        if (player.whoAmI == Main.myPlayer && (EndfieldCombat.UltimateClick(player) || s.Queued > 0 ||
            (Frost && s.Active > 0) || (skill && (s.Cooldown > 0 || EndfieldCombat.SP(player) < 100 ||
            global::ArknightsMod.Players.NecrosisPlayer.BlocksSkill(player))))) return false;
        if (skill && Frost && s.Secret > 0) return false;
        int frames = skill ? (Frost ? 8 : 32) : Frost ? s.Beat switch { 0 => 27, 1 => 25, 2 => 30, _ => 41 }
            : s.Active > 0 ? 17 : s.Beat switch { 0 => 18, 1 => 20, 2 => 16, 3 => 22, _ => 29 };
        Item.useTime = Item.useAnimation = frames;
        return true;
    }

    public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position,
        Vector2 velocity, int type, int damage, float knockback)
    {
        if (player.whoAmI != Main.myPlayer || EndfieldCombat.UltimateClick(player)) return false;
        var s = player.GetModPlayer<BladePlayer>().State(Frost);
        bool skill = player.altFunctionUse == 2;
        if (skill && Frost)
        {
            s.Infuse(player);
            return false;
        }
        if (skill && (s.Cooldown > 0 || !EndfieldCombat.Spend(player))) return false;
        bool forged = !Frost && s.Active > 0;
        int beat = s.Beat;
        bool full = !Frost && (s.Stacks == 4 || forged);
        int move = skill ? full ? 10 : 9 : Frost ? 11 + beat : forged ? 5 + beat : beat;
        float factor = move switch
        {
            4 => 1.6f, 8 => 2.45f, >= 5 and <= 7 => 1.62f, 9 or 10 => 1.8f,
            14 => 1.95f, 2 or 13 => 1.22f, _ => 1f
        };
        Vector2 dir = (Main.MouseWorld - player.MountedCenter).SafeNormalize(velocity.SafeNormalize(Vector2.UnitX * player.direction));
        int length = Math.Max(8, player.itemAnimationMax);
        int id = Projectile.NewProjectile(source, player.MountedCenter, dir, type, Math.Max(1, (int)(damage * factor)),
            knockback, player.whoAmI, move, length, damage);
        if (!Main.projectile.IndexInRange(id))
        {
            if (skill) EndfieldCombat.Recover(player, 100);
            return false;
        }
        if (skill)
        {
            s.Cooldown = 60;
            if (full) s.Stacks = 0;
        }
        else
        {
            s.Combo.Attack(player);
            s.Beat = (beat + 1) % (Frost || forged ? 4 : 5);
        }
        s.Idle = length + 65;
        return false;
    }
}

internal sealed class BladeCycle(bool frost)
{
    internal readonly EndfieldComboWindow Combo = new();
    internal int Beat, Idle, Charge, Queued, Cooldown, Recast, Active, Stacks, Secret;
    internal int Duration => frost ? 114 : 900;
    internal int Limit => frost ? 240 : 300;
    internal EndfieldGauge.Ultimate Meter => new(Charge, Limit, Recast, Active, Duration);
    internal void Gain(int n) { if (Active == 0) Charge = Math.Min(Limit, Charge + n); }

    internal void Infuse(Player player)
    {
        if (!frost || Secret > 0 || Active > 0 || Queued > 0 || Cooldown > 0 ||
            EndfieldCombat.UltimateClick(player) || global::ArknightsMod.Players.NecrosisPlayer.BlocksSkill(player) ||
            !EndfieldCombat.Spend(player)) return;
        int id = Projectile.NewProjectile(player.GetSource_ItemUse(player.HeldItem), player.MountedCenter,
            Vector2.UnitX * player.direction, ModContent.ProjectileType<BladeSigil>(), 0, 0,
            player.whoAmI, (int)Rune.Infusion);
        if (!Main.projectile.IndexInRange(id))
        {
            EndfieldCombat.Recover(player, 100);
            return;
        }
        Secret = 900;
        Cooldown = 60;
        EndfieldCombat.Recover(player, 30);
        Gain(16);
    }

    internal void Reset()
    {
        Beat = Idle = Charge = Queued = Cooldown = Recast = Active = Stacks = Secret = 0;
        Combo.Reset();
    }

    internal void Tick(Player player, bool held)
    {
        if (Cooldown > 0) Cooldown--;
        if (Recast > 0) Recast--;
        if (Active > 0 && --Active == 0) Beat = 0;
        if (Secret > 0) Secret--;
        if (Idle > 0 && --Idle == 0) Beat = 0;
        if (!held)
        {
            Combo.InterruptBuild();
            Queued = Beat = Active = 0;
            return;
        }
        if (player.mouseInterface || Main.playerInventory || Main.mapFullscreen || player.talkNPC >= 0 || player.noItems || player.CCed ||
            global::ArknightsMod.Players.NecrosisPlayer.BlocksSkill(player)) { Queued = 0; return; }
        if (Meter.Ready && (EndfieldCombat.UltimateClick(player) || ArknightsKeybinds.SkillActivateJustPressed(player)))
            Queued = 90;
        if (Queued == 0) return;
        Queued--;
        if (player.itemAnimation > 0) return;
        Item item = player.HeldItem;
        Vector2 dir = (Main.MouseWorld - player.MountedCenter).SafeNormalize(Vector2.UnitX * player.direction);
        Vector2 at = frost ? Perlica.WandererTargeting.Aim(player, 320f, 140f, out _) : player.MountedCenter;
        int index = Projectile.NewProjectile(player.GetSource_ItemUse(item), at, dir, ModContent.ProjectileType<BladeSigil>(),
            player.GetWeaponDamage(item) * (frost ? 4 : 3), 5, player.whoAmI, (int)(frost ? Rune.Requiem : Rune.Dusk));
        if (!Main.projectile.IndexInRange(index)) return;
        Charge = Beat = Queued = 0;
        Recast = Duration + 240;
        Active = Duration;
    }
}

public sealed class BladePlayer : ModPlayer
{
    private readonly BladeCycle fire = new(false), ice = new(true);
    private bool rightHeld;
    internal BladeCycle State(bool frost) => frost ? ice : fire;
    public override void UpdateDead() { fire.Reset(); ice.Reset(); }
    public override void PostUpdate()
    {
        if (Player.whoAmI != Main.myPlayer || Player.dead) return;
        fire.Tick(Player, Player.HeldItem.ModItem is ForgeScathe);
        bool cold = Player.HeldItem.ModItem is Khravengger;
        ice.Tick(Player, cold);
        // A fresh press during a swing imbues that same swing. Idle uses go through Shoot.
        if (cold && Main.mouseRight && !rightHeld && Player.itemAnimation > 0 &&
            Player.ownedProjectileCounts[ModContent.ProjectileType<FieldSlash>()] > 0 &&
            !Player.mouseInterface && !Main.playerInventory && !Main.mapFullscreen && !Main.blockMouse &&
            Player.talkNPC < 0 && !Player.noItems && !Player.CCed)
            ice.Infuse(Player);
        rightHeld = Main.mouseRight;
    }
}
