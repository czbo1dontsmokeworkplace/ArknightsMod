using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.GameInput;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using static ArknightsMod.Content.OperatorSupport.AdvancedOperatorDispatcher;
using static ArknightsMod.Content.OperatorSupport.OperatorTerminalPanel;

namespace ArknightsMod.Content.OperatorSupport;

internal static class AdvancedDeployment
{
    internal const int Height = 2 * Player.defaultHeight;
    internal const int Width = 2 * Player.defaultWidth;
    private const int Icon = 40, Step = Icon + 5;
    private static AdvancedOperatorDispatcher dragging;
    private static int index;
    private static Point press;

    internal static void Cancel() => dragging = null;

    private static bool Ready(Player player) =>
        !Main.gameMenu && !Main.gamePaused && !Main.playerInventory && !Main.mapFullscreen &&
        !Main.blockInput && !Main.drawingPlayerChat && Main.hasFocus && player.talkNPC < 0 &&
        player.active && !player.dead && !player.noItems && !player.CCed && Main.mouseItem.IsAir;

    // Use physical input in both the update and UI passes. Terraria temporarily changes
    // Main.mouseX/Y and screenWidth/Height when drawing different interface layers.
    private static Point Pointer => new((int)(PlayerInput.MouseX / Main.UIScale), (int)(PlayerInput.MouseY / Main.UIScale));
    private static Vector2 Project(Vector2 world) =>
        Vector2.Transform(world - Main.screenPosition, Main.GameViewMatrix.TransformationMatrix) / Main.UIScale;

    private static Rectangle Portrait(Player player, int count, int order)
    {
        Vector2 head = Project(player.gravDir < 0 ? player.Bottom : player.Top);
        int row = count * Step - (Step - Icon);
        var screen = Main.instance.GraphicsDevice.PresentationParameters;
        int x = Math.Clamp((int)head.X - row / 2, 4, Math.Max(4, (int)(screen.BackBufferWidth / Main.UIScale) - row - 4));
        int y = Math.Max(4, (int)head.Y - Icon - 14);
        return new Rectangle(x + order * Step, y, Icon, Icon);
    }

    internal static void HandleInput(Player player, AdvancedOperatorDispatcher terminal, TriggersSet keys)
    {
        if (Main.dedServ || player.whoAmI != Main.myPlayer) return;
        if (dragging != terminal) Cancel();
        if (OperatorTerminalPanel.TryHotkey(player) || !Ready(player))
        {
            Cancel();
            return;
        }
        if (PlayerInput.Triggers.JustPressed.MouseRight && (dragging != null || !player.mouseInterface))
        {
            if (dragging != null) Cancel();
            else OpenForDeployment(terminal);
            player.controlUseTile = false;
            Main.mouseRightRelease = false;
            return;
        }
        if (!OperatorWeaponRuntime.Available) return;
        var mouse = Pointer;
        if (dragging == null)
        {
            if (!PlayerInput.Triggers.JustPressed.MouseLeft || player.mouseInterface || OperatorSkillPanel.OwnsPointer()) return;
            int order = 0;
            for (int i = 0; i < Roster.Length; i++)
            {
                if (!terminal.Enabled(i) || !Portrait(player, terminal.Count, order++).Contains(mouse)) continue;
                dragging = terminal;
                index = i;
                press = mouse;
                break;
            }
        }
        if (dragging == null) return;
        player.controlUseItem = false;
        if (keys.MouseLeft)
        {
            Main.mouseLeftRelease = false;
            return;
        }
        Cancel();
        if (!terminal.Enabled(index) || !PlayerInput.Triggers.JustReleased.MouseLeft ||
            (mouse - press).ToVector2().LengthSquared() < 36 || OverPortrait(player, terminal, mouse) ||
            player.mouseInterface || OperatorSkillPanel.OwnsPointer()) return;
        if (!TryLanding(out var feet) || !Deploy(player, terminal, index, feet))
            SoundEngine.PlaySound(SoundID.MenuClose);
    }

    private static bool OverPortrait(Player player, AdvancedOperatorDispatcher terminal, Point mouse)
    {
        for (int i = 0; i < terminal.Count; i++)
            if (Portrait(player, terminal.Count, i).Contains(mouse)) return true;
        return false;
    }

    private static bool TryLanding(out Vector2 feet)
    {
        var screen = Main.instance.GraphicsDevice.PresentationParameters;
        var cursor = new Vector2(PlayerInput.MouseX, PlayerInput.MouseY);
        var inverse = Matrix.Invert(Main.GameViewMatrix.TransformationMatrix);
        var world = Vector2.Transform(cursor, inverse) + Main.screenPosition;
        float low = Vector2.Transform(new Vector2(cursor.X, Main.LocalPlayer.gravDir < 0 ? 0 : screen.BackBufferHeight), inverse).Y
            + Main.screenPosition.Y;
        return FindGround(world, low, out feet);
    }

    internal static bool FindGround(Vector2 world, float bottom, out Vector2 feet)
    {
        feet = default;
        int x = (int)MathF.Floor(world.X / 16f);
        int start = (int)MathF.Floor(world.Y / 16f);
        if (!WorldGen.InWorld(x, start, 7)) return false;
        int end = Math.Min(Main.maxTilesY - 8, (int)(bottom / 16f));
        for (int y = start; y <= end; y++)
        {
            Tile tile = Main.tile[x, y];
            if (!tile.HasUnactuatedTile) continue;
            int kind = tile.TileType;
            if (!(Main.tileSolidTop[kind] ? tile.TileFrameY == 0 || TileID.Sets.Platforms[kind] : Main.tileSolid[kind])) continue;
            // Never tunnel through an obstructed floor to a cave underneath.
            var top = new Vector2(MathF.Round(world.X) - Width / 2, y * 16 - Height);
            if (!OperatorTerrain.TrySupport(top, Width, Height, 1, 17f, out var standing)) return false;
            feet = standing + new Vector2(Width / 2, Height);
            return feet.Y <= bottom + 1;
        }
        return false;
    }

    private static bool Deploy(Player player, AdvancedOperatorDispatcher terminal, int slot, Vector2 feet)
    {
        int id = Roster[slot];
        if (!terminal.Enabled(slot) || RhodesIslandShip.AboardLandship && RhodesHomeCrew.IsPresent(id)) return false;
        Projectile prior = null;
        int count = 0;
        foreach (Projectile p in Main.ActiveProjectiles)
        {
            if (p.owner != player.whoAmI || p.ModProjectile is not FieldOperator { Terminal: not null } op) continue;
            if (op.OperatorId == id) prior = p;
            count++;
        }
        if (prior == null && count >= MaxActive) return false;
        int n = Projectile.NewProjectile(player.GetSource_ItemUse(terminal.Item), feet - Vector2.UnitY * (Height / 2),
            Vector2.Zero, ModContent.ProjectileType<FieldOperator>(), Data(id).Attack, 0f,
            player.whoAmI, id, slot, -FieldOperator.ArrivalTicks);
        if ((uint)n >= Main.maxProjectiles || Main.projectile[n].ModProjectile is not FieldOperator actor) return false;
        actor.Deploy(terminal, feet, player.direction);
        if (prior != actor.Projectile) prior?.Kill();
        return true;
    }

    internal static bool Draw()
    {
        Player player = Main.LocalPlayer;
        if (player.HeldItem.ModItem is not AdvancedOperatorDispatcher terminal || !Ready(player))
        {
            Cancel();
            return true;
        }
        if (!OperatorWeaponRuntime.Available) return true;
        Point mouse = Pointer;
        int deployed = 0;
        foreach (Projectile p in Main.ActiveProjectiles)
            if (p.owner == player.whoAmI && p.ModProjectile is FieldOperator { Terminal: not null })
                deployed |= 1 << (int)p.ai[1];

        int order = 0;
        for (int i = 0; i < Roster.Length; i++)
        {
            if (!terminal.Enabled(i)) continue;
            var box = Portrait(player, terminal.Count, order++);
            bool hover = box.Contains(mouse) && dragging == null;
            bool active = (deployed & (1 << i)) != 0;
            var edge = hover ? Color.White : active ? new Color(91, 234, 177) : new Color(114, 177, 216);
            DrawFace(Roster[i], box, edge, dragging == terminal && index == i ? .45f : 1f);
            if (active) Fill(new(box.Center.X - 9, box.Bottom, 18, 3), edge);
            if (hover && OperatorCatalog.TryGet(Roster[i], out var profile))
                Main.instance.MouseText(Language.GetTextValue(profile.NameKey) + "  ·  " + Text("SentryAttack", Data(profile.Id).Attack)
                    + "\n" + Text(active ? "Redeploy" : "DragDeploy"));
        }
        if (dragging != terminal) return true;
        bool ground = TryLanding(out Vector2 feet);
        bool valid = ground && !OverPortrait(player, terminal, mouse);
        Color color = valid ? new Color(90, 242, 182) : new Color(251, 107, 100);
        if (valid)
        {
            Vector2 a = Project(feet - new Vector2(Width / 2, Height)), b = Project(feet + new Vector2(Width / 2, 0));
            int w = (int)(b.X - a.X);
            Fill(new((int)a.X, (int)Math.Min(a.Y, b.Y), w, (int)Math.Abs(b.Y - a.Y)), color * .22f);
            Fill(new((int)a.X - 3, (int)b.Y - 2, w + 6, 3), color);
        }
        DrawFace(Roster[index], new Rectangle(mouse.X + 12, mouse.Y - Icon - 6, Icon, Icon), color, .92f);
        return true;
    }

    private static void Fill(Rectangle box, Color color) => Main.spriteBatch.Draw(TextureAssets.MagicPixel.Value, box, color);

    private static void DrawFace(int id, Rectangle box, Color edge, float opacity)
    {
        Fill(box, edge * opacity);
        box.Inflate(-2, -2);
        Fill(box, new Color(17, 32, 47) * opacity);
        var art = ModContent.Request<Texture2D>(Art + ArtName(id) + "Card", AssetRequestMode.ImmediateLoad).Value;
        Main.spriteBatch.Draw(art, box, Data(id).Portrait, Color.White * opacity);
    }
}
