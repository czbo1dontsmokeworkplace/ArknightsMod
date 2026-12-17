using ArknightsMod.Content.OperatorSupport;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Items;

// Kept for existing item saves. Rope now sells the combined technique manual only.
public sealed class RopePlatformManual : ModItem
{
    public override void SetDefaults()
    {
        Item.width = 26;
        Item.height = 30;
        Item.maxStack = 1;
        Item.rare = ItemRarityID.Blue;
        Item.value = Item.buyPrice(gold: 5);
    }

    public override void UpdateInventory(Player player)
    {
        if (!Item.favorited)
            return;

        // The engine also calls UpdateInventory for an open Void Bag.
        foreach (Item carried in player.inventory)
        {
            if (!ReferenceEquals(carried, Item))
                continue;

            player.GetModPlayer<RopePlatformPlayer>().Enabled = true;
            break;
        }
    }
}

public sealed class RopePlatformPlayer : ModPlayer
{
    internal bool Enabled;
    public override void ResetEffects() => Enabled = false;
    public override void UpdateDead() => Enabled = false;
}

public sealed class RopePlatformSystem : ModSystem
{
    public override void Load()
    {
        On_Player.DryCollision += Dry;
        On_Player.WaterCollision += Water;
        On_Player.HoneyCollision += Honey;
        On_Player.ShimmerCollision += Shimmer;
    }

    public override void Unload()
    {
        On_Player.DryCollision -= Dry;
        On_Player.WaterCollision -= Water;
        On_Player.HoneyCollision -= Honey;
        On_Player.ShimmerCollision -= Shimmer;
    }

    // Use Terraria's platform bypass, only for this player's native downward input.
    // Keep regular solid-block, liquid-surface, and slope handling in the engine.
    private static bool QuickDrop(Player player, bool fallThrough) =>
        fallThrough && player.controlDown && Main.netMode != NetmodeID.Server
        && player.whoAmI == Main.myPlayer && player.active && !player.dead
        && player.GetModPlayer<RopePlatformPlayer>().Enabled
        && !OperatorDispatcher.IsDeployedOperator(player);

    private static void Dry(On_Player.orig_DryCollision orig, Player player, bool fallThrough, bool ignorePlats) =>
        orig(player, fallThrough, ignorePlats || QuickDrop(player, fallThrough));

    private static void Water(On_Player.orig_WaterCollision orig, Player player, bool fallThrough, bool ignorePlats) =>
        orig(player, fallThrough, ignorePlats || QuickDrop(player, fallThrough));

    private static void Honey(On_Player.orig_HoneyCollision orig, Player player, bool fallThrough, bool ignorePlats) =>
        orig(player, fallThrough, ignorePlats || QuickDrop(player, fallThrough));

    private static void Shimmer(On_Player.orig_ShimmerCollision orig, Player player, bool fallThrough, bool ignorePlats, bool noCollision) =>
        orig(player, fallThrough, ignorePlats || QuickDrop(player, fallThrough), noCollision);
}

