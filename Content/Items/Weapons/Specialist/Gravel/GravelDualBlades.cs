using ArknightsMod.Content.Items.Weapons;
using ArknightsMod.Content.Projectiles.Specialist.Gravel;
using ArknightsMod.Content.Projectiles.Specialist.Red;
using ArknightsMod.Players;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using ArknightsMod.Content;

namespace ArknightsMod.Content.Items.Weapons.Specialist.Gravel
{
	public class GravelDualBlades : ExpansionWeaponBase
	{
		protected override int[] EliteDamage => [15, 15, 15];

		private static SoundStyle SkillActiveSfx;

		public override void Load() {
			SkillActiveSfx = new SoundStyle("ArknightsMod/Sounds/SkillActive1") { Volume = 0.5f, MaxInstances = 2 };
		}

		public override void SetDefaults() {
			Item.damage = EliteDamage[0];
			Item.DamageType = DamageClass.Melee;
			Item.width = 46;
			Item.height = 46;
			Item.useTime = 22;
			Item.useAnimation = 22;
			Item.knockBack = 3f;
			Item.value = Item.sellPrice(silver: 25);
			Item.rare = ItemRarityID.Green;
			Item.autoReuse = true;
			Item.channel = true;
			Item.useStyle = ItemUseStyleID.Shoot;
			Item.noMelee = true;
			Item.noUseGraphic = true;
			Item.shoot = ModContent.ProjectileType<RedDaggerHoldout>();
			Item.shootSpeed = 1f;
			Item.crit = 4;
		}

		public override void AddRecipes() => CreateRecipe()
			.AddIngredient<global::ArknightsMod.Content.Items.Material.OrirockCluster>(1)
			.AddIngredient<global::ArknightsMod.Content.Items.Material.Polyketon>(2)
			.AddIngredient(ItemID.ThrowingKnife, 50).AddIngredient(ItemID.StoneBlock, 100)
			.AddTile(ModContent.TileType<global::ArknightsMod.Content.Tiles.Infrastructure.FactoryTile>()).Register();

		public override bool AltFunctionUse(Player player) => false;

		internal void TryActivateSkill(Player player) {
            if (player.whoAmI != Main.myPlayer || player.dead || player.CCed || player.noItems) return;
            var mp = player.GetModPlayer<WeaponPlayer>();
            if (mp.CurrentSkill?.Key.Item != Name || mp.StockCount <= 0 || mp.SkillActive) return;
            mp.SkillActive = true;
            mp.SkillTimer = 0;
            mp.DelStockCount();
            SoundEngine.PlaySound(SkillActiveSfx, player.Center);
            if (mp.Skill == 1) {
                var shield = player.GetModPlayer<GravelShieldPlayer>();
                shield.ShieldMax = (int)(player.statLifeMax2 * 1.5f);
                shield.ShieldHp = shield.ShieldMax;
            }
            if (player.ownedProjectileCounts[ModContent.ProjectileType<GravelShieldVfx>()] <= 0)
                Projectile.NewProjectile(player.GetSource_FromThis(), player.Center, Vector2.Zero,
                    ModContent.ProjectileType<GravelShieldVfx>(), 0, 0f, player.whoAmI, mp.Skill, 0f,
                    MathHelper.Max(1f, (mp.CurrentSkill?.CurrentLevelData.ActiveTime ?? (mp.Skill == 1 ? 10f : 12f)) * 60f));
        }

        public override bool CanUseItem(Player player) {
            if (ArknightsKeybinds.SkillActivatePressed(player)) {
                TryActivateSkill(player);
                return false;
            }
            return player.ownedProjectileCounts[ModContent.ProjectileType<RedDaggerHoldout>()] <= 0
                && base.CanUseItem(player);
        }

		public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback) {
			// 与红的匕首保持同一联机生成路径：只由拥有者客户端创建持握体，
			// 避免服务器和客户端各生成一枚后互相阻止 CanUseItem。
			if (player.whoAmI == Main.myPlayer)
				Projectile.NewProjectile(source, player.MountedCenter, velocity,
					ModContent.ProjectileType<RedDaggerHoldout>(), damage, knockback, player.whoAmI);
			return false;
		}

		public override void HoldItem(Player player) {
			base.HoldItem(player);
			var mp = player.GetModPlayer<WeaponPlayer>();
			if (!mp.SkillActive) return;

			if (mp.Skill == 0) {
				// S1 影袭：防御+400% 随时间衰减（AutoUpdateActive=1 负责到时关闭）
				float duration = (mp.CurrentSkill?.CurrentLevelData.ActiveTime ?? 12f) * 60f;
				float progress = duration > 0f ? mp.SkillTimer / duration : 0f;
				float bonus = 4.0f * (1f - System.Math.Min(progress, 1f));
				player.statDefense *= (1f + bonus);
			} else if (mp.Skill == 1) {
				// S2 鼠群：维持护盾上限随时间锐减
				var sp = player.GetModPlayer<GravelShieldPlayer>();
				float duration = (mp.CurrentSkill?.CurrentLevelData.ActiveTime ?? 10f) * 60f;
				float remaining = 1f - System.Math.Min(mp.SkillTimer / duration, 1f);
				int shieldCap = (int)(player.statLifeMax2 * 1.5f * remaining);

				// 护盾值只能随时间或伤害减少，不回升
				if (sp.ShieldHp > shieldCap) sp.ShieldHp = shieldCap;

				// 让 ResetEffects 不会清零（每帧写入 ShieldMax）
				sp.ShieldMax = (int)(player.statLifeMax2 * 1.5f);
			}
		}
	}
}
