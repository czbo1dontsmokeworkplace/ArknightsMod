using System.Collections.Generic;
using System.Linq;
using ArknightsMod.Content.Items.Material;
using Terraria;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace ArknightsMod.Content.OperatorSupport;

public sealed partial class RhodesMaterialWarehouse : ModPlayer
{
    private readonly List<Item> items = new();
    // Permanent discovery uses content names; numeric IDs can change on reload.
    private readonly HashSet<string> collected = new();
    internal bool Discovered(Item sample) => collected.Contains(sample.ModItem.FullName);

    internal bool AutoDeposit { get; set; } = true;
    internal IEnumerable<Item> Items => items.Where(Accepts);
    private bool recipeDirty;
    private bool hadAccess;

    internal static bool Accepts(Item item)
    {
        if (item.IsAir || item.ModItem is not ModItem modItem || modItem.Mod.Name != "ArknightsMod") return false;
        string ns = modItem.GetType().Namespace ?? "";
        return modItem is ArknightsMaterial || ns == "ArknightsMod.Content.Items.Material" ||
            ns.StartsWith("ArknightsMod.Content.Items.Material.", System.StringComparison.Ordinal);
    }

    public override void PostUpdate()
    {
        if (Player.whoAmI != Main.myPlayer || Main.dedServ) return;
        bool access = HasTerminal(Player);
        if (access != hadAccess)
        {
            hadAccess = access;
            recipeDirty = true;
            RhodesMagicStorageBridge.StockChanged();
        }
        if (!recipeDirty) return;
        recipeDirty = false;
        Recipe.FindRecipes();
    }

    internal static bool HasTerminal(Player player)
    {
        if (player.GetModPlayer<OperatorTerminalPlayer>().Equipped != null)
            return true;
        for (int i = 0; i < 50; i++)
            if (player.inventory[i]?.ModItem is OperatorDispatcher)
                return true;
        return false;
    }

    internal bool Deposit(Item source)
    {
        if (!Accepts(source) || source.favorited) return false;
        collected.Add(source.ModItem.FullName);
        items.RemoveAll(item => item.IsAir);
        var remaining = source.Clone();
        remaining.favorited = false;
        foreach (Item item in items)
        {
            if (remaining.IsAir) break;
            if (item.type == remaining.type) ItemLoader.TryStackItems(item, remaining, out _);
        }
        if (!remaining.IsAir) items.Add(remaining);
        recipeDirty = true;
        RhodesMagicStorageBridge.StockChanged();
        return true;
    }

    internal bool Withdraw(Item stored, bool one)
    {
        if (stored.IsAir || !items.Contains(stored)) return false;
        var offered = stored.Clone();
        offered.noGrabDelay = 0;
        if (one) offered.stack = 1;
        int count = offered.stack;
        Item left = Player.GetItem(Player.whoAmI, offered, GetItemSettings.InventoryUIToInventorySettings);
        int moved = count - (left.IsAir ? 0 : left.stack);
        if (moved <= 0) return false;
        stored.stack -= moved;
        if (stored.stack <= 0) stored.TurnToAir();
        RhodesMagicStorageBridge.StockChanged();
        return true;
    }

    // Terraria consumes the actual references. Never return a copied stock list.
    public override IEnumerable<Item> AddMaterialsForCrafting(out ItemConsumedCallback itemConsumedCallback)
    {
        itemConsumedCallback = (_, _) => RhodesMagicStorageBridge.StockChanged();
        return HasTerminal(Player) ? Items : System.Array.Empty<Item>();
    }

    public override void SaveData(TagCompound tag)
    {
        if (collected.Count > 0) tag["rhodesCollection"] = collected.ToList();
        if (!AutoDeposit) tag["rhodesAutoDepositOff"] = true;
        var saved = items.Where(item => !item.IsAir).Select(ItemIO.Save).ToList();
        if (saved.Count > 0) tag["rhodesWarehouse"] = saved;
    }

    public override void LoadData(TagCompound tag)
    {
        AutoDeposit = !tag.GetBool("rhodesAutoDepositOff");
        collected.Clear();
        collected.UnionWith(tag.GetList<string>("rhodesCollection"));
        items.Clear();
        foreach (TagCompound entry in tag.GetList<TagCompound>("rhodesWarehouse"))
        {
            var item = ItemIO.Load(entry);
            if (!item.IsAir) items.Add(item);
            if (Accepts(item)) collected.Add(item.ModItem.FullName);
        }
    }
}

public sealed class RhodesMaterialPickup : GlobalItem
{
    // Only explicitly exported drops bypass auto-deposit. Regular pickups
    // of the same type still go into the warehouse, even during an export.
    public override bool InstancePerEntity => true;
    internal bool Exported;
    public override void UpdateInventory(Item item, Player player) => Exported = false;
    public override void NetSend(Item item, System.IO.BinaryWriter writer) => writer.Write(Exported);
    public override void NetReceive(Item item, System.IO.BinaryReader reader) => Exported = reader.ReadBoolean();
    public override bool CanStackInWorld(Item destination, Item source) =>
        Exported == source.GetGlobalItem<RhodesMaterialPickup>().Exported;

    private bool Route(Item item, Player player) => !Exported && player.whoAmI == Main.myPlayer &&
        RhodesMaterialWarehouse.Accepts(item) && RhodesMaterialWarehouse.HasTerminal(player) &&
        player.GetModPlayer<RhodesMaterialWarehouse>().AutoDeposit;

    public override bool AppliesToEntity(Item entity, bool lateInstantiation) =>
        lateInstantiation && RhodesMaterialWarehouse.Accepts(entity);

    public override bool ItemSpace(Item item, Player player) => Route(item, player);

    public override bool OnPickup(Item item, Player player)
    {
        if (!Route(item, player) || !player.GetModPlayer<RhodesMaterialWarehouse>().Deposit(item)) return true;
        return false;
    }
}
