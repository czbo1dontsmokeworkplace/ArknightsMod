using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Graphics;
using Terraria.Graphics.Renderers;
using Terraria.ModLoader;

namespace ArknightsMod.Content.SwingHelper;

internal sealed class SwingPlayerOcclusionSystem : ModSystem
{
    private static readonly Dictionary<SwingHelper, uint> blades = new();
    private static readonly List<SwingHelper> expired = new();

    internal static ulong DrawFrame { get; private set; }

    public override void Load()
    {
        if (Main.dedServ)
            return;
        Main.OnPreDraw += BeginDrawFrame;
        On_LegacyPlayerRenderer.DrawPlayerFull += DrawPlayerWithBlade;
    }

    public override void Unload()
    {
        if (!Main.dedServ)
        {
            Main.OnPreDraw -= BeginDrawFrame;
            On_LegacyPlayerRenderer.DrawPlayerFull -= DrawPlayerWithBlade;
            Main.QueueMainThreadAction(SwingBladeRenderer.Unload);
        }
        blades.Clear();
        expired.Clear();
        DrawFrame = 0;
    }

    internal static void Register(SwingHelper helper)
    {
        if (!Main.dedServ && helper.player != null && helper.proj != null)
            blades[helper] = Main.GameUpdateCount;
    }

    private static void BeginDrawFrame(GameTime gameTime)
    {
        DrawFrame++;
        expired.Clear();
        foreach (var pair in blades)
        {
            SwingHelper helper = pair.Key;
            if (Main.gameMenu || !helper.HasProjectedSwingPose || !helper.player.active || helper.player.dead
                || !helper.proj.active || unchecked(Main.GameUpdateCount - pair.Value) > 1u)
                expired.Add(helper);
        }
        foreach (SwingHelper helper in expired)
            blades.Remove(helper);
    }

    public override void PostDrawTiles()
    {
        if (Main.dedServ || Main.gameMenu)
            return;
        // 在普通弹幕绘制前提交后段，避免弹幕先绘制完整刀身。
        foreach (SwingHelper helper in blades.Keys)
            helper.DrawBehindPlayerBlade(Main.GameViewMatrix.TransformationMatrix, DrawFrame);
    }

    private static void DrawPlayerWithBlade(On_LegacyPlayerRenderer.orig_DrawPlayerFull orig,
        LegacyPlayerRenderer self, Camera camera, Player player)
    {
        if (!Main.gameMenu && player.active && !player.dead
            && (uint)player.whoAmI < Main.maxPlayers && ReferenceEquals(player, Main.player[player.whoAmI]))
        {
            foreach (SwingHelper helper in blades.Keys)
            {
                if (ReferenceEquals(helper.player, player) && helper.proj.active)
                    helper.DrawBehindPlayerBlade(camera.GameViewMatrix.TransformationMatrix, DrawFrame);
            }
        }
        orig(self, camera, player);
    }
}
