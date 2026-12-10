using System;
using System.Collections.Generic;
using System.Linq;

namespace ArknightsMod.Systems;

// Each boss owns its stock slots permanently. A rematch rerolls those slots only.
public sealed class CannotStockLedger
{
    public sealed class Slot(string bossKey, int tier, int itemType)
    {
        public string BossKey = bossKey;
        public int Tier = tier;
        public int ItemType = itemType;
    }

    public readonly List<Slot> Slots = [];
    public static readonly int[] Prices = [0, 2, 4, 8, 12, 16];
    public bool Unlocked => Slots.Count > 0;
    public int HighestTier => Unlocked ? Slots.Max(s => s.Tier) : 1;

    // tier 0: no ranked slot (King Slime/Eye). The first encounter also owns the two starting items.
    public void RecordVictory(string key, int tier, Func<int, HashSet<int>, int, int> pick, bool reroll = true) {
        if (!Unlocked) {
            Slots.Add(new(key, 1, 0));
            Slots.Add(new(key, 1, 0));
        }
        foreach (var start in Slots.Where(s => s.BossKey == key && s.Tier == 1))
            if (reroll || start.ItemType == 0) RerollSlot(start, pick);
        var extra = Slots.FirstOrDefault(s => s.BossKey == key && s.Tier != 1);
        // Earlier versions could record the two NPC forms of one encounter as separate stock.
        Slots.RemoveAll(s => s.BossKey == key && s.Tier != 1 && (tier < 2 || s != extra));
        if (tier < 2) return;
        if (extra == null) { extra = new(key, tier, 0); Slots.Add(extra); }
        if (reroll || extra.Tier != tier || extra.ItemType == 0) {
            extra.Tier = tier;
            RerollSlot(extra, pick);
        }
    }

    public void RerollAll(Func<int, HashSet<int>, int, int> pick) => RerollSlots(Slots, pick);

    private void RerollSlots(IEnumerable<Slot> slots, Func<int, HashSet<int>, int, int> pick)
    {
        foreach (Slot slot in slots) {
            RerollSlot(slot, pick);
        }
    }

    internal void RerollSlot(Slot slot, Func<int, HashSet<int>, int, int> pick) {
        var used = Slots.Where(s => s != slot && s.ItemType > 0).Select(s => s.ItemType).ToHashSet();
        slot.ItemType = pick(slot.Tier, used, slot.ItemType);
    }
}
