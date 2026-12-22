using ArknightsMod.Content.Players;
using ArknightsMod.Content.Systems;
using ArknightsMod.Content.Tiles.Infrastructure;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Items.Placeable.Infrastructure;

public class PixelLightBlock : ArknightsInfraBlock
{
    // 没有自己的贴图：占位贴图不会被画出来，物品栏和掉落物都用代码画红色描边方块。
    public override string Texture => "Terraria/Images/Item_" + ItemID.Glass;

    public static LocalizedText Text(string key)
        => Language.GetText("Mods.ArknightsMod.Items.PixelLightBlock." + key);

    public override void SetDefaults()
    {
        Item.DefaultToPlaceableTile(ModContent.TileType<PixelLightTile>());
        Item.width = Item.height = 16;
        Item.noUseGraphic = true;
        Item.value = Item.sellPrice(0, 0, 0, 30);
    }

    // 刚拆掉一个方块时，同一次按住左键不能立刻又放回去。
    public override bool CanUseItem(Player player) => !player.GetModPlayer<PixelLightPlayer>().WaitForRelease;

    public override bool PreDrawInInventory(SpriteBatch spriteBatch, Vector2 position, Rectangle frame,
        Color drawColor, Color itemColor, Vector2 origin, float scale)
    {
        int size = (int)(24 * Main.inventoryScale);
        PixelLightSystem.DrawFrame(spriteBatch, position - new Vector2(size / 2f), size, drawColor);
        return false;
    }

    public override bool PreDrawInWorld(SpriteBatch spriteBatch, Color lightColor, Color alphaColor,
        ref float rotation, ref float scale, int whoAmI)
    {
        PixelLightSystem.DrawFrame(spriteBatch, Item.Center - Main.screenPosition - new Vector2(8), 16, Color.White);
        return false;
    }
}
