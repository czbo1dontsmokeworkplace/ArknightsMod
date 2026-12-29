using ArknightsMod.Common.UI.BattleRecord;
using ArknightsMod.Content.Items;
using Terraria;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace ArknightsMod.Players
{
	internal class UpgradePlayer : ModPlayer
	{
		private Item pendingItem;

		public override void SaveData(TagCompound tag) {
			base.SaveData(tag);
			if (pendingItem != null) {
				tag["UpgradeUIItem"] = ItemIO.Save(pendingItem);
			}
			else if (UpgradeItemBase.UpgradesEnabled && UpgradeUIState.Instance.UpgradeItem != null) {
				tag["UpgradeUIItem"] = ItemIO.Save(UpgradeUIState.Instance.UpgradeItem.Item);
				UpgradeUIState.Instance.UpgradeItem = null;
			}
		}

		public override void LoadData(TagCompound tag) {
			base.LoadData(tag);
			if (tag.TryGet("UpgradeUIItem", out TagCompound tc))
				pendingItem = ItemIO.Load(tc);
			else
				pendingItem = null;
		}

		public override void OnEnterWorld() {
			base.OnEnterWorld();
			if (UpgradeItemBase.UpgradesEnabled && pendingItem?.ModItem is UpgradeItemBase weapon) {
				UpgradeUIState.Instance.UpgradeItem = weapon;
				pendingItem = null;
			}
		}

		// 旧存档可能把武器留在了已停用的升级槽中。背包满时继续随角色保存。
		public override void PostUpdate() {
			if (pendingItem == null || Player.whoAmI != Main.myPlayer || Player.dead || Main.GameUpdateCount % 60 != 0)
				return;
			var left = Player.GetItem(Player.whoAmI, pendingItem, GetItemSettings.InventoryUIToInventorySettings);
			pendingItem = left.IsAir ? null : left;
		}
	}
}