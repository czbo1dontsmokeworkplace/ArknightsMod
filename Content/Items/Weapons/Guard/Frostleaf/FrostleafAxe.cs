using ArknightsMod.Content.Items.Weapons;
using ArknightsMod.Players;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;
using ArknightsMod.Content;
using ArknightsMod.Content.Projectiles.Guard.Frostleaf;
using Terraria.DataStructures;
using Microsoft.Xna.Framework;

namespace ArknightsMod.Content.Items.Weapons.Guard.Frostleaf
{
	public class FrostleafAxe : ExpansionWeaponBase
	{
		protected override int[] EliteDamage => [40, 48, 58];

        public override void AddRecipes() => CreateRecipe()
            .AddIngredient<global::ArknightsMod.Content.Items.Weapons.Guard.BladeRoutes.MidnightSword>()
            .AddIngredient(ItemID.IceBlock, 30).AddIngredient(ItemID.Bone, 15).AddTile(TileID.Anvils).Register();

		private static SoundStyle SkillActiveSfx;

		public override void Load() {
			SkillActiveSfx = new SoundStyle("ArknightsMod/Sounds/SkillActive1") { Volume = 0.5f, MaxInstances = 2 };
		}

		public override void SetDefaults() {
			Item.damage = EliteDamage[0];
			Item.DamageType = DamageClass.Melee;
			Item.width = 60;
			Item.height = 62;
			Item.useTime = 31;
			Item.useAnimation = 31;
			Item.knockBack = 7f;
			Item.value = Item.sellPrice(silver: 35);
			Item.rare = ItemRarityID.Green;
			Item.autoReuse = true;
			Item.useStyle = ItemUseStyleID.Swing;
			Item.crit = 4;
            Item.noMelee=Item.noUseGraphic=true;Item.shootsEveryUse=true;
            Item.shoot=ModContent.ProjectileType<Frostleaf_Axe>();Item.shootSpeed=8f;
            Item.UseSound=SoundID.Item1;
		}

		public override bool AltFunctionUse(Player player) => true;

		public override void HoldItem(Player player) {
			if (Main.myPlayer != player.whoAmI)
				return;

			var mp = player.GetModPlayer<WeaponPlayer>();
			// S1「寒霜枪刃」改为自动释放：蓄满后下一次攻击自动变为强化（×1.5 冰刃并冰冻），无需手动按键。
			// !mp.SkillActive 充当"已上膛"标记，命中后 ModifyHitNPC 会置 false，待重新蓄满才会再次自动上膛，
			// 天然防止每帧重复触发。
			if (mp.Skill == 0 && mp.StockCount > 0 && !mp.SkillActive) {
				mp.SkillActive = true;
				mp.SkillTimer = 0;
				mp.DelStockCount();
				SoundEngine.PlaySound(SkillActiveSfx, player.Center);
			}
		}

		public override bool CanUseItem(Player player) {
			return !ArknightsKeybinds.SkillActivatePressed(player) && player.ownedProjectileCounts[Item.shoot] == 0;
		}
        public override bool Shoot(Player player,EntitySource_ItemUse_WithAmmo source,Vector2 position,Vector2 velocity,int type,int damage,float knockback)
        {
            if (player.whoAmI == Main.myPlayer)
            {
                float aim = velocity.SafeNormalize(Vector2.UnitX * player.direction).ToRotation();
                int mode = player.GetModPlayer<Frostleaf_Player>().NextAttack();
                Projectile.NewProjectile(source, player.MountedCenter, Vector2.Zero, type, damage, knockback,
                    player.whoAmI, aim, System.Math.Max(4, player.itemAnimationMax), mode);
            }
            return false;
        }

		public override void ModifyWeaponDamage(Player player, ref StatModifier damage) {
			base.ModifyWeaponDamage(player, ref damage);
			var mp = player.GetModPlayer<WeaponPlayer>();
			// S1 寒霜枪刃：激活后下一击 ×1.5 伤害
			if (mp.SkillActive && mp.Skill == 0)
				damage *= 1.5f;
		}

		public override void ModifyHitNPC(Player player, NPC target, ref NPC.HitModifiers modifiers) {
			var mp = player.GetModPlayer<WeaponPlayer>();
			if (!mp.SkillActive) return;

			if (mp.Skill == 0) {
				// S1 寒霜枪刃：命中时冰冻目标，技能立即结束（一次性）
				target.AddBuff(BuffID.Frozen, 3 * 60);
				mp.SkillActive = false;
			} else if (mp.Skill == 1) {
				// S2 凝冰枪刃：每击减速，40% 概率冰冻 2 秒
				target.AddBuff(BuffID.Slow, 3 * 60);
				if (Main.rand.NextFloat() < 0.4f)
					target.AddBuff(BuffID.Frozen, 2 * 60);
			}
		}
	}
}
