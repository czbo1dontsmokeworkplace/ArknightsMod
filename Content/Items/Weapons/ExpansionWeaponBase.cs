using ArknightsMod.Players;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Items.Weapons
{
	/// <summary>
	/// 由 ArknightsWeaponryExpansion 迁移而来的武器基类。
	/// <br/>各武器在自己的 SetDefaults 中设置 Item.damage。
	/// 此基类把这些逻辑桥接到主模组的 <see cref="UpgradeWeaponBase"/> + <see cref="WeaponPlayer"/>
	/// 技力条系统上，使迁移后的武器复用主模组的技能条和技能选择 UI。
	/// </summary>
	public abstract class ExpansionWeaponBase : UpgradeWeaponBase
	{
		/// <summary>手持时同步技能图标名，供技力条 UI 取用。</summary>
		public override void HoldItem(Player player)
		{
			var mp = player.GetModPlayer<WeaponPlayer>();
			if (mp.IconName != Name)
				mp.IconName = Name;
		}
	}
}
