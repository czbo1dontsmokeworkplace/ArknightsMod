using ArknightsMod.Content.Items.Weapons;
using ArknightsMod.Content.Projectiles.Sniper.Meteor;
using ArknightsMod.Players;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using Microsoft.Xna.Framework;
using ArknightsMod.Content;

namespace ArknightsMod.Content.Items.Weapons.Sniper.Meteor
{
	public class MeteorBow : ExpansionWeaponBase
	{
		protected override int[] EliteDamage => [35, 42, 51];

		private static SoundStyle SkillActiveSfx;

		public override void Load() {
			SkillActiveSfx = new SoundStyle("ArknightsMod/Sounds/SkillActive1") { Volume = 0.5f, MaxInstances = 2 };
		}

		public override void SetDefaults() {
			Item.damage = EliteDamage[0];
			Item.DamageType = DamageClass.Ranged;
			Item.width = 24;
			Item.height = 56;
			Item.useTime = 15;
			Item.useAnimation = 15;
			Item.knockBack = 2f;
			Item.value = Item.sellPrice(silver: 30);
			Item.rare = ItemRarityID.Green;
			Item.autoReuse = true;
			Item.noMelee = true;
			Item.shoot = ProjectileID.WoodenArrowFriendly;
			Item.useAmmo = AmmoID.Arrow;
			Item.crit = 4;
			Item.shootSpeed = 15f;
			Item.useStyle = ItemUseStyleID.Shoot;
		}

        public override void AddRecipes() => CreateRecipe().AddIngredient<Rangers.RangersBow>().AddIngredient(ItemID.HellstoneBar, 12).AddTile(TileID.Anvils).Register();
		public override void SetStaticDefaults() => ItemID.Sets.ItemsThatAllowRepeatedRightClick[Type] = true;
		public override bool AltFunctionUse(Player player) => true;

		public override bool CanUseItem(Player player) {
			var mp = player.GetModPlayer<WeaponPlayer>();

			if (ArknightsKeybinds.SkillActivatePressed(player)) {
				// S1 已改为自动释放，技能键对其不生效；此处仅保留 S2 的手动开启
				if (mp.Skill == 1 && mp.StockCount > 0 && !mp.SkillActive) {
					mp.SkillActive = true;
					mp.SkillTimer = 0;
					mp.DelStockCount();
					if (!MeteorOriginalAudio.TryPlay(player.whoAmI, player.Center, MeteorCue.SkillTwoStart))
						SoundEngine.PlaySound(SkillActiveSfx, player.Center);

					// Each shaft applies its own damage and armor break on contact.
                    if (player.whoAmI == Main.myPlayer)
                    {
                        var targets = new System.Collections.Generic.List<NPC>();
                        foreach (NPC npc in Main.ActiveNPCs)
                            if (npc.CanBeChasedBy() && npc.DistanceSQ(player.Center) <= 700f*700f) targets.Add(npc);
                        targets.Sort((x,y)=>x.DistanceSQ(player.Center).CompareTo(y.DistanceSQ(player.Center)));
                        Vector2 aim=(Main.MouseWorld-player.MountedCenter).SafeNormalize(Vector2.UnitX*player.direction);
                        for (int n=0;n<5;n++)
                        {
                            NPC npc=n<targets.Count ? targets[n] : null;
                            Vector2 start=player.MountedCenter+aim.RotatedBy(MathHelper.PiOver2)*((n-2)*6);
                            Vector2 axis=npc==null?aim.RotatedBy((n-2)*.14f):(npc.Center-start).SafeNormalize(aim);
                            Projectile.NewProjectile(player.GetSource_ItemUse(Item),start,axis*17,
                                ModContent.ProjectileType<global::ArknightsMod.Content.Projectiles.EmeraldVolley>(),
                                player.GetWeaponDamage(Item)*2,Item.knockBack,player.whoAmI,npc?.whoAmI??-1);
                        }
                    }
                    mp.SkillActive = false;
				}
				return false;
			}

			mp.OffensiveRecovery();
			return base.CanUseItem(player);
		}

		public override void HoldItem(Player player) {
			base.HoldItem(player);
			var mp = player.GetModPlayer<WeaponPlayer>();
			// S1「箭矢强化」改为自动释放：蓄满后下一击自动射出强化箭（×1.8），无需手动按键。
			// !mp.SkillActive 充当"已上膛"标记，射出后 Shoot 会置 false，待重新蓄满才会再次自动上膛。
			if (mp.Skill == 0 && mp.StockCount > 0 && !mp.SkillActive) {
				mp.SkillActive = true;
				mp.SkillTimer = 0;
				mp.DelStockCount();
				SoundEngine.PlaySound(SkillActiveSfx, player.Center);
			}
		}

		public override void ModifyWeaponDamage(Player player, ref StatModifier damage) {
			base.ModifyWeaponDamage(player, ref damage);
			var mp = player.GetModPlayer<WeaponPlayer>();
			// S1：箭矢射出时造成 180% 伤害
			if (mp.SkillActive && mp.Skill == 0)
				damage *= 1.8f;
		}

		public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source,
				Vector2 position, Vector2 velocity, int type, int damage, float knockback) {
			var mp = player.GetModPlayer<WeaponPlayer>();
			int shot = Archers.ArcherBasicAmmo.Converts(source.AmmoItemIdUsed)
				? ModContent.ProjectileType<global::ArknightsMod.Content.Projectiles.Sniper.BowAmmoPorts.MeteorSootArrow>()
				: type;

			if (mp.SkillActive && mp.Skill == 0) {
				// The skill enhances the selected projectile after the wooden-arrow conversion.
				if (player.whoAmI == Main.myPlayer) {
					int index = Projectile.NewProjectile(source, position, velocity, shot, damage, knockback, player.whoAmI);
					if (Main.projectile.IndexInRange(index)) {
						Projectile arrow = Main.projectile[index];
						arrow.GetGlobalProjectile<Archers.MeteorArrowEnhancement>().Configure(arrow);
                        arrow.GetGlobalProjectile<global::ArknightsMod.Content.Projectiles.ArcherWake>().Mark(arrow,1);
						arrow.GetGlobalProjectile<MeteorOriginalContact>().SuppressNormal = true;
						MeteorOriginalAudio.TryPlay(player.whoAmI, position, MeteorCue.SkillOneRelease);
					}
				}
				mp.SkillActive = false;
				return false;
			}
            if (shot != type)
            {
                if (player.whoAmI == Main.myPlayer)
                    Projectile.NewProjectile(source, position, velocity, shot, damage, knockback, player.whoAmI);
                return false;
            }
            return base.Shoot(player, source, position, velocity, type, damage, knockback);
		}
	}
}
