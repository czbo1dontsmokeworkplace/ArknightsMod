using ArknightsMod.Content.Items.Weapons;
using ArknightsMod.Players;
using Terraria;
using Microsoft.Xna.Framework;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;
using ArknightsMod.Content;

namespace ArknightsMod.Content.Items.Weapons.Supporter.Earthspirit
{
	public class EarthspiritWand : ExpansionWeaponBase
	{
		protected override int[] EliteDamage => [37, 57, 74];

		private static SoundStyle SkillActiveSfx;

		public override void Load() {
			SkillActiveSfx = new SoundStyle("ArknightsMod/Sounds/SkillActive1") { Volume = 0.5f, MaxInstances = 2 };
		}

		public override void SetDefaults() {
			Item.damage = EliteDamage[0];
			Item.DamageType = DamageClass.Magic;
			Item.width = 46;
			Item.height = 80;
			Item.useTime = 29;
			Item.useAnimation = 29;
			Item.knockBack = 2f;
			Item.value = Item.sellPrice(silver: 40);
			Item.rare = ItemRarityID.Green;
			Item.autoReuse = true;
			Item.noMelee = true;
			Item.shoot = ModContent.ProjectileType<EarthspiritBolt>();
			Item.mana = 7;
			Item.crit = 4;
			Item.shootSpeed = 9f;
			Item.useStyle = ItemUseStyleID.Shoot;
			Item.staff[Item.type] = true;
		}

		public override void AddRecipes() => CreateRecipe()
			.AddIngredient<global::ArknightsMod.Content.Items.Material.OrironCluster>(1)
			.AddIngredient<global::ArknightsMod.Content.Items.Material.Oriron>(2)
			.AddIngredient(ItemID.MagicMissile)
			.AddIngredient(ItemID.MeteoriteBar, 10)
			.AddIngredient(ItemID.FallenStar, 5)
			.AddIngredient(ItemID.ManaCrystal)
			.AddTile(TileID.WorkBenches)
			.Register();

		public override bool AltFunctionUse(Player player) => false;

		public override bool CanUseItem(Player player) {
			var mp = player.GetModPlayer<WeaponPlayer>();

			if (ArknightsKeybinds.SkillActivatePressed(player)) {
				if (mp.StockCount > 0 && !mp.SkillActive) {
					mp.SkillActive = true;
					mp.SkillTimer = 0;
					mp.DelStockCount();
					if (!EarthspiritOriginalAudio.TryPlay(player.whoAmI, player.Center, true))
						SoundEngine.PlaySound(SkillActiveSfx, player.Center);
				}
				return false;
			}

			if (mp.SkillActive && mp.Skill == 1) return false;

			mp.OffensiveRecovery();
			return base.CanUseItem(player);
		}

		public override void ModifyWeaponDamage(Player player, ref StatModifier damage) {
			base.ModifyWeaponDamage(player, ref damage);
			var mp = player.GetModPlayer<WeaponPlayer>();
			// S1 攻击力强化·B型：攻击力 +80%
			if (mp.SkillActive && mp.Skill == 0)
				damage *= 1.8f;
		}

		public override void HoldItem(Player player) {
			base.HoldItem(player);
			var mp = player.GetModPlayer<WeaponPlayer>();
			if (player.whoAmI != Main.myPlayer || !mp.SkillActive || mp.Skill != 1) return;
            int field = ModContent.ProjectileType<EarthspiritQuicksand>();
            if (player.ownedProjectileCounts[field] == 0)
                Projectile.NewProjectile(player.GetSource_ItemUse(Item), player.Center, Vector2.Zero,
                    field, player.GetWeaponDamage(Item), 0f, player.whoAmI);
        }
    }
}
