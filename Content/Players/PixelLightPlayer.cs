using System;
using ArknightsMod.Content.Items.Placeable.Infrastructure;
using ArknightsMod.Content.Systems;
using ArknightsMod.Content.Tiles.Infrastructure;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameInput;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Players;

// 手持隐形光源方块时的操作：左键点已有方块回收、右键开关面板、滚轮调节。
internal sealed class PixelLightPlayer : ModPlayer
{
    private const string ScrollLockKey = "ArknightsMod/PixelLight";

    private bool wasLeft, wasRight;

    public bool WaitForRelease { get; private set; }

    // 与放置距离一致：能放到的位置就能回收和设置。
    public static bool InReach(Player player, int x, int y)
    {
        int reach = player.HeldItem.tileBoost + player.blockRange;
        return x >= player.position.X / 16f - Player.tileRangeX - reach
            && x <= (player.position.X + player.width) / 16f + Player.tileRangeX + reach - 1
            && y >= player.position.Y / 16f - Player.tileRangeY - reach
            && y <= (player.position.Y + player.height) / 16f + Player.tileRangeY + reach - 2;
    }

    public override void PreUpdate()
    {
        if (Main.myPlayer != Player.whoAmI)
            return;
        // 自己记录按下瞬间，不依赖原版的 mouseXxxRelease（它在玩家更新阶段的时机不固定）。
        bool leftPressed = Main.mouseLeft && !wasLeft;
        bool rightPressed = Main.mouseRight && !wasRight;
        wasLeft = Main.mouseLeft;
        wasRight = Main.mouseRight;
        if (!Main.mouseLeft)
            WaitForRelease = false;

        if (Player.dead || Player.HeldItem.type != ModContent.ItemType<PixelLightBlock>()
            || Main.playerInventory || Main.drawingPlayerChat)
            return;

        int notches = Math.Sign(PlayerInput.ScrollWheelDelta);

        // 鼠标在面板上：滚轮调停着的那条滑条，否则调亮度。
        if (PixelLightSystem.MouseOverPanel && PixelLightSystem.TryGetEditing(out Point16 edit)) {
            PlayerInput.LockVanillaMouseScroll(ScrollLockKey);
            if (notches != 0)
                PixelLightSystem.Nudge(edit.X, edit.Y, Math.Max(0, PixelLightSystem.HoveredSlider), notches);
            return;
        }
        if (Player.mouseInterface)
            return;

        Point16 target = Main.MouseWorld.ToTileCoordinates16();
        int x = target.X, y = target.Y;
        if (!PixelLightTile.IsAt(x, y) || !InReach(Player, x, y))
            return;

        // 对着光源方块时，滚轮只调亮度，不切换快捷栏。
        PlayerInput.LockVanillaMouseScroll(ScrollLockKey);
        if (notches != 0)
            PixelLightSystem.Nudge(x, y, 0, notches);

        if (rightPressed) {
            Main.mouseRightRelease = false;
            PixelLightSystem.TogglePanel(x, y);
        }
        else if (leftPressed) {
            WaitForRelease = true;
            PixelLightTile.Remove(Player, x, y);
        }
    }
}
