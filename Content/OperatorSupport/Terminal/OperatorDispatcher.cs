using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.GameContent;
using Terraria.GameInput;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace ArknightsMod.Content.OperatorSupport;

/// <summary>Stores the exact operator weapon items, including their prefixes and mod data.</summary>
[LegacyName("AdvancedOperatorDispatcher")]
public class OperatorDispatcher : ModItem
{
    internal const int SlotCount = 7;
    private Item[] slots = new Item[SlotCount];
    public override string Texture => $"Terraria/Images/Item_{ItemID.CellPhone}";
    internal virtual TerminalPage? DedicatedPage => null;
    internal bool Supports(TerminalPage page) => DedicatedPage == null || DedicatedPage == page;

    /// <summary>Returns whether the player instance is controlled by a deployed operator.</summary>
    public static bool IsDeployedOperator(Player player) => OperatorWeaponRuntime.IsSurrogate(player);

    public override void SetDefaults()
    {
        Item.width = 26;
        Item.height = 28;
        Item.maxStack = 1;
        Item.accessory = Supports(TerminalPage.Squad);
        Item.rare = ItemRarityID.Orange;
        Item.value = Item.sellPrice(gold: 25);
        Item.ResearchUnlockCount = 0;
    }

    public override ModItem Clone(Item newEntity)
    {
        var copy = (OperatorDispatcher)base.Clone(newEntity);
        copy.slots = new Item[SlotCount];
        for (int i = 0; i < SlotCount; i++)
            if (Stored(i) is Item weapon)
                copy.slots[i] = weapon.Clone();
        return copy;
    }

    internal static int Capacity
    {
        get
        {
            // Recruitment keeps four content bands; terminal capacity also distinguishes
            // Golem within the Plantera band. ContractPocket inherits vanilla boss flags.
            int stage = OperatorCatalog.DeploymentStage;
            if (stage >= 3) return SlotCount;
            if (NPC.downedGolemBoss) return 6;
            return 3 + stage;
        }
    }
    internal static bool TryProfile(Item item, out OperatorProfile profile) =>
        OperatorCatalog.TryFromWeapon(item is { IsAir: false, stack: 1 } ? item.type : 0, out profile);

    internal Item Stored(int i) => slots[i] is { IsAir: false } found ? found : null;

    internal bool Duplicates(Item incoming, int except)
    {
        if (!TryProfile(incoming, out var profile)) return false;
        var identity = OperatorCatalog.Identity(profile.Id);
        for (int i = 0; i < SlotCount; i++)
            if (i != except && TryProfile(Stored(i), out var other) && identity == OperatorCatalog.Identity(other.Id))
                return true;
        return false;
    }

    internal void Put(int i, Item item) => slots[i] = item is { IsAir: false } ? item : null;
    internal bool HasStored
    {
        get
        {
            for (int i = 0; i < SlotCount; i++)
                if (Stored(i) != null) return true;
            return false;
        }
    }

    internal virtual void ReadDesired(List<int> result)
    {
        result.Clear();
        if (!Supports(TerminalPage.Squad)) return;
        int capacity = Capacity;
        for (int i = 0; i < capacity; i++)
        {
            if (!TryProfile(Stored(i), out var profile) || !OperatorCatalog.IsStageUnlocked(profile)) continue;
            var identity = OperatorCatalog.Identity(profile.Id);
            bool duplicate = false;
            foreach (int active in result)
                if (identity == OperatorCatalog.Identity(active)) { duplicate = true; break; }
            if (!duplicate) result.Add(profile.Id);
        }
    }

    public override bool CanAccessoryBeEquippedWith(Item equippedItem, Item incomingItem, Player player) =>
        equippedItem.ModItem is not OperatorDispatcher || incomingItem.ModItem is not OperatorDispatcher;

    public override bool CanRightClick() => true;
    public override bool ConsumeItem(Player player) => false;
    public override void RightClick(Player player)
    {
        if (!Main.dedServ && player.whoAmI == Main.myPlayer)
            OperatorTerminalPanel.Open(this);
    }

    public override void UpdateAccessory(Player player, bool hideVisual)
    {
        if (Supports(TerminalPage.Squad))
            player.GetModPlayer<OperatorTerminalPlayer>().Activate(this);
    }

    public override void SaveData(TagCompound tag)
    {
        var archive = new List<TagCompound>(SlotCount);
        for (int i = 0; i < SlotCount; i++)
            if (Stored(i) is Item stored)
                archive.Add(new TagCompound { ["slot"] = i, ["weapon"] = ItemIO.Save(stored) });
        if (archive.Count != 0) tag["operatorWeapons"] = archive;
    }

    public override void LoadData(TagCompound tag)
    {
        slots = new Item[SlotCount];
        RestoreSlots(tag.GetList<TagCompound>("operatorWeapons"), "weapon");
        RestoreSlots(tag.GetList<TagCompound>("operatorArchives"), "dossier");
    }

    private void RestoreSlots(IList<TagCompound> entries, string itemKey)
    {
        foreach (TagCompound entry in entries)
        {
            int i = entry.GetInt("slot");
            if ((uint)i >= SlotCount || slots[i] != null || !entry.ContainsKey(itemKey)) continue;
            TagCompound serialized = entry.GetCompound(itemKey);
            Item loaded = OperatorArchiveMigration.TryRestore(serialized, out Item migrated)
                ? migrated : ItemIO.Load(serialized);
            // Foreign and unknown items remain recoverable on ejection; only known signatures can deploy.
            if (!loaded.IsAir && loaded.ModItem is not OperatorDispatcher) Put(i, loaded);
        }
    }

    public override void NetSend(BinaryWriter writer)
    {
        // Preserve the existing one-byte occupied format. Older saves used only six
        // archive positions; the next unused bit represents the seventh position.
        byte occupied = 0;
        for (int i = 0; i < SlotCount; i++)
            if (Stored(i) != null) occupied |= (byte)(1 << i);
        writer.Write(occupied);
        for (int i = 0; i < SlotCount; i++)
            if ((occupied & (1 << i)) != 0)
                ItemIO.Send(Stored(i), writer, writeStack: true, writeFavorite: true);
    }

    public override void NetReceive(BinaryReader reader)
    {
        slots = new Item[SlotCount];
        byte occupied = reader.ReadByte();
        for (int i = 0; i < SlotCount; i++)
            if ((occupied & (1 << i)) != 0)
            {
                Item received = ItemIO.Receive(reader, readStack: true, readFavorite: true);
                if (OperatorArchiveMigration.TryRestore(received, out Item migrated))
                    received = migrated;
                if (!received.IsAir && received.ModItem is not OperatorDispatcher) Put(i, received);
            }
    }

    private const string RosterTooltipLine = "OperatorRosterSlots";
    private const string RosterTooltipPad = "OperatorRosterSlotsPad";
    private const int TooltipSlotSize = 29;
    private const int TooltipSlotGap = 4;

    private int PreviewSlotCount
    {
        get
        {
            if (this is AdvancedOperatorDispatcher) return AdvancedOperatorDispatcher.MaxActive;
            int capacity = Capacity;
            // A stored weapon can travel to a lower-progression world. Keep it visible in its slot.
            for (int i = SlotCount - 1; i >= capacity; i--)
                if (Stored(i) != null) return i + 1;
            return capacity;
        }
    }

    public override void ModifyTooltips(List<TooltipLine> tooltips)
    {
        if (!Supports(TerminalPage.Squad)) return;
        tooltips.RemoveAll(line => line.Mod == "Terraria" && line.Name == "Equipable");
        if (Main.netMode != NetmodeID.SinglePlayer)
            tooltips.Add(new TooltipLine(Mod, "OperatorSoloCombat", OperatorTerminalPanel.Text("SoloCombat"))
                { OverrideColor = new Color(238, 192, 115) });
        if (Main.dedServ) return;

        // Terraria measures the background with ChatManager, but advances lines with
        // the font. Whitespace-only placeholders can have zero measured height.
        // Use real glyphs for both measurements and suppress their drawing below.
        const char placeholder = 'M';
        float glyphWidth = Math.Max(1f, FontAssets.MouseText.Value.MeasureString("M").X);
        int width = PreviewSlotCount * (TooltipSlotSize + TooltipSlotGap) - TooltipSlotGap + 4;
        tooltips.Add(new TooltipLine(Mod, RosterTooltipLine,
            new string(placeholder, Math.Max(1, (int)Math.Ceiling(width / glyphWidth))))
            { OverrideColor = Color.Transparent });
        tooltips.Add(new TooltipLine(Mod, RosterTooltipPad, placeholder.ToString())
            { OverrideColor = Color.Transparent });
    }

    public override bool PreDrawTooltipLine(DrawableTooltipLine line, ref int yOffset)
    {
        if (line.Mod != Mod.Name) return true;
        if (line.Name == RosterTooltipPad) return false;
        if (line.Name != RosterTooltipLine) return true;

        float scale = line.BaseScale.X;
        int size = Math.Max(6, (int)MathF.Round(TooltipSlotSize * scale));
        int gap = Math.Max(1, (int)MathF.Round(TooltipSlotGap * scale));
        int padding = Math.Max(2, (int)MathF.Round(3 * scale));
        int capacity = Capacity;
        var slotTexture = TextureAssets.InventoryBack.Value;
        int cardIndex = 0;
        for (int i = 0; i < PreviewSlotCount; i++)
        {
            var slot = new Rectangle(line.X + i * (size + gap), line.Y + padding, size, size);
            if (this is AdvancedOperatorDispatcher advanced)
            {
                Main.spriteBatch.Draw(slotTexture, slot, new Color(73, 99, 123));
                while (cardIndex < AdvancedOperatorDispatcher.Roster.Length && !advanced.Enabled(cardIndex)) cardIndex++;
                if (cardIndex < AdvancedOperatorDispatcher.Roster.Length)
                    AdvancedOperatorDispatcher.Card(AdvancedOperatorDispatcher.Roster[cardIndex++], slot, Color.White);
                continue;
            }
            bool occupied = TryProfile(Stored(i), out var profile);
            bool usable = i < capacity && (!occupied || OperatorCatalog.IsStageUnlocked(profile));
            Color frame = !usable ? new Color(117, 128, 158) :
                occupied ? new Color(145, 213, 239) : new Color(193, 205, 229);
            Main.spriteBatch.Draw(slotTexture, slot, frame);
            if (occupied)
            {
                var icon = slot;
                icon.Inflate(-padding, -padding);
                OperatorCatalog.DrawPortrait(Main.spriteBatch, profile.Id, icon, usable ? Color.White : Color.White * .65f);
            }
        }
        return false;
    }

    public override void AddRecipes()
    {
        CreateRecipe().AddIngredient<SquadTerminal>().AddIngredient<MaterialTerminal>()
            .AddIngredient<LandshipTerminal>().AddIngredient<ContractTerminal>()
            .AddTile(TileID.Anvils)
            .AddOnCraftCallback((_, result, consumed, _) =>
            {
                // The consumed item is the actual crafting input, including slots locked in this world.
                foreach (Item ingredient in consumed)
                    if (ingredient.ModItem is SquadTerminal squad && result.ModItem is OperatorDispatcher terminal)
                        for (int i = 0; i < SlotCount; i++)
                            terminal.Put(i, squad.Stored(i)?.Clone());
            })
            .DisableDecraft().Register();
    }
}

public sealed class OperatorTerminalPlayer : ModPlayer
{
    private readonly List<int> active = new(OperatorDispatcher.SlotCount);
    private ulong firstRecallClick;
    private bool recallClickArmed, freshRecallClick;
    internal OperatorDispatcher Equipped { get; private set; }
    internal void Activate(OperatorDispatcher dispatcher) => Equipped ??= dispatcher;
    public override void ResetEffects() => Equipped = null;

    public override void ProcessTriggers(TriggersSet triggersSet)
    {
        if (OperatorWeaponRuntime.IsSurrogate(Player)) return;
        if (Player.HeldItem.ModItem is AdvancedOperatorDispatcher advanced)
        {
            recallClickArmed = freshRecallClick = false;
            AdvancedDeployment.HandleInput(Player, advanced, triggersSet);
            return;
        }
        AdvancedDeployment.Cancel();
        if (OperatorTerminalPanel.TryHotkey(Player)) return;
        // Read the native press edge. Do not alter mouse release, alt-use, or the
        // underlying controls just to detect the double click.
        bool worldInput = !Main.dedServ && !Main.gameMenu && !Main.playerInventory && !Main.mapFullscreen &&
            !Main.blockInput && !Main.drawingPlayerChat && Player.talkNPC < 0 && !Player.dead &&
            !Player.mouseInterface && Player.whoAmI == Main.myPlayer;
        freshRecallClick = worldInput && PlayerInput.Triggers.JustPressed.MouseRight;
        if (!worldInput) recallClickArmed = false;
        if (!worldInput || !PlayerInput.Triggers.JustPressed.MouseLeft ||
            Player.HeldItem.ModItem is not OperatorDispatcher dispatcher)
            return;

        if (OperatorTerminalPanel.OpenSquad(dispatcher))
            Main.mouseLeftRelease = false;
    }

    public override void PostUpdateEquips()
    {
        if (Main.netMode == NetmodeID.MultiplayerClient) return;
        if (!Player.dead && Equipped is OperatorDispatcher dispatcher) dispatcher.ReadDesired(active);
        else active.Clear();
        OperatorSquad.SetDesired(Player, active);
        // Do this after UpdateAccessory has confirmed this tick's actual equipment.
        if (!OperatorWeaponRuntime.Available || Equipped == null || Player.dead)
            recallClickArmed = freshRecallClick = false;
        if (freshRecallClick)
        {
            freshRecallClick = false;
            ulong now = Main.GameUpdateCount;
            if (recallClickArmed && now > firstRecallClick && now - firstRecallClick <= 30)
            {
                recallClickArmed = false; // One recall per pair, even on a triple click.
                foreach (Projectile projectile in Main.ActiveProjectiles)
                    if (projectile.owner == Player.whoAmI && projectile.ModProjectile is FieldOperator actor)
                        actor.RecallToOwner(Player);
            }
            else
            {
                firstRecallClick = now;
                recallClickArmed = true;
            }
        }
    }
    public override void UpdateDead()
    {
        Equipped = null;
        recallClickArmed = freshRecallClick = false;
        if (Main.netMode != NetmodeID.MultiplayerClient && active.Count != 0)
        {
            active.Clear();
            OperatorSquad.SetDesired(Player, active);
        }
    }
    public override bool CanSellItem(NPC vendor, Item[] shopInventory, Item item) =>
        item.ModItem is not OperatorDispatcher dispatcher || !dispatcher.HasStored;
}


