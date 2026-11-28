using System;
using System.IO;
using ArknightsMod.Content.Items.Weapons.Guard.Reaper;
using ArknightsMod.Content.SwingHelper;
using ArknightsMod.Players;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.Guard.Entelechia
{
	public class EntelechiaScythe_Projectile : ModProjectile
	{
		private const int SwingFrames = 30;
		private static readonly Color[] TrailColors = [Color.DarkRed, Color.Black];
		private SwingHelper.SwingHelper helper;
		private Item boundItem;
		private float observedSwing;
		private int swingDuration = SwingFrames;
		private bool swinging;

		private int WeaponType => (int)Projectile.ai[2];

		internal bool Matches(Item item) => Projectile.active && ReferenceEquals(Projectile.ModProjectile, this)
			&& item.type == WeaponType && ReferenceEquals(boundItem, item);

		internal void BeginSwing(Player player, Vector2 velocity, int damage, float knockback) {
			Projectile.ai[0]++;
			Projectile.ai[1] = velocity.SafeNormalize(new Vector2(player.direction, 0)).ToRotation();
			swingDuration = player.itemAnimationMax > 0 ? player.itemAnimationMax : SwingFrames;
			Projectile.damage = damage;
			Projectile.knockBack = knockback;
			Projectile.CritChance = player.GetWeaponCrit(player.HeldItem);
			Projectile.netUpdate = true;
		}

		public override void SetDefaults() {
			Projectile.width = Projectile.height = 10;
			Projectile.friendly = true;
			Projectile.penetrate = -1;
			Projectile.tileCollide = false;
			Projectile.usesLocalNPCImmunity = true;
			Projectile.ownerHitCheck = true;
			Projectile.DamageType = DamageClass.MeleeNoSpeed;
			Projectile.ignoreWater = true;
			Projectile.localNPCHitCooldown = 11;
			Projectile.netImportant = true;
			Projectile.timeLeft = 2;
		}

		public override bool ShouldUpdatePosition() => false;

		public override void OnSpawn(IEntitySource source) {
			boundItem = Main.player[Projectile.owner].HeldItem;
		}

		private void PrepareBlade(Player owner, ScytheWeapon weapon) {
			helper = new BladeSwingHelper()
				.SetProj(Projectile)
				.SetPlayer(owner)
				.SetSwingRad(MathHelper.Pi);
			if (!Main.dedServ)
				helper.SetTex(ModContent.Request<Texture2D>(weapon.HeldBladeTexture, AssetRequestMode.ImmediateLoad).Value);
			helper.handleLength = new Vector2(30, 0);
			helper.swordLength = new Vector2(73, 0);
			helper.setoff = new Vector2(-25, 0);
		}

		public override bool? CanDamage() => swinging ? null : false;

		public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) =>
			swinging && helper.Colliding(targetHitbox);

		public override void AI() {
			Player player = Main.player[Projectile.owner];
			if (!player.active || player.dead || player.HeldItem.ModItem is not ScytheWeapon weapon
				|| player.HeldItem.type != WeaponType || player.noItems || player.CCed
				|| player.whoAmI == Main.myPlayer && !Matches(player.HeldItem)) {
				Projectile.Kill();
				return;
			}

			if (helper == null)
				PrepareBlade(player, weapon);

			Projectile.timeLeft = 2;
			if (observedSwing != Projectile.ai[0]) {
				observedSwing = Projectile.ai[0];
				helper.ReloadIndex();
				helper.swingTime = 0;
				helper.SwingUseTime = swingDuration;
				player.ChangeDir(MathF.Cos(Projectile.ai[1]) >= 0 ? 1 : -1);
				helper.PointMouseRad(Projectile.ai[1]);
				Array.Clear(Projectile.localNPCImmunity);
				swinging = true;
			}

			if (!swinging) {
				helper.Move();
			}
			else if ((Main.dedServ && helper.swingTime > swingDuration) || helper.Swing()) {
				swinging = false;
			}
		}

		public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers) {
			Player owner = Main.player[Projectile.owner];
			if (owner.HeldItem.ModItem is LaPlumaScythe)
				owner.GetModPlayer<ReaperPlayer>().ModifyCut(target, ref modifiers);
		}

		public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone) {
			Player owner = Main.player[Projectile.owner];
			if (owner.HeldItem.ModItem is ReaperWeapon)
				owner.GetModPlayer<ReaperPlayer>().OnCut(target, damageDone);
		}

		public override bool PreDraw(ref Color lightColor) {
			if (helper == null)
				return false;

			helper.DrawBlade(Main.spriteBatch);
			if (swinging)
				helper.DrawTrip(SwingHelper.SwingHelper.SwingEffect.Zero, TrailColors, Main.spriteBatch,
					300, 32, SwingHelper.SwingHelper.TripTex.Streamline);
			return false;
		}

		public override void SendExtraAI(BinaryWriter writer) => writer.Write(swingDuration);
		public override void ReceiveExtraAI(BinaryReader reader) => swingDuration = Math.Max(1, reader.ReadInt32());

		private sealed class BladeSwingHelper() : SwingHelper.SwingHelper(SwingFrames, 3)
		{
			public override Vector2 texSize => Main.dedServ ? new Vector2(80, 84) : base.texSize;
		}
	}
}
