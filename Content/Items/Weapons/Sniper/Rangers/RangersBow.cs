using ArknightsMod.Content.Projectiles.Sniper.Rangers;
using Microsoft.Xna.Framework;
using Terraria.DataStructures;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;


// 感觉有点太素了，，
namespace ArknightsMod.Content.Items.Weapons.Sniper.Rangers
{
	public class RangersBow : UpgradeWeaponBase
	{
		public override void SetStaticDefaults() => ItemID.Sets.ItemsThatAllowRepeatedRightClick[Type] = true;
		public override bool AltFunctionUse(Player player) => true;

		public override void SetDefaults() {
			Item.damage = 16;
			Item.DamageType = DamageClass.Ranged;
			Item.width = 14;
			Item.height = 14;
			Item.useTime = 17;
			Item.useAnimation = 17;
			Item.useStyle = ItemUseStyleID.Shoot;
			Item.noMelee = true;
			Item.channel = false; //Channel so that you can held the weapon [Important]
			Item.knockBack = 4;
			Item.value = Item.sellPrice(0, 0, 0, 25);
			Item.rare = ItemRarityID.White;
			Item.shoot = ProjectileID.WoodenArrowFriendly;
            Item.useAmmo = AmmoID.Arrow;
			Item.crit = 2; // The percent chance at hitting an enemy with a crit, plus the default amount of 4.
			Item.shootSpeed = 13f;
			Item.autoReuse = true;

			Item.UseSound = SoundID.Item5; 
		}

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position,
            Vector2 velocity, int type, int damage, float knockback)
        {
            if (!Archers.ArcherBasicAmmo.Converts(source.AmmoItemIdUsed))
                return base.Shoot(player, source, position, velocity, type, damage, knockback);
            if (player.whoAmI == Main.myPlayer)
            {
                // Three substeps smooth the trail without increasing actual launch speed.
                Projectile.NewProjectile(source, position, velocity / 3f,
                    ModContent.ProjectileType<RangersTideArrow>(), damage, knockback, player.whoAmI);
            }
            return false;
        }

		public override void AddRecipes() {
			Recipe recipe = CreateRecipe()
				.AddIngredient<global::ArknightsMod.Content.Items.Material.Ester>(2);
			recipe.AddRecipeGroup(OperatorWeaponRecipeGroups.AnyVanillaWoodenBow, 1);
			recipe.AddRecipeGroup(RecipeGroupID.Wood, 12);
            recipe.AddIngredient(ItemID.Silk, 3); 
			recipe.AddTile(TileID.WorkBenches);
			recipe.Register();
		}
	}
}
