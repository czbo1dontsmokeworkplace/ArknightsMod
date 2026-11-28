using System.IO;
using ArknightsMod.Content.Items.Armor;
using ArknightsMod.Content.Items.Armor.Supporter.CivilightEterna;
using ArknightsMod.Content.Items.Weapons.Medic;
using ArknightsMod.Systems.Gameplay.OperatorTags;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.Supporter.CivilightEterna
{
	public class CivilightDustMote : ModProjectile
	{
		public override string Texture => "Terraria/Images/Projectile_502";

		// ai[0]：三个环绕槽位；ai[1]：剩余冷却；ai[2]：实际套装穿戴者。
		private float orbitAngle;

		public override void SetDefaults() {
			Projectile.width = 16;
			Projectile.height = 16;
			Projectile.friendly = false;
			Projectile.hostile = false;
			Projectile.tileCollide = false;
			Projectile.timeLeft = 2;
			Projectile.penetrate = -1;
			// 后加入的客户端也要收到已经存在的微尘及其冷却。
			Projectile.netImportant = true;
		}

		public override void AI() {
			Projectile.timeLeft = 2;
			int wearerIndex = (int)Projectile.ai[2];
			if ((uint)wearerIndex >= Main.maxPlayers) {
				if (Main.netMode != NetmodeID.MultiplayerClient)
					Projectile.Kill();
				return;
			}
			Player owner = Main.player[wearerIndex];
			if (!owner.active || owner.dead || !owner.GetModPlayer<CivilightEternaSetPlayer>().CivilightEternaSetActive) {
				// 客户端可能还没收到装备信息，由服务器统一决定销毁。
				if (Main.netMode != NetmodeID.MultiplayerClient)
					Projectile.Kill();
				return;
			}

			int slot = (int)Projectile.ai[0];
			// 使用随弹幕同步的角度，避免各端本地时钟不同导致视觉与治疗位置错开。
			orbitAngle = MathHelper.WrapAngle(orbitAngle + 2f / 60f);
			float angle = orbitAngle + slot * MathHelper.TwoPi / 3f;
			Projectile.Center = owner.Center + angle.ToRotationVector2() * 56f;

			if (Projectile.ai[1] > 0f) {
				Projectile.ai[1]--;
				if (Projectile.ai[1] <= 0f && Main.netMode != NetmodeID.MultiplayerClient)
					Projectile.netUpdate = true;
				return;
			}

			if (Main.netMode == NetmodeID.MultiplayerClient)
				return;

			for (int i = 0; i < Main.maxPlayers; i++) {
				Player ally = Main.player[i];
				if (!ally.active || ally.dead || ally.whoAmI == owner.whoAmI)
					continue;
				if (!MedicHealingNet.Allied(owner, ally))
					continue;

				if (!OperatorTagRegistry.TryGetFromHelmet(ally.armor[0].type, out _))
					continue;

				if (Vector2.Distance(ally.Center, Projectile.Center) > 24f)
					continue;

				OperatorSkillHealHelper.ApplyHeal(ally, owner.statLifeMax2 / 10, owner);
				Projectile.ai[1] = 6 * 60;
				Projectile.netUpdate = true;
				break;
			}
		}

		public override void SendExtraAI(BinaryWriter writer) => writer.Write(orbitAngle);

		public override void ReceiveExtraAI(BinaryReader reader) => orbitAngle = reader.ReadSingle();

		public override bool PreDraw(ref Color lightColor) => Projectile.ai[1] <= 0f;
	}
}
