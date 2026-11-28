using ArknightsMod.Content.Buffs.ArmorSets;
using ArknightsMod.Content.Items.Armor;
using ArknightsMod.Content.Items.Armor.NeoArmorReforge;
using ArknightsMod.Content.Projectiles.Supporter.CivilightEterna;
using ArknightsMod.Systems.Gameplay.OperatorTags;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Items.Armor.Supporter.CivilightEterna
{
	internal class CivilightEternaSetPlayer : ArknightsArmorPlayer
	{
		public bool CivilightEternaHelmetActive;
		public bool CivilightEternaSetActive;

		public override void ResetEffects() {
			CivilightEternaHelmetActive = false;
			CivilightEternaSetActive = false;
		}

		// NeoArmor Reforge：套装件是独立 ItemID，穿上它本身就代表"已经是套装形态"，
		// 不需要再查 hasUpgraded；player.setBonus 文本交给 CivilightEternaHead 的
		// SetProfile.SetBonusKey 统一设置，这里不再重复设置一遍。
		public override void PostUpdateEquips() {
			CivilightEternaHelmetActive = Player.armor[0].type == NeoArmorReforgeSetLoader.GetSetType<CivilightEternaHead>();
			CivilightEternaSetActive = CivilightEternaHelmetActive
				&& Player.armor[1].type == NeoArmorReforgeSetLoader.GetSetType<CivilightEternaBody>()
				&& Player.armor[2].type == NeoArmorReforgeSetLoader.GetSetType<CivilightEternaLegs>();
		}

		public override void PostUpdate() {
			if (CivilightEternaSetActive)
				TryMaintainDustMotes();
		}

		public static bool IsCivilightHelmetOnField() {
			for (int i = 0; i < Main.maxPlayers; i++) {
				Player player = Main.player[i];
				if (player.active && !player.dead && player.GetModPlayer<CivilightEternaSetPlayer>().CivilightEternaHelmetActive)
					return true;
			}

			return false;
		}

		private void TryMaintainDustMotes() {
			if (Main.netMode == NetmodeID.MultiplayerClient || Player.dead)
				return;

			int moteType = ModContent.ProjectileType<CivilightDustMote>();
			int occupiedSlots = 0;
			for (int i = 0; i < Main.maxProjectiles; i++) {
				Projectile proj = Main.projectile[i];
				// 联机时 owner 是服务器，实际穿戴者保存在 ai[2]；冷却中的微尘也占用槽位。
				if (!proj.active || proj.type != moteType || proj.ai[2] != Player.whoAmI)
					continue;
				int slot = (int)proj.ai[0];
				if ((uint)slot < 3)
					occupiedSlots |= 1 << slot;
			}

			for (int slot = 0; slot < 3; slot++) {
				if ((occupiedSlots & (1 << slot)) != 0)
					continue;
				Projectile.NewProjectile(
					Player.GetSource_FromThis(),
					Player.Center,
					Vector2.Zero,
					moteType,
					0,
					0f,
					// 由创建端持有，确保服务器发送生成、冷却和销毁同步。
					Main.myPlayer,
					ai0: slot,
					ai2: Player.whoAmI);
			}
		}
	}

	internal class CivilightEternaAllyDefensePlayer : ModPlayer
	{
		public override void ModifyHurt(ref Player.HurtModifiers modifiers) {
			if (!CivilightEternaSetPlayer.IsCivilightHelmetOnField())
				return;

			modifiers.ModifyHurtInfo += (ref Player.HurtInfo info) => {
				if (info.DamageSource.TryGetCausingEntity(out var entity) && entity is NPC npc
					&& OperatorTagHelper.NpcHasFaction(npc, OperatorFaction.Sarkaz)) {
					info.Damage = (int)(info.Damage * 0.9f);
				}
			};
		}
	}
}
