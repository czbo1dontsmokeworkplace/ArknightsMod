using System;
using ArknightsMod.Content.Items.Weapons.Vanguard.Bagpipe;
using MonoMod.Cil;
using Terraria;
using Terraria.ModLoader;

namespace ArknightsMod.Content.OperatorSupport;

/// <summary>Use the native mount slot normally, without turning a spear attack into a mount action.</summary>
public sealed class BagpipeWeaponMount : ModSystem
{
    internal static bool HeldGateReady { get; private set; }
    internal static bool InventoryGateReady { get; private set; }

    public override void Load()
    {
        IL_Player.ItemCheck_Inner += FilterHeldUse;
        IL_Player.QuickMount_GetItemToUse += FilterInventoryFallback;
    }

    public override void Unload()
    {
        IL_Player.ItemCheck_Inner -= FilterHeldUse;
        IL_Player.QuickMount_GetItemToUse -= FilterInventoryFallback;
        HeldGateReady = InventoryGateReady = false;
    }

    private void FilterHeldUse(ILContext il)
    {
        var cursor = new ILCursor(il);
        if (!cursor.TryGotoNext(MoveType.Before,
            i => i.MatchLdfld<Item>(nameof(Item.mountType)), i => i.MatchLdcI4(-1)))
        {
            Mod.Logger.Error("Bagpipe: could not locate Terraria's hand-use mount trigger.");
            return;
        }
        cursor.Remove();
        cursor.EmitDelegate<Func<Item, int>>(MountTypeOutsideSlot);
        HeldGateReady = true;
    }

    private void FilterInventoryFallback(ILContext il)
    {
        var cursor = new ILCursor(il);
        // Touch the inventory scan only: miscEquips[3] must still use the real mount type.
        if (!cursor.TryGotoNext(MoveType.Before,
            i => i.MatchLdfld<Player>(nameof(Player.inventory)),
            i => i.MatchLdloc(out _), i => i.MatchLdelemRef(),
            i => i.MatchLdfld<Item>(nameof(Item.mountType)), i => i.MatchLdcI4(-1)))
        {
            Mod.Logger.Error("Bagpipe: could not locate Terraria's inventory mount fallback.");
            return;
        }
        cursor.Index += 3;
        cursor.Remove();
        cursor.EmitDelegate<Func<Item, int>>(MountTypeOutsideSlot);
        InventoryGateReady = true;
    }

    private static int MountTypeOutsideSlot(Item item) => item.ModItem is BagpipeSpear ? -1 : item.mountType;
}
