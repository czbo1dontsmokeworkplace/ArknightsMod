using ArknightsMod.Content.Items.Material;
using ArknightsMod.Content.Projectiles.Sniper.Rosmontis;
using ArknightsMod.Content.Tiles.Infrastructure;
using ArknightsMod.Players;
using Microsoft.Xna.Framework;
using System;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Items.Weapons.Sniper.Rosmontis;

public class RosmontisSwordShield : UpgradeWeaponBase
{
	private const int BaseDamage = 50;
	private const float BaseSpeed = 15f;

	public override void SetStaticDefaults() => Item.ResearchUnlockCount = 1;

	public override void SetDefaults() {
		Item.damage = BaseDamage;
		Item.DamageType = DamageClass.Ranged;
		Item.width = 34;
		Item.height = 80;
		Item.useTime = Item.useAnimation = 30;
		Item.useStyle = ItemUseStyleID.Swing;
		Item.knockBack = 5f;
		Item.autoReuse = true;
		Item.noMelee = true;
		Item.noUseGraphic = true;
		Item.rare = ItemRarityID.Pink;
		Item.value = Item.sellPrice(gold: 2);
		Item.shoot = ModContent.ProjectileType<RosmontisProjectileBase>();
		Item.shootSpeed = BaseSpeed;
	}

	protected override int GetDamage(int level) => BaseDamage;

	public override void AddRecipes() => CreateRecipe()
		.AddIngredient<global::ArknightsMod.Content.Weapons1219.GreyyBeacon>()
		.AddIngredient(ItemID.HallowedBar, 12)
		.AddIngredient<IntegratedDevice>(2)
		.AddTile(ModContent.TileType<FactoryTile>())
		.Register();

	public override float UseSpeedMultiplier(Player player) {
		var skills = player.GetModPlayer<WeaponPlayer>();
		if (!skills.SkillActive)
			return base.UseSpeedMultiplier(player);

		return base.UseSpeedMultiplier(player) * (skills.Skill switch { 1 => .5f, 2 => 1.5f, _ => 1f });
	}

	public override bool AltFunctionUse(Player player) => true;

	public override string GetSkillActivateKeyHint() {
		string key = ArknightsKeybinds.SkillActivateKeyDisplay;
		return string.IsNullOrEmpty(key) ? null
			: Language.GetTextValue("Mods.ArknightsMod.Items.RosmontisSwordShield.ActivationHint", key);
	}

	private static bool IsSkillInput(Player player) =>
		player.altFunctionUse == 2 || ArknightsKeybinds.SkillActivatePressed(player);

	public override bool CanUseItem(Player player) {
		if (Main.myPlayer != player.whoAmI || !IsSkillInput(player))
			return true;

		var skills = player.GetModPlayer<WeaponPlayer>();
		if (skills.Skill == 0)
			return false;

		if (skills.SkillActive)
			return skills.Skill == 2 && player.GetModPlayer<RosmontisModPlayer>().FindFreeMarkSlot() >= 0;

		if (skills.StockCount > 0) {
			skills.SkillActive = true;
			skills.SkillTimer = 0;
			skills.DelStockCount();
		}
		return false;
	}

	public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity,
		int type, int damage, float knockback) {
		var skills = player.GetModPlayer<WeaponPlayer>();
		var swords = player.GetModPlayer<RosmontisModPlayer>();
		RosmontisAttack attack = RosmontisAttack.Basic;
		int markSlot = -1;

		if (skills.Skill == 0) {
			if (skills.StockCount > 0) {
				skills.SkillActive = true;
				skills.SkillTimer = 0;
				skills.DelStockCount();
				attack = RosmontisAttack.ExpandingMind;
			}
			else
				skills.OffensiveRecovery();
		}
		else if (skills.SkillActive) {
			attack = skills.Skill == 1 ? RosmontisAttack.TerminalBlockade : RosmontisAttack.MarkedVolley;
			if (skills.Skill == 2 && IsSkillInput(player)) {
				markSlot = swords.FindFreeMarkSlot();
				if (markSlot < 0)
					return false;
				attack = RosmontisAttack.MarkSword;
			}
		}

		Vector2 aim = Vector2.Clamp(Main.MouseWorld, new Vector2(48), new Vector2(Main.maxTilesX * 16 - 48, Main.maxTilesY * 16 - 48));
		Vector2 launch = FindLaunchPoint(player, aim, attack == RosmontisAttack.TerminalBlockade);
		Vector2 direction = attack == RosmontisAttack.TerminalBlockade
			? Vector2.UnitY : (aim - launch).SafeNormalize(Vector2.UnitY);
		var (speed, power) = attack switch {
			RosmontisAttack.ExpandingMind => (2f, 1.8f),
			RosmontisAttack.TerminalBlockade => (1f, 1.5f),
			RosmontisAttack.MarkedVolley => (1.75f, 1.75f),
			RosmontisAttack.MarkSword => (2.75f, 3f),
			_ => (1f, 1f)
		};

		int index = Projectile.NewProjectile(source, launch, direction * (BaseSpeed * speed), type,
			(int)(damage * power), knockback, player.whoAmI, (int)attack, markSlot + 1);
		if (index < Main.maxProjectiles)
			swords.AnimateShot(attack, markSlot);

		return false;
	}

	private static Vector2 FindLaunchPoint(Player player, Vector2 aim, bool vertical) {
		if (vertical) {
			Vector2 launch = aim;
			bool foundOpenSpace = false;
			for (int i = 1; i <= 36 && aim.Y - i * 16f >= 48f; i++) {
				Vector2 sample = aim - Vector2.UnitY * (i * 16f);
				bool blocked = Collision.SolidCollision(sample - new Vector2(16, 20), 32, 40);
				if (blocked && foundOpenSpace)
					break;
				if (!blocked) {
					launch = sample;
					foundOpenSpace = true;
				}
			}
			return launch;
		}

		Vector2 anchor = Vector2.Lerp(player.Center, aim, .55f);
		Vector2 above = new(
			MathHelper.Clamp(anchor.X + Main.rand.NextFloat(-156f, 156f), 48f, Main.maxTilesX * 16 - 48f),
			MathHelper.Clamp(MathF.Min(anchor.Y, aim.Y) - Main.rand.NextFloat(270f, 420f), 48f, Main.maxTilesY * 16 - 48f));
		for (int i = 0; i < 12; i++) {
			if (!Collision.SolidCollision(above - new Vector2(12, 22), 24, 44))
				break;
			above = Vector2.Lerp(above, aim, .12f);
		}
		return above;
	}
}
