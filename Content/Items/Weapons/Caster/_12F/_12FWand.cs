using ArknightsMod.Content.Projectiles.Caster.SpreadArts;
using ArknightsMod.Content.Projectiles.Caster._12F;
using Microsoft.Xna.Framework;

using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;
namespace ArknightsMod.Content.Items.Weapons.Caster._12F
{
	public class _12FWand : UpgradeWeaponBase
	{
		private static SoundStyle NoSound;
        public override void Load()
        {
            NoSound = new SoundStyle("ArknightsMod/Sounds/NoSound")
            {
                Volume = 0f,
                MaxInstances = 4,
            };
        }

		public override bool AltFunctionUse(Player player) => true;

    public override void SetDefaults() {
        Item.noUseGraphic = true;
			Item.damage = 243;
			Item.mana = 8;
			Item.knockBack = 4f;
			Item.useStyle = ItemUseStyleID.Shoot;
			Item.useAnimation = 87;
			Item.useTime = 87;
			Item.width = 20;
			Item.height = 20;
			Item.DamageType = DamageClass.Magic;  
			Item.channel = true; 
			Item.autoReuse = true;
			Item.noMelee = true; 
			Item.shoot = ModContent.ProjectileType<_12F_Projectile>();

			Item.rare = ItemRarityID.White;
			Item.value = Item.sellPrice(0, 0, 3, 50);

		}

		public override void AddRecipes()
        {
            Recipe recipe = CreateRecipe()
                .AddIngredient<global::ArknightsMod.Content.Items.Material.SugarSubstitute>(2);
            recipe.AddRecipeGroup(OperatorWeaponRecipeGroups.GoldOrPlatinumBar, 3);
            recipe.AddIngredient(ItemID.PalmWood, 10);
            recipe.AddTile(TileID.WorkBenches);
            recipe.Register();
        }
        public override bool Shoot(Player player, Terraria.DataStructures.EntitySource_ItemUse_WithAmmo source,
            Vector2 position, Vector2 velocity, int type, int damage, float knockback)
        {
            StaffCast.Begin(player, source);
            return true;
        }
    }
}
