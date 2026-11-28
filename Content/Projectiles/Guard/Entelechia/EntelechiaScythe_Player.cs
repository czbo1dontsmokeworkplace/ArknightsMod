using ArknightsMod.Content.Items.Weapons.Guard.Entelechia;
using ArknightsMod.Content.Items.Weapons.Guard.Reaper;
using ArknightsMod.Players;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.Guard.Entelechia
{
	public class EntelechiaScythe_Player : ModPlayer
	{
		private EntelechiaScythe_Projectile blade;
		private Item primedItem, pendingItem;
		private int secondWaveDelay, secondWaveDamage;
		private Vector2 secondWaveVelocity;
		private float secondWaveKnockback;

		internal bool Prime(Item item) {
			if (ReferenceEquals(primedItem, item))
				return false;
			primedItem = item;
			return true;
		}

		internal bool ConsumePrimed(Item item) {
			if (!ReferenceEquals(primedItem, item))
				return false;
			primedItem = null;
			return true;
		}

		internal void QueueSecondWave(Item item, Vector2 velocity, int damage, float knockback) {
			pendingItem = item;
			secondWaveDelay = 10;
			secondWaveVelocity = velocity;
			secondWaveDamage = damage;
			secondWaveKnockback = knockback;
		}

		public override void PostUpdate() {
			if (Player.whoAmI != Main.myPlayer || Player.dead)
				return;

			Item item = Player.HeldItem;
			bool usingFirstSkill = item.ModItem is EntelechiaScythe && Player.GetModPlayer<WeaponPlayer>().Skill == 0;
			if (pendingItem != null) {
				if (!usingFirstSkill || !ReferenceEquals(pendingItem, item))
					pendingItem = null;
				else if (--secondWaveDelay == 0) {
					pendingItem = null;
					EntelechiaScythe.SpawnWave(Player.GetSource_ItemUse(item), Player.Center, secondWaveVelocity,
						ModContent.ProjectileType<EntelechiaScytheBladeWaveProjectile>(), secondWaveDamage,
						secondWaveKnockback, Player, scale: 1.5f, flatten: 1f, lifeMul: 1.6f, ai2: 1f);
				}
			}

			if (item.ModItem is ScytheWeapon)
				GetOrSpawnBlade(item);
		}

		internal EntelechiaScythe_Projectile GetOrSpawnBlade(Item item) {
			if (blade?.Matches(item) == true)
				return blade;

			int type = ModContent.ProjectileType<EntelechiaScythe_Projectile>();
			int index = Projectile.NewProjectile(Player.GetSource_ItemUse(item), Player.MountedCenter, Vector2.Zero,
				type, 0, 0, Player.whoAmI, ai2: item.type);
			blade = index < Main.maxProjectiles ? Main.projectile[index].ModProjectile as EntelechiaScythe_Projectile : null;
			return blade;
		}

		public override void UpdateDead() => primedItem = pendingItem = null;
	}
}
