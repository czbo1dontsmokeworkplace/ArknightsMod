using System;
using System.Linq.Expressions;
using System.Reflection;
using ArknightsMod.Content.OperatorSupport;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Items;

// Migrate existing platform books without registering a second item.
[LegacyName("RopePlatformManual")]
public sealed class RopeGrapplingManual : ModItem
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

        // UpdateInventory also runs for open Void Bags. Only the backpack counts.
        foreach (Item carried in player.inventory)
        {
            if (!ReferenceEquals(carried, Item))
                continue;

            player.GetModPlayer<RopeGrapplingPlayer>().Enabled = true;
            break;
        }
    }
}

public sealed class RopeGrapplingPlayer : ModPlayer
{
    internal bool Enabled;
    private int hookSignature = -1;
    private float initialDistance;
    private ulong duplicateTick = ulong.MaxValue;
    private bool duplicate;

    public override void ResetEffects() => Enabled = false;

    public override void UpdateDead()
    {
        Enabled = false;
        hookSignature = -1;
        duplicateTick = ulong.MaxValue;
    }

    internal bool IsActive()
    {
        if (!Enabled || Player.dead || OperatorDispatcher.IsDeployedOperator(Player))
            return false;
        ulong now = Main.GameUpdateCount;
        if (duplicateTick != now)
        {
            duplicateTick = now;
            duplicate = RopeGrapplingSystem.SockAlreadyActive(Player);
        }
        return !duplicate;
    }

    internal void Move(On_Player.orig_GrappleMovement orig)
    {
        if (Main.netMode == NetmodeID.Server || Player.whoAmI != Main.myPlayer
            || !IsActive() || !TryGetHookPoint(out Vector2 point, out int signature))
        {
            hookSignature = -1;
            orig(Player);
            return;
        }

        float distance = Vector2.Distance(Player.Center, point);
        if (hookSignature != signature)
        {
            hookSignature = signature;
            initialDistance = distance;
        }

        Vector2 before = Player.velocity;
        orig(Player);
        if (!TryGetHookPoint(out _, out int after) || after != signature)
            return;

        float threshold = Math.Max(20f, initialDistance * .2f);
        if (distance <= threshold || distance - Player.velocity.Length() <= threshold)
        {
            Vector2 momentum = Player.velocity.LengthSquared() >= .25f ? Player.velocity : before;
            Player.RemoveAllGrapplingHooks();
            Player.velocity = momentum;
            hookSignature = -1;
        }
    }

    private bool TryGetHookPoint(out Vector2 point, out int signature)
    {
        point = Vector2.Zero;
        signature = 17;
        int count = 0;
        for (int i = 0; i < Player.grapCount && i < Player.grappling.Length; i++)
        {
            int index = Player.grappling[i];
            if (index < 0 || index >= Main.maxProjectiles) continue;
            Projectile hook = Main.projectile[index];
            if (!hook.active || hook.owner != Player.whoAmI || hook.aiStyle != ProjAIStyleID.Hook) continue;
            point += hook.Center;
            signature = unchecked(signature * 31 + hook.identity);
            count++;
        }
        if (count == 0) return false;
        point /= count;
        return true;
    }
}

public sealed class RopeGrapplingSystem : ModSystem
{
    private static ModPlayer sockPrototype;
    private static Func<ModPlayer, bool> sockPredicate;

    public override void Load() => On_Player.GrappleMovement += Grapple;

    public override void PostSetupContent()
    {
        if (!ModContent.TryFind("ArknightsLostAndFound", "SockAidPlayer", out ModPlayer prototype)) return;
        Type kind = prototype.GetType().Assembly.GetType("ArknightsLostAndFound.Content.SockCollectibles.SockKind");
        if (kind == null || !Enum.TryParse(kind, "Rope", out object rope)) return;
        MethodInfo has = prototype.GetType().GetMethod("Has", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
            null, [kind], null);
        if (has?.ReturnType != typeof(bool)) return;

        // No hard dependency on Lost and Found. Construct the delegate once; the hook path does not reflect.
        var player = Expression.Parameter(typeof(ModPlayer), "sockPlayer");
        try
        {
            sockPredicate = Expression.Lambda<Func<ModPlayer, bool>>(
                Expression.Call(Expression.Convert(player, prototype.GetType()), has, Expression.Constant(rope, kind)), player)
                .Compile();
        }
        catch (Exception e) when (e is NotSupportedException or ArgumentException or MemberAccessException)
        {
            object[] argument = [rope];
            sockPredicate = instance => has.Invoke(instance, argument) is true;
        }
        sockPrototype = prototype;
    }

    internal static bool SockAlreadyActive(Player player) =>
        sockPrototype != null && player.TryGetModPlayer(sockPrototype, out ModPlayer instance)
        && sockPredicate(instance);

    public override void Unload()
    {
        On_Player.GrappleMovement -= Grapple;
        sockPredicate = null;
        sockPrototype = null;
    }

    private static void Grapple(On_Player.orig_GrappleMovement orig, Player player) =>
        player.GetModPlayer<RopeGrapplingPlayer>().Move(orig);
}

public sealed class RopeGrapplingProjectile : GlobalProjectile
{
    public override bool AppliesToEntity(Projectile projectile, bool lateInstantiation) =>
        lateInstantiation && projectile.aiStyle == ProjAIStyleID.Hook;

    public override void OnSpawn(Projectile projectile, IEntitySource source)
    {
        if (projectile.owner < 0 || projectile.owner >= Main.maxPlayers || projectile.owner != Main.myPlayer
            || projectile.ai[0] != 0f || !Main.player[projectile.owner].GetModPlayer<RopeGrapplingPlayer>().IsActive())
            return;
        projectile.velocity *= 1.3f;
        projectile.netUpdate = true;
    }

    public override void GrapplePullSpeed(Projectile projectile, Player player, ref float speed)
    {
        if (player.GetModPlayer<RopeGrapplingPlayer>().IsActive())
            speed *= 1.2f;
    }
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
        && player.GetModPlayer<RopeGrapplingPlayer>().Enabled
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
