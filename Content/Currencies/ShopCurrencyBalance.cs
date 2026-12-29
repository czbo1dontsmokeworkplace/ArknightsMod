using ArknightsMod.Content.Items;
using ArknightsMod.Content.NPCs.Friendly;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;
using Terraria.GameContent;
using Terraria.GameContent.UI;
using Terraria.Localization;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Currencies
{
	[Autoload(Side = ModSide.Client)]
	public sealed class ShopCurrencyBalance : ModSystem
	{
		public override void Load() => On_CustomCurrencyManager.DrawSavings += DrawBalance;

		private static void DrawBalance(On_CustomCurrencyManager.orig_DrawSavings orig, SpriteBatch sb,
			int currencyIndex, float shopx, float shopy, bool horizontal) {
			if (horizontal || Main.npcShop <= 0 || !Main.playerInventory ||
				(currencyIndex != ArknightsMod.OriginiumIngotCurrencyId && currencyIndex != ArknightsMod.OrundumCurrencyId)) {
				orig(sb, currencyIndex, shopx, shopy, horizontal);
				return;
			}

			int type = currencyIndex == ArknightsMod.OriginiumIngotCurrencyId
				? ModContent.ItemType<OriginiumIngot>() : ModContent.ItemType<Orundum>();
			Player player = Main.LocalPlayer;
			int total = CountAvailable(player, type);
			if (total == 0)
				return;

			// 放在商店标题这行，避免第一排商品的提示框挡住下方的储蓄栏。
			var font = FontAssets.MouseText.Value;
			float x = shopx + font.MeasureString(Lang.inter[28].Value).X + 16f;
			if (player.TalkNPC?.type == ModContent.NPCType<Closure>() && !string.IsNullOrEmpty(ClosureShopTitleState.Current))
				x += font.MeasureString(ClosureShopTitleState.Current).X + 12f;

			string text = Language.GetTextValue("Mods.ArknightsMod.Currencies.Held", total);
			Utils.DrawBorderStringFourWay(sb, font, text, x, shopy, Color.White * (Main.mouseTextColor / 255f), Color.Black, Vector2.Zero);
			Main.GetItemDrawFrame(type, out Texture2D texture, out Rectangle frame);
			float scale = Math.Min(1f, 22f / Math.Max(frame.Width, frame.Height));
			Vector2 center = new(x + font.MeasureString(text).X + 15f, shopy + 10f);
			sb.Draw(texture, center, frame, Color.White, 0f, frame.Size() / 2f, scale, SpriteEffects.None, 0f);
		}

		private static int CountAvailable(Player player, int type) {
			// 两种货币均为一件一单位。按 CanAfford 的可用槽位统计，显示实际持有量，不截断多组堆叠。
			int Count(ReadOnlySpan<Item> items) {
				int count = 0;
				foreach (Item item in items) {
					if (item.type == type && !item.IsAir)
						count += item.stack;
				}
				return count;
			}

			// 排除弹药栏 (54–57) 和鼠标上的物品 (58)。
			return Count(player.inventory.AsSpan(0, 54)) + Count(player.bank.item)
				+ Count(player.bank2.item) + Count(player.bank3.item) + Count(player.bank4.item);
		}
	}
}
