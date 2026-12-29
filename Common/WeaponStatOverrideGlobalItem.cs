using System;
using ArknightsMod.Common.Configs;
using Terraria;
using Terraria.ModLoader;

namespace ArknightsMod.Common
{
	public class WeaponStatOverrideGlobalItem : GlobalItem
	{
		public override void SetDefaults(Item item) {
			if (!ModContent.GetInstance<WeaponStatOverrideConfig>().UseGlobalWeaponStats)
				return;

			Type key = item.ModItem?.GetType();
			if (key == null || item.ModItem.Mod != Mod)
				return;

			if (WeaponStatOverride.MinimumArmorPenetration.TryGetValue(item.ModItem.Name, out int pierce))
				item.ArmorPenetration = Math.Max(item.ArmorPenetration, pierce);

			if (!WeaponStatOverride.Overrides.TryGetValue(key, out var stats))
				return;

			if (stats.UseTime.HasValue)
				item.useTime = stats.UseTime.Value;

			if (stats.UseAnimation.HasValue)
				item.useAnimation = stats.UseAnimation.Value;

			if (stats.ShootSpeed.HasValue)
				item.shootSpeed = stats.ShootSpeed.Value;

			if (stats.KnockBack.HasValue)
				item.knockBack = stats.KnockBack.Value;

			if (stats.Crit.HasValue)
				item.crit = stats.Crit.Value;

			if (stats.Mana.HasValue)
				item.mana = stats.Mana.Value;
		}
	}
}