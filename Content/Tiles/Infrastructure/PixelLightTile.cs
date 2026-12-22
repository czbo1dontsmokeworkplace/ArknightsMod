using System;
using ArknightsMod.Content.Items.Placeable.Infrastructure;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ObjectData;

namespace ArknightsMod.Content.Tiles.Infrastructure;

// 隐形光源方块：无碰撞、平时完全不可见，只有手持同名物品时由 PixelLightSystem 画出描边和亮度值。
// 数据直接存在物块帧里（TileFrameX = 亮度等级，TileFrameY = RGB555 颜色），随世界存档和物块同步，无需 TileEntity。
public class PixelLightTile : ModTile
{
    public const int MaxLevel = 20;       // 10 级 = 正午自然光（1.0），超过 10 级照得更远
    public const int DefaultLevel = 10;
    public const short White = 0x7FFF;

    // 只提供占位贴图满足加载要求，PreDraw 返回 false，永远不会画出来。
    public override string Texture => "Terraria/Images/Tiles_" + TileID.Glass;

    public override void SetStaticDefaults()
    {
        Main.tileFrameImportant[Type] = true;
        Main.tileLighted[Type] = true;
        Main.tileSolid[Type] = false;
        Main.tileBlockLight[Type] = false;
        Main.tileNoAttach[Type] = true;
        Main.tileWaterDeath[Type] = false;
        Main.tileLavaDeath[Type] = false;
        TileID.Sets.DisableSmartCursor[Type] = true;

        // TileObjectData 只为了能凭空放置（不需要相邻方块或墙）。
        TileObjectData.newTile.CopyFrom(TileObjectData.Style1x1);
        TileObjectData.newTile.AnchorBottom = default;
        TileObjectData.newTile.AnchorWall = false;
        TileObjectData.newTile.WaterDeath = false;
        TileObjectData.newTile.LavaDeath = false;
        TileObjectData.newTile.LavaPlacement = Terraria.Enums.LiquidPlacement.Allowed;
        TileObjectData.addTile(Type);
    }

    public static bool IsAt(int i, int j)
        => WorldGen.InWorld(i, j, 1) && Main.tile[i, j].HasTile && Main.tile[i, j].TileType == ModContent.TileType<PixelLightTile>();

    public static int GetLevel(int i, int j) => Math.Clamp((int)Main.tile[i, j].TileFrameX, 0, MaxLevel);

    public static Color GetColor(int i, int j)
    {
        int packed = Main.tile[i, j].TileFrameY;
        return new Color((packed >> 10 & 31) * 255 / 31, (packed >> 5 & 31) * 255 / 31, (packed & 31) * 255 / 31);
    }

    public static short Pack(int r5, int g5, int b5) => (short)(r5 << 10 | g5 << 5 | b5);

    // 本地修改后同步给服务器和其他客户端。
    public static void SetData(int i, int j, int level, short color)
    {
        Tile tile = Main.tile[i, j];
        tile.TileFrameX = (short)Math.Clamp(level, 0, MaxLevel);
        tile.TileFrameY = color;
        if (Main.netMode == NetmodeID.MultiplayerClient)
            NetMessage.SendTileSquare(-1, i, j);
    }

    public override void PlaceInWorld(int i, int j, Item item) => SetData(i, j, Content.Systems.PixelLightSystem.LastLevel, Content.Systems.PixelLightSystem.LastColor);

    public override void ModifyLight(int i, int j, ref float r, ref float g, ref float b)
    {
        float strength = GetLevel(i, j) / 10f;
        Color color = GetColor(i, j);
        r = color.R / 255f * strength;
        g = color.G / 255f * strength;
        b = color.B / 255f * strength;
    }

    // 帧里存的是数据而不是贴图坐标，必须跳过原版的帧校验，否则会被当成非法帧拆掉。
    public override bool TileFrame(int i, int j, ref bool resetFrame, ref bool noBreak) => false;

    public override bool PreDraw(int i, int j, SpriteBatch spriteBatch) => false;

    public override bool PreDrawPlacementPreview(int i, int j, SpriteBatch spriteBatch, ref Rectangle frame,
        ref Vector2 position, ref Color color, bool validPlacement, ref SpriteEffects spriteEffects) => false;

    // 镐子、爆炸、方块替换都碰不到它；回收只能手持本物品左键点它。
    public override bool CanKillTile(int i, int j, ref bool blockDamaged) => blockDamaged = false;
    public override bool CanExplode(int i, int j) => false;
    public override bool CanReplace(int i, int j, int tileTypeBeingPlaced) => false;
    public override bool Slope(int i, int j) => false;
    public override bool CreateDust(int i, int j, ref int type) => false;

    public static void Remove(Player player, int i, int j)
    {
        Main.tile[i, j].ClearTile();
        if (Main.netMode == NetmodeID.MultiplayerClient)
            NetMessage.SendTileSquare(-1, i, j);
        player.QuickSpawnItem(player.GetSource_TileInteraction(i, j), ModContent.ItemType<PixelLightBlock>());
    }
}
