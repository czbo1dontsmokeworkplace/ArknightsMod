using System.Runtime.CompilerServices;
using Terraria;
using Terraria.ID;

namespace ArknightsMod.Content.OperatorSupport;

/// <summary>Allies inherit dash movement, not the owner's contact attack, dodge buff, or immunity effects.</summary>
internal readonly record struct OperatorDashProfile(float Speed, int Duration, int Cooldown, bool Airborne, string Id);

internal static class OperatorDashProfiles
{
    private static readonly ConditionalWeakTable<Player, Snapshot> ModSnapshots = new();
    private sealed class Snapshot
    {
        internal ulong Updated = ulong.MaxValue;
        internal OperatorDashProfile Dash;
    }
    internal static OperatorDashProfile Resolve(Player owner)
    {
        // All deployed operators share the same owner capability snapshot for this game tick.
        var snapshot = ModSnapshots.GetValue(owner, static _ => new Snapshot());
        ulong now = Main.GameUpdateCount;
        if (snapshot.Updated != now)
        {
            snapshot.Updated = now;
            OperatorModDash.TryGet(owner, out snapshot.Dash);
        }
        if (snapshot.Dash.Id != null) return snapshot.Dash;

        // Terraria.Player.DashMovement uses these initial velocities. The ally trims its own
        // movement window near its goal and does not trigger any player-only side effects.
        return owner.dashType switch
        {
            DashID.TabiAndMasterNinjaGear => new(16.9f, 13, 30, true, "Terraria:Ninja"),
            DashID.ShieldOfCthulhu => new(14.5f, 11, 30, true, "Terraria:Cthulhu"),
            DashID.SolarFlare => new(21.9f, 14, 34, true, "Terraria:Solar"),
            DashID.CrystalAssassin => new(16.9f, 12, 26, true, "Terraria:Crystal"),
            _ => default
        };
    }
}

