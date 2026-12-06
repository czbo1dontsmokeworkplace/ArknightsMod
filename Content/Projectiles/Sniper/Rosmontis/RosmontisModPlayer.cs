using ArknightsMod.Content.Items.Weapons.Sniper.Rosmontis;
using ArknightsMod.Content.Projectiles.Sniper.Rosmontis.WeaponInPlayer;
using ArknightsMod.Content.Systems;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.Sniper.Rosmontis;

public class RosmontisModPlayer : ModPlayer
{
	private bool holdingSword;
	private RosmontisVisualEffectController controller;

	public override void PreUpdate() {
		if (Main.dedServ)
			return;

		bool equipped = !Player.dead && Player.HeldItem.ModItem is RosmontisSwordShield;
		if (equipped == holdingSword)
			return;

		holdingSword = equipped;
		if (equipped) {
			controller ??= new RosmontisVisualEffectController(Player);
			controller.StartOnEquipingWeaponAnimation();
		}
		else
			controller?.StartOnDisEquipingWeaponAnimation();
	}

	internal int FindFreeMarkSlot() {
		int occupied = 0;
		foreach (Projectile projectile in Main.ActiveProjectiles) {
			if (projectile.owner == Player.whoAmI && projectile.ModProjectile is RosmontisProjectileBase sword && sword.MarkSlot >= 0)
				occupied |= 1 << sword.MarkSlot;
		}
		return (occupied & 1) == 0 ? 0 : (occupied & 2) == 0 ? 1 : -1;
	}

	private RosmontisProjectileBase FindMark(NPC target) {
		foreach (Projectile projectile in Main.ActiveProjectiles) {
			if (projectile.owner == Player.whoAmI && projectile.ModProjectile is RosmontisProjectileBase sword && sword.Marks(target))
				return sword;
		}
		return null;
	}

	internal bool HasMark(NPC target) => FindMark(target) != null;

	internal static void TriggerMarkedBurst(Projectile shot, NPC target, RosmontisAttack attack) {
		if (shot.owner != Main.myPlayer || attack != RosmontisAttack.MarkedVolley || target.life <= 0)
			return;

		Main.player[shot.owner].GetModPlayer<RosmontisModPlayer>().FindMark(target)?.Burst(shot, target);
	}

	internal void AnimateShot(RosmontisAttack attack, int slot) {
		if (Main.dedServ || Player.dead || Player.HeldItem.ModItem is not RosmontisSwordShield)
			return;

		controller ??= new RosmontisVisualEffectController(Player);
		if (slot >= 0)
			controller.LaunchMarkSword(slot, false);
		else if (attack == RosmontisAttack.TerminalBlockade) {
			controller.StartShootAnimation(2);
			controller.StartShootAnimation(3);
		}
		else
			controller.ShootAnimationForBase();
	}

	internal void ReleaseMark(int slot) {
		if (!Main.dedServ && !Player.dead && Player.HeldItem.ModItem is RosmontisSwordShield)
			controller?.ReturnMarkSword(slot);
	}
}

public class RosmontisVisualEffectController
	{
		private readonly RosmontiWeaponInPlayerDrawer[] weaponDrawers;

		public RosmontisVisualEffectController(Player player)
		{
			weaponDrawers = new[]
			{
				CreateDrawer(player, 25f, true, "Rosmontis Sword1", 0),
				CreateDrawer(player, -25f, true, "Rosmontis Sword2", 1),
				CreateDrawer(player, 35f, true, "Rosmontis Sword3", 2),
				CreateDrawer(player, -35f, true, "Rosmontis Sword4", 3)
			};

			weaponDrawers[0].DrawInFrontOfPlayer = true;
			weaponDrawers[1].DrawInFrontOfPlayer = true;
			weaponDrawers[2].DrawBehindPlayer = true;
			weaponDrawers[3].DrawBehindPlayer = true;

			PlayerExtraDrawerSystem system = ModContent.GetInstance<PlayerExtraDrawerSystem>();
			for (int i = 0; i < weaponDrawers.Length; i++)
				system.RegisterExtraDrawer(weaponDrawers[i], player);
		}

		public void StartOnEquipingWeaponAnimation()
		{
			foreach (RosmontiWeaponInPlayerDrawer drawer in weaponDrawers)
				drawer.StartOnEquipingWeaponAnimation();
		}

		public void ReturnMarkSword(int index)
		{
			weaponDrawers[index].StartOnEquipingWeaponAnimation();
		}

		public void StartOnDisEquipingWeaponAnimation()
		{
			foreach (RosmontiWeaponInPlayerDrawer drawer in weaponDrawers)
				drawer.StartOnDisEquipingWeaponAnimation();
		}

		public void StartShootAnimation(int indexs, bool shouldReturn = true)
		{
			weaponDrawers[indexs].StartShootAnimation(indexs,shouldReturn);
		}

		public void LaunchMarkSword(int indexs, bool shouldReturn = true)
		{
			weaponDrawers[indexs].StartSpeicalShootAnimation(indexs,shouldReturn);
		}

		public void ShootAnimationForBase() {
			bool ready1 = weaponDrawers[2].CurrentAnimationType == RosmontiWeaponAnimationType.Weaponing;
			bool ready2= weaponDrawers[3].CurrentAnimationType == RosmontiWeaponAnimationType.Weaponing;

			if ((ready1 && ready2) || (!ready1 && !ready2)) {
				int randomIndex = Main.rand.Next(2, 4);
				StartShootAnimation(randomIndex);
				return;
			}

			if (ready1) {
				StartShootAnimation(2);
				return;
			}

			if (ready2) {
				StartShootAnimation(3);
				return;
			}
		}
		private static RosmontiWeaponInPlayerDrawer CreateDrawer(
			Player player,
			float rotationDegrees,
			bool chasingPlayer,
			string textureName,
			int index)
		{
			Texture2D texture = ModContent.Request<Texture2D>(
				$"ArknightsMod/Content/Projectiles/Sniper/Rosmontis/WeaponInPlayer/{textureName}",
				AssetRequestMode.ImmediateLoad).Value;
			Texture2D glowTexture = ModContent.Request<Texture2D>(
				$"ArknightsMod/Content/Projectiles/Sniper/Rosmontis/WeaponInPlayer/{textureName}_Glow",
				AssetRequestMode.ImmediateLoad).Value;

			return new RosmontiWeaponInPlayerDrawer(
				player,
				MathHelper.ToRadians(rotationDegrees),
				chasingPlayer,
				texture,
				glowTexture,
				index);
		}
	}
