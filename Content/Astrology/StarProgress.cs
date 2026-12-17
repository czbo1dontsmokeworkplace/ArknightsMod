using System;
using System.Numerics;

namespace ArknightsMod.Content.Astrology;

internal enum StarPath : byte { Melee, Ranged, Magic, Summon, Rogue }

// The hub is free. Each path reserves 12 stable bits, including the optional fifth path.
// Keep boss flags separate from spent stars so repeated kills and refunds never create credit.
internal struct StarProgress
{
    internal const int PathSize = 12;
    internal const int BasePaths = 4;
    internal const int MaxPaths = 5;
    internal const int Capstone = 3;
    internal const int MaxBudget = 2 * PathSize;
    internal const uint BossMask = (1u << 17) - 1;
    private const uint DoubleCredit = (1u << 6) | (0x3fu << 11); // Wall + Plantera through Moon Lord
    private const uint BranchEnds = (1u << 5) | (1u << 7) | (1u << 9) | (1u << 11);
    // Spine 0 -> 1 -> 2 -> 3. Two side paths leave each of the middle two stars.
    private static readonly int[] ParentOffsets = [-1, 0, 1, 2, 1, 4, 1, 6, 2, 8, 2, 10];

    internal static int Paths { get; set; } = BasePaths;
    internal static int Count => Paths * PathSize;
    internal uint Vanilla;
    internal byte LegacyFloor;
    internal ulong Nodes;
    internal static int At(StarPath path, int slot) => (int)path * PathSize + slot;
    internal static bool Tip(int slot) => slot >= 5 && (slot & 1) != 0;
    internal static int Parent(int n)
    {
        int offset = ParentOffsets[n % PathSize];
        return offset < 0 ? -1 : n / PathSize * PathSize + offset;
    }

    internal readonly int Spent => BitOperations.PopCount(Nodes);
    internal readonly int Budget => Math.Min(MaxBudget, Math.Max(LegacyFloor,
        BitOperations.PopCount(Vanilla & BossMask) + BitOperations.PopCount(Vanilla & DoubleCredit)));
    internal readonly int Points => Budget - Spent;
    internal readonly bool Has(int n) => (uint)n < Count && (Nodes & (1UL << n)) != 0;
    internal readonly bool Has(StarPath path, int slot) => Has(At(path, slot));
    internal readonly int InPath(int path) => BitOperations.PopCount((Nodes >> (path * PathSize)) & 0xfff);
    internal readonly int Tips(int path) => BitOperations.PopCount((Nodes >> (path * PathSize)) & BranchEnds);

    internal readonly bool CanBuy(int n)
    {
        if ((uint)n >= Count || Has(n) || Points <= 0) return false;
        int parent = Parent(n);
        return (parent < 0 || Has(parent)) && (n % PathSize != Capstone || Tips(n / PathSize) >= 2);
    }

    internal bool Buy(int n)
    {
        if (!CanBuy(n)) return false;
        Nodes |= 1UL << n;
        return true;
    }

    internal readonly bool CanRefund(int n)
    {
        if (!Has(n)) return false;
        int path = n / PathSize;
        int start = path * PathSize;
        if (Tip(n % PathSize) && Has(start + Capstone) && Tips(path) <= 2) return false;
        for (int i = start; i < start + PathSize; i++)
            if (Parent(i) == n && Has(i)) return false;
        return true;
    }

    internal bool Refund(int n)
    {
        if (!CanRefund(n)) return false;
        Nodes &= ~(1UL << n);
        return true;
    }

    internal static StarProgress Read(uint vanilla, int floor, ulong requested)
    {
        var state = new StarProgress { Vanilla = vanilla & BossMask, LegacyFloor = (byte)Math.Clamp(floor, 0, MaxBudget) };
        // Decode parent-first. Only buy a crown after both of its required endpoints are in place.
        for (int n = 0; n < Count; n++)
            if (n % PathSize != Capstone && (requested & (1UL << n)) != 0) state.Buy(n);
        for (int n = Capstone; n < Count; n += PathSize)
            if ((requested & (1UL << n)) != 0) state.Buy(n);
        return state;
    }

    internal static StarProgress Migrate(int schema, uint vanilla, int mods, int floor, uint oldNodes)
    {
        // A different topology cannot preserve the old picks. Refund the old budget once,
        // as a floor rather than an addition to the new first-clear total.
        if (schema < 2) return Read(0, BitOperations.PopCount(oldNodes & 0x3ffeu), 0);
        int old = Math.Max(Math.Clamp(floor, 0, 17), BitOperations.PopCount(vanilla & BossMask) + Math.Clamp(mods, 0, 17));
        return Read(vanilla, Math.Min(old, 17), 0);
    }
}
