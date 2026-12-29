using Microsoft.Xna.Framework;
using Terraria.DataStructures;
using ArknightsMod.Content.Projectiles.Caster.CoreCasters;
using ArknightsMod.Content.Items.Weapons.Caster.CoreCasters;
using ArknightsMod.Content.Projectiles.Caster.Durin;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Items.Weapons.Caster.Durin
{
	public class DurinWand : UpgradeWeaponBase
	{
		public override void SetStaticDefaults() {
			Item.staff[Type] = true;
            ItemID.Sets.ItemsThatAllowRepeatedRightClick[Type] = true;
			// DisplayName.SetDefault("Durin's wand");
			// Tooltip.SetDefault("She looks quite sleepy.");
		}

		public override void SetDefaults() {
			Item.damage = 124;
			Item.DamageType = DamageClass.Magic;
			Item.width = 14;
			Item.height = 14;
			Item.useStyle = ItemUseStyleID.Shoot;
			Item.noMelee = true;
			Item.channel = false;
			Item.knockBack = 4;
			Item.value = Item.sellPrice(0, 0, 0, 20);
			Item.rare = ItemRarityID.White;
			Item.shoot = ModContent.ProjectileType<DurinWand_Projectile>();
			Item.crit = 2; // The percent chance at hitting an enemy with a crit, plus the default amount of 4.
			Item.shootSpeed = 16f;
			Item.autoReuse = true;

			Item.UseSound = SoundID.Item20;
            CoreCasterCadence.Apply(Item);
		}

		public override bool AltFunctionUse(Player player) => true;

		public override bool CanUseItem(Player player) {
            if (player.itemAnimation <= 0) CoreCasterCadence.Apply(Item);
            return base.CanUseItem(player);
        }

		public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position,
            Vector2 velocity, int type, int damage, float knockback)
            => CoreCasterCast.Begin(player, source, velocity, (tip, aim) =>
            {
                CoreCasterVisuals.Muzzle(tip, aim, CoreCasterKind.Durin, false);
                Projectile.NewProjectile(source, tip, aim * Item.shootSpeed, type, damage, knockback, player.whoAmI);
            });

        public override void AddRecipes() {
			Recipe recipe = CreateRecipe()
				.AddIngredient<global::ArknightsMod.Content.Items.Material.Diketon>(2);
			recipe.AddIngredient(ItemID.ManaCrystal,1);
			recipe.AddRecipeGroup(RecipeGroupID.Wood, 10);
			recipe.AddTile(TileID.WorkBenches);
			recipe.Register();
		}
	}
}
