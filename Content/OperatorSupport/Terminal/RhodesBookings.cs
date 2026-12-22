using System;
using System.Collections.Generic;
using System.Linq;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.OperatorSupport;

public sealed partial class RhodesHomePlayer
{
    // Day-major seven-day window. Keep the original three bunks as a group
    // and stagger the other duty tours so only the departing beds turn over.
    internal const int Beds = 6, Forecast = 7;
    private const int BookedSeats = Beds * Forecast;
    private static readonly int[] Tour = [3, 3, 3, 2, 4, 5];
    private readonly List<int> bookings = new(BookedSeats);
    private int firstBookedDay, cursor;

    internal int DaysLeft(int offset, int bed) => Tour[bed] - (Day + offset) % Tour[bed];
    internal int Departure(int offset, int bed) => Day + offset + DaysLeft(offset, bed);
    internal int Arrival(int offset, int bed) => Departure(offset, bed) - Tour[bed] + 1;
    internal int NextRotationIn
    {
        get
        {
            int next = Forecast;
            for (int i = 0; i < Beds; i++)
                next = Math.Min(next, DaysLeft(0, i));
            return next;
        }
    }

    private void LoadBookings(Terraria.ModLoader.IO.TagCompound tag)
    {
        bookings.Clear();
        var saved = tag.GetList<int>("bookings");
        if (tag.GetInt("berths") == Beds)
            bookings.AddRange(saved.Take(BookedSeats));
        else if (saved.Count != 0)
        {
            // Old saves stored one triple per rotation. Keep their promised guests.
            for (int offset = 0; offset < Forecast; offset++)
                for (int i = 0; i < Beds; i++)
                {
                    int old = (Day % 3 + offset) / 3 * 3 + i;
                    bookings.Add(i < 3 && old < saved.Count ? saved[old] : 0);
                }
        }
        firstBookedDay = Day;
        cursor = Math.Max(0, tag.GetInt("rosterCursor"));
    }

    private static bool Outfitted(int id) => OperatorCatalog.TryGet(id, out var profile)
        && profile.WeaponType > 0 && profile.AppearancePath != null
        && ModContent.HasAsset(profile.AppearancePath)
        && ModContent.TryFind<ModItem>("ArknightsMod/" + profile.HeadItemName, out _)
        && ModContent.TryFind<ModItem>("ArknightsMod/" + profile.BodyItemName, out _)
        && ModContent.TryFind<ModItem>("ArknightsMod/" + profile.LegsItemName, out _);

    private void RefreshBookings()
    {
        int advance = Math.Clamp(Day - firstBookedDay, 0, Forecast);
        if (advance != 0) bookings.RemoveRange(0, Math.Min(bookings.Count, advance * Beds));
        firstBookedDay = Day;
        while (bookings.Count < BookedSeats) bookings.Add(0);
        var reserved = Staff.Concat(pins).Select(OperatorCatalog.Identity).ToHashSet();
        // Include equipped forms unlocked by the player even when the regular
        // form is also in the starter roster. Never schedule both at once.
        int[] pool = StarterGuests.Concat(owned.OrderBy(i => i)).Concat(new[] {4,5,8,11,14,15,16,19,21,25})
            .Distinct().Where(id => !reserved.Contains(OperatorCatalog.Identity(id)) && Outfitted(id)).ToArray();
        var prior = bookings.ToArray();
        for (int i = 0; i < bookings.Count; i++) bookings[i] = 0;
        if (pool.Length == 0) return;
        cursor %= pool.Length;

        // Reserve complete intervals first. Filling a vacancy cannot displace a
        // different guest already advertised later in the same visit.
        bool Fits(int id, int start, int end)
        {
            int identity = OperatorCatalog.Identity(id);
            for (int j = start * Beds; j < end * Beds; j++)
                if (bookings[j] != 0 && OperatorCatalog.Identity(bookings[j]) == identity) return false;
            return true;
        }

        for (int pass = 0; pass < 2; pass++)
        for (int day = 0; day < Forecast; day++)
        for (int bed = 0; bed < Beds; bed++)
        {
            if (day > 0 && (Day + day) % Tour[bed] != 0) continue;
            int cell = day * Beds + bed;
            if (bookings[cell] != 0) continue;
            int end = Math.Min(Forecast, day + DaysLeft(day, bed));
            int pick = prior[cell];
            if (pass == 0)
            {
                if (!pool.Contains(pick) || !Fits(pick, day, end)) continue;
            }
            else
            {
                pick = 0;
                for (int retry = 0; retry < 2 && pick == 0; retry++)
                    for (int j = 0; j < pool.Length; j++)
                    {
                        int id = pool[cursor];
                        cursor = (cursor + 1) % pool.Length;
                        if (!Fits(id, day, end)) continue;
                        if (retry == 0 && day > 0 && !Fits(id, day - 1, day)) continue;
                        pick = id;
                        break;
                    }
            }
            for (int offset = day; offset < end; offset++) bookings[offset * Beds + bed] = pick;
        }
    }

    internal int VisitorAt(int offset, int bed)
    {
        if ((uint)offset >= Forecast || (uint)bed >= Beds) return 0;
        if (dirty) _ = Crew;
        return bookings[offset * Beds + bed];
    }

    internal static (int item, int count, int silver) Offer(int id) => Perk(id) switch
    {
        Benefit.Triage => (ItemID.HealingPotion, 3, 18),
        Benefit.Tools => (ItemID.Wire, 20, 20),
        Benefit.Routes => (ItemID.RecallPotion, 3, 15),
        Benefit.Foraging => (ItemID.ManaPotion, 5, 20),
        Benefit.Fortification => (ItemID.IronskinPotion, 1, 25),
        _ => (ItemID.Torch, 40, 5)
    };

    internal string Trade(int id)
    {
        if (!CanMeet(id) || !HasMet(id)) return "ActionUnavailable";
        var offer = Quote(id);
        if (!Player.BuyItem(Item.buyPrice(silver: offer.silver))) return "NoCoins";
        Player.QuickSpawnItem(Player.GetSource_Misc("RhodesIsland.GuestTrade"), offer.item, offer.count);
        return "Purchased";
    }
}
