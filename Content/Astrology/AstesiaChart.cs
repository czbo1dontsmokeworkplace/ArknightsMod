using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.UI;

namespace ArknightsMod.Content.Astrology;

// Rendering geometry, state palette, textures, and animation curves ported from the local
// RR LeonidConstellationMatrixUI and its original Calamity particle inputs. No runtime cross-mod dependency.
internal sealed partial class AstesiaChart : ModSystem
{
    private const float NodeRadius = 20;
    private static readonly Color Lit = new(255, 223, 113);
    private static readonly Color Dormant = new(88, 101, 159);
    private static readonly Color Pale = new(204, 216, 255);
    private static readonly Color[] Hues =
    [
        new(255, 146, 120), new(132, 234, 163), new(177, 149, 255), new(103, 222, 255), new(255, 194, 92)
    ];
    internal static Color Hue(StarPath path) => Hues[(int)path];

    private static readonly Vector2[] Branch =
    [
        new(54, 0), new(112, 0), new(177, 0), new(253, 0),
        new(132, -45), new(163, -89), new(132, 45), new(163, 89),
        new(211, -49), new(243, -106), new(211, 49), new(243, 106)
    ];
    private static readonly Vector2[] Positions = new Vector2[StarProgress.MaxPaths * StarProgress.PathSize];
    private static readonly Vector2[] Headings = new Vector2[StarProgress.MaxPaths];
    private static int layoutPaths;

    private static void Layout()
    {
        if (layoutPaths == StarProgress.Paths) return;
        layoutPaths = StarProgress.Paths;
        for (int path = 0; path < layoutPaths; path++)
        {
            float angle = MathHelper.TwoPi * path / layoutPaths - MathHelper.PiOver2;
            if (layoutPaths == 4) angle -= MathHelper.PiOver4;
            Headings[path] = angle.ToRotationVector2() * (layoutPaths == 4 ? 312f : 299f);
            // Move the side headings above their crowns, clear of both the rings and English text.
            if (layoutPaths == 5 && path is 1 or 4) Headings[path] = new(path == 1 ? 265 : -265, -132);
            for (int i = 0; i < Branch.Length; i++)
                Positions[path * StarProgress.PathSize + i] = Branch[i].RotatedBy(angle);
        }
    }

    internal static int OpenIndex { get; private set; } = -1;
    private static float flareStart = -1000;
    private static float gaze;
    private static float opacity;
    private static Vector2 skyAnchor;
    private static Matrix chartMatrix;
    private static ulong cameraTick = ulong.MaxValue;
    private static bool ExitRequested => Main.playerInventory || Main.mapFullscreen || Main.keyState.IsKeyDown(Keys.Escape);
    internal static float CameraWeight => Ease(gaze);
    private static float Ease(float t) => t * t * (3f - 2f * t);
    private static readonly float[] flareRotations = new float[StarProgress.MaxPaths * StarProgress.PathSize];
    private const string Prefix = "Mods.ArknightsMod.AstesiaChart.";
    private static Texture2D Art(string name) => ModContent.Request<Texture2D>("ArknightsMod/Content/Astrology/Art/" + name).Value;
    private static string Text(string key, params object[] args) => Language.GetTextValue(Prefix + key, args);

    internal static void Open(int index) {
        if (Main.dedServ || Main.dayTime || !AstesiaRecords.NearAstesia(Main.LocalPlayer, index)) return;
        Main.CloseNPCChatOrSign();
        if (gaze < .01f) flareStart = Main.GlobalTimeWrappedHourly;
        OpenIndex = index;
        skyAnchor = Main.npc[index].Center;
        AstesiaRecords.Request(index, AstesiaRecords.Open);
        SoundEngine.PlaySound(SoundID.MenuOpen with { Volume = 0.72f, Pitch = -0.08f });
    }

    internal static void Close() { OpenIndex = -1; flareStart = -1000; }
    internal static void Accepted() {
        SoundEngine.PlaySound(SoundID.MenuTick with { Pitch = 0.14f, Volume = 0.78f });
        SpawnConstellationFlare();
    }

    internal static void ResetScene() {
        Close();
        gaze = opacity = 0f;
        cameraTick = ulong.MaxValue;
    }

    public override void OnWorldUnload() => ResetScene();
    public override void Unload() => ResetScene();

    // Add a vertical look offset to vanilla's follow camera; never seize player input
    // or write the player's direction, velocity, held item, zoom, or position.
    public override void ModifyScreenPosition() {
        if (Main.dedServ || (gaze <= 0f && OpenIndex < 0)) return;
        Player player = Main.LocalPlayer;
        if (OpenIndex >= 0 && (Main.dayTime || ExitRequested || !AstesiaRecords.NearAstesia(player, OpenIndex))) Close();
        if (player.dead || player.ghost || !player.active) { ResetScene(); return; }
        if (cameraTick != Main.GameUpdateCount) {
            cameraTick = Main.GameUpdateCount;
            gaze = MathHelper.Clamp(gaze + (OpenIndex >= 0 ? 1f / 54f : -1f / 44f), 0f, 1f);
        }
        float lift = MathHelper.Clamp(Main.screenHeight * .52f, 300f, 680f);
        Main.screenPosition.Y -= Math.Min(Math.Max(0f, Main.screenPosition.Y), lift * CameraWeight);
    }

    public override void UpdateUI(GameTime gameTime) {
        if (OpenIndex >= 0 && ExitRequested) Close();
    }

    public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers) {
        // Restore native HUD immediately when the chart closes, including an inventory open.
        if (OpenIndex >= 0 && gaze > .20f && !ExitRequested) {
            foreach (GameInterfaceLayer layer in layers) {
                if (layer.Name is "Vanilla: Map / Minimap" or "Vanilla: Hotbar")
                    layer.Active = false;
            }
        }
        int i = layers.FindIndex(layer => layer.Name == "Vanilla: Mouse Text");
        if (i >= 0) layers.Insert(i, new LegacyGameInterfaceLayer("Arknights: Astesia Chart", () => { Draw(Main.spriteBatch); return true; }, InterfaceScaleType.None));
    }

    private static void Draw(SpriteBatch spriteBatch) {
        if (Main.dedServ || gaze <= 0f || ExitRequested) return;
        Player player = Main.LocalPlayer;
        var observer = player.GetModPlayer<AstesiaObserver>();
        if (!observer.Synced) return;
        var progress = observer.Progress;
        opacity = Ease(MathHelper.Clamp((gaze - .17f) / .73f, 0f, 1f));
        if (opacity <= 0f) return;
        // A None layer keeps mouse and screen in the same pixel coordinate space.
        // Draw and hit-test through exactly the same single extra transform.
        Vector2 viewport = new(Main.screenWidth, Main.screenHeight);
        if (viewport.X <= 0f || viewport.Y <= 0f) return;
        Layout();
        float preferredScale = Math.Max(.25f, Main.UIScale) * MathHelper.Clamp(viewport.Y / 1080f, 1f, 2.5f);
        float fit = Math.Min(preferredScale, Math.Min(viewport.X / 1120f, viewport.Y / 714f));
        chartMatrix = Matrix.CreateScale(fit);
        Vector2 size = viewport / fit;
        float drift = MathHelper.Clamp((skyAnchor.X - player.Center.X) * .24f / fit, -24f, 24f);
        Vector2 sky = size * .5f + new Vector2(drift, -10f - (1f - CameraWeight) * 43f);
        Rectangle panel = Utils.CenteredRectangle(sky, new(1056f, 636f));
        Vector2 center = new(panel.X + 333f, panel.Y + 318f);
        Rectangle close = new(panel.Right - 118, panel.Bottom - 56, 100, 34);
        Vector2 mouse = new Vector2(Main.mouseX, Main.mouseY) / fit;
        bool interactive = OpenIndex >= 0 && opacity >= .60f;
        int hover = -1;
        if (interactive)
            for (int n = 0; n < StarProgress.Count; n++)
                if (Vector2.DistanceSquared(mouse, center + Positions[n]) <= NodeRadius * NodeRadius) { hover = n; break; }
        bool overClose = interactive && close.Contains(mouse.ToPoint());
        if (hover >= 0 || overClose || (interactive && Vector2.DistanceSquared(mouse, center) <= 625))
        {
            player.mouseInterface = true;
            Main.blockMouse = true;
            if (Main.mouseLeft && Main.mouseLeftRelease)
            {
                Main.mouseLeftRelease = false;
                if (overClose)
                {
                    Close();
                    SoundEngine.PlaySound(SoundID.MenuClose with { Volume = .65f });
                    return;
                }
                if (hover >= 0 && progress.CanBuy(hover)) AstesiaRecords.Request(OpenIndex, AstesiaRecords.Buy, (byte)hover);
                else if (hover >= 0) Denied();
            }
            else if (Main.mouseRight && Main.mouseRightRelease && hover >= 0)
            {
                Main.mouseRightRelease = false;
                if (progress.CanRefund(hover)) AstesiaRecords.Request(OpenIndex, AstesiaRecords.Refund, (byte)hover);
                else Denied();
            }
        }

        spriteBatch.End();
        spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp,
            DepthStencilState.None, RasterizerState.CullNone, null, chartMatrix);
        try
        {
            DrawNightVeil(spriteBatch, size);
            DrawChart(spriteBatch, panel, center, progress, hover);
            DrawInfo(spriteBatch, panel, progress, hover);
            DrawCenteredText(spriteBatch, Text("Close"), close.Center.ToVector2(), overClose ? Color.White : Pale, .78f);
        }
        finally
        {
            spriteBatch.End();
            spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp,
                DepthStencilState.None, RasterizerState.CullNone, null, Matrix.Identity);
        }
    }

    private static void Denied() => SoundEngine.PlaySound(SoundID.MenuClose with { Pitch = .34f, Volume = .35f });
}
