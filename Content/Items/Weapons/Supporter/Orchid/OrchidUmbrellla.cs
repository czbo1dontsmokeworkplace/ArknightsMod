using Terraria.Enums;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria;
using ArknightsMod.Content.Projectiles.Supporter.Orchid;
using ArknightsMod.Content.Items.Material;
using ArknightsMod.Content.Tiles.Infrastructure;

namespace ArknightsMod.Content.Items.Weapons.Supporter.Orchid
{
    public class OrchidUmbrellla : ModItem
    {
        public override void SetStaticDefaults()
        {
            Item.staff[Type] = true;
        }

        public override void SetDefaults()
        {
            Item.width = Item.height = 40;
            Item.useAnimation = 57;
            Item.useTime = 57;
            Item.useLimitPerAnimation = 1;
            Item.shootSpeed = 8;
            Item.mana = 1;
            Item.useStyle = 1;
            Item.shoot = ModContent.ProjectileType<OrchidUmbrellla_Projectile>();
            Item.DamageType = DamageClass.Magic;

            Item.UseSound = SoundID.Item1;

            Item.damage = 173;
            Item.knockBack = 0f;

            Item.SetShopValues(ItemRarityColor.Green2, Item.sellPrice(gold: 1));

            Item.autoReuse = true;
            Item.noMelee = true;
        }
		public override void AddRecipes() {
			Recipe recipe = CreateRecipe()
				.AddIngredient<global::ArknightsMod.Content.Items.Material.Polyester>(1)
				.AddIngredient<global::ArknightsMod.Content.Items.Material.Ester>(2)
				.AddIngredient(ItemID.Umbrella)
				.AddIngredient(ItemID.Silk, 3);
			recipe.AddTile(ModContent.TileType<FactoryTile>());
			recipe.Register();
		}
	}
}
