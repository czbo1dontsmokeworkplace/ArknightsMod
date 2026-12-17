using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.GameInput;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.UI;

namespace ArknightsMod.Content.NPCs.Friendly;

/// <summary>A separate forge pane; selections never move or consume the held weapon.</summary>
internal sealed partial class NianForgePanel : ModSystem
{
    private static int smithIndex = -1;
    private static Item selectedItem;
    private static ForgeKind? pending;
    private static float struckAt = -2f;
    private static ForgeKind struck;
    private static readonly Color Flame = new(255, 76, 48);
    private static readonly Color Gold = new(255, 207, 137);
    private static readonly Color Ivory = new(255, 237, 221);
    private static readonly Color Muted = new(185, 142, 145);

    internal static void Applied(Item item, ForgeKind kind)
    {
        if (!ReferenceEquals(item, selectedItem)) return;
        pending = null;
        struck = kind;
        struckAt = Main.GlobalTimeWrappedHourly;
    }

    internal static void Open(NPC smith)
    {
        Player player = Main.LocalPlayer;
        if (Main.dedServ || player.talkNPC != smith.whoAmI
            || !smith.active || !NPC.downedPlantBoss)
            return;

        smithIndex = smith.whoAmI;
        selectedItem = player.HeldItem;
        pending = null;
        struck = ForgeKind.None;
        Main.CloseNPCChatOrSign();
        Main.playerInventory = false;
        Main.mouseLeftRelease = false;
        SoundEngine.PlaySound(SoundID.MenuOpen);
    }

    private static void Close()
    {
        smithIndex = -1;
        selectedItem = null;
        pending = null;
    }

    public override void OnWorldUnload()
    {
        NianForge.CancelPending();
        Close();
    }
    public override void Unload() => Close();

    public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers)
    {
        if (smithIndex < 0)
            return;
        int id = layers.FindIndex(layer => layer.Name == "Vanilla: Mouse Text");
        if (id >= 0)
            layers.Insert(id, new LegacyGameInterfaceLayer("Arknights: Nian smithing", Draw, InterfaceScaleType.UI));
    }

    private static NPC FindActiveSmith(Player player)
    {
        if ((uint)smithIndex >= Main.maxNPCs || Main.playerInventory || Main.mapFullscreen || player.talkNPC != -1 ||
            !player.active || player.dead || !NPC.downedPlantBoss)
            return null;

        NPC smith = Main.npc[smithIndex];
        return smith.active && smith.ModNPC is NianForge &&
            Vector2.DistanceSquared(smith.Center, player.Center) <= 192f * 192f ? smith : null;
    }

    public override void UpdateUI(GameTime gameTime)
    {
        if (smithIndex < 0) return;
        if (FindActiveSmith(Main.LocalPlayer) == null) Close();
        else if (OwnsPointer()) Main.LocalPlayer.mouseInterface = true;
    }

    private static Point Pointer => new((int)(PlayerInput.MouseX / Main.UIScale), (int)(PlayerInput.MouseY / Main.UIScale));

    internal static bool OwnsPointer()
    {
        if (NianForge.Waiting) return true;
        if (smithIndex < 0) return false;
        var buffer = Main.instance.GraphicsDevice.PresentationParameters;
        var view = new View((int)(buffer.BackBufferWidth / Main.UIScale), (int)(buffer.BackBufferHeight / Main.UIScale));
        return view.Box(0, 0, 660, 446).Contains(Pointer);
    }

    private static bool Draw()
    {
        Player player = Main.LocalPlayer;
        NPC smith = FindActiveSmith(player);
        if (smith == null)
        {
            Close();
            return true;
        }

        Item held = player.HeldItem;
        if (!ReferenceEquals(selectedItem, held))
        {
            selectedItem = held;
            pending = null;
            struck = ForgeKind.None;
        }
        View v = new(Main.screenWidth, Main.screenHeight);
        Point mouse = Pointer;
        bool inside = v.Box(0, 0, 660, 446).Contains(mouse);
        if (inside) player.mouseInterface = true;
        bool click = inside && !NianForge.Waiting && !PlayerInput.IgnoreMouseInterface &&
            Main.mouseLeft && Main.mouseLeftRelease;
        if (click) Main.mouseLeftRelease = false;
        v.Frame();
        if (v.Button(604, 15, 36, 32, "×", true, mouse, click))
        {
            Close();
            SoundEngine.PlaySound(SoundID.MenuClose);
            return true;
        }

        bool eligible = held.TryGetGlobalItem(out ForgeImprint current) && NianForge.Eligible(held);
        ForgeKind installed = current?.Mode ?? ForgeKind.None;
        if (pending is ForgeKind queued && (!eligible || installed == queued || !NianForge.Supports(held, queued)))
            pending = null;
        ForgeKind hovered = ForgeKind.None;
        for (int i = 0; i < (int)ForgeKind.SmallWonders; i++)
        {
            var kind = (ForgeKind)(i + 1);
            bool available = eligible && NianForge.Supports(held, kind);
            int x = 236 + i % 3 * 136, y = 78 + i / 3 * 66;
            if (v.Box(x, y, 130, 60).Contains(mouse)) hovered = kind;
            if (v.Tile(x, y, kind, installed == kind, pending == kind, available, mouse, click))
            {
                pending = kind;
                SoundEngine.PlaySound(SoundID.MenuTick);
            }
        }

        ForgeKind preview = pending ?? installed;
        v.Weapon(held, preview);
        if (held.IsAir)
            v.Label(NianForge.Say("EmptySlot"), 24, 226, 194, .9f, Muted, true);
        else
        {
            v.Label(held.Name, 24, 215, 194, .9f, Ivory, true);
            v.Label(installed == ForgeKind.None ? NianForge.Say("Unmarked") :
                NianForge.Say("Installed") + " · " + NianForge.Say(installed + "Name"), 24, 240, 194, .8f, Gold, true);
        }

        ForgeKind detail = hovered != ForgeKind.None ? hovered : preview;
        if (!eligible)
            v.Wrap(held.IsAir ? NianForge.Say("Empty") : NianForge.Say("Unsupported", held.Name), 36, 306, 584, Muted);
        else if (detail == ForgeKind.None)
            v.Wrap(NianForge.Say("Guide"), 36, 306, 584, Ivory);
        else
        {
            bool compatible = NianForge.Supports(held, detail);
            v.Label(NianForge.Say(detail + "Name"), 36, 289, 150, .91f, Gold);
            v.Label(NianForge.Say(detail + "Rule"), 192, 291, 425, .75f, compatible ? Muted : Flame);
            v.Wrap(NianForge.Say(detail + "Effect"), 36, 316, 584, Ivory);
        }

        bool free = eligible && !NianForge.Waiting;
        v.Label(NianForge.Waiting ? NianForge.Say("Waiting") : pending is ForgeKind next
            ? NianForge.Say("Selected", NianForge.Say(next + "Name")) : NianForge.Say("Retain"),
            22, 395, 249, .76f, Muted);
        if (v.Button(284, 383, 166, 42, NianForge.Say("Remove"), free && installed != ForgeKind.None, mouse, click))
            NianForge.Submit(player, smith, ForgeKind.None);
        if (v.Button(460, 383, 178, 42, NianForge.Say("Confirm"), free && pending.HasValue, mouse, click, true))
            NianForge.Submit(player, smith, pending.Value);
        return true;
    }
}
