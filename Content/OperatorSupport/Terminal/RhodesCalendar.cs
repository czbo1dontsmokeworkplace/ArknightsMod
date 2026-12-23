using System;
using System.Linq;
using Microsoft.Xna.Framework;

namespace ArknightsMod.Content.OperatorSupport;

public sealed partial class RhodesHomePanel
{
    private static int calendarDay, calendarBed;

    private static void Calendar(Frame f, RhodesHomePlayer home)
    {
        var l = f.L;
        int fixedCount = home.Crew.Count(e => e.Role != RhodesCrewRole.Visitor);
        int next = home.NextRotationIn;
        f.Label(24, 121, 429, Text("Occupants", home.Crew.Count, fixedCount, home.Crew.Count - fixedCount), .82f, Ink);
        f.Label(495, 123, 233, Text("Through", home.Day + next + 1), .76f, Ink);
        for (int day = 0; day < RhodesHomePlayer.Forecast; day++)
        {
            int x = 20 + 102 * day;
            var header = l.Box(x, 148, 102, 26);
            if (f.Take(header)) calendarDay = day;
            bool active = day == calendarDay;
            Fill(header, active ? Edge : header.Contains(f.Pointer) ? RhodesUI.Hover : Paper);
            Center(header, Text(day == 0 ? "Today" : "Day", home.Day + day + 1), .75f * l.Scale, active ? White : Ink);
            for (int bed = 0; bed < RhodesHomePlayer.Beds; bed++)
            {
                int id = home.VisitorAt(day, bed);
                int y = 175 + 29 * bed;
                var cell = l.Box(x, y, 101, 28);
                if (f.Take(cell)) (calendarDay, calendarBed) = (day, bed);
                bool chosen = calendarDay == day && calendarBed == bed;
                Fill(cell, chosen ? Edge : cell.Contains(f.Pointer) || active ? RhodesUI.Hover : Paper);
                if (id == 0) continue;
                if (home.Arrival(day, bed) == home.Day + day + 1)
                    Fill(l.Box(x, y, 3, 28), chosen ? RhodesUI.Cyan : Rule);
                Portrait(id, l.Box(x + 5, y + 2, 23, 23));
                f.Label(x + 31, y + 6, 66, RhodesHomePlayer.Name(id), .73f, chosen ? White : Ink);
            }
        }
        int end = home.Departure(calendarDay, calendarBed);
        int focus = home.VisitorAt(calendarDay, calendarBed);
        string arrivals = string.Join(" · ", Enumerable.Range(0, RhodesHomePlayer.Beds)
            .Where(b => home.Arrival(next, b) == home.Day + next + 1)
            .Select(b => home.VisitorAt(next,b)).Where(id => id != 0).Select(RhodesHomePlayer.Name));
        Fill(l.Box(20, 354, 714, 72), Paper);
        Fill(l.Box(20, 354, 4, 72), Edge);
        f.Label(33, 358, 690, Text("StayRange", RhodesHomePlayer.Name(focus),
            home.Arrival(calendarDay, calendarBed), end, end+1), .79f, Ink);
        f.Label(33, 382, 690, Text("NextGuests", home.Day + next + 1, arrivals), .75f, Ink);
        string fixedNames = string.Join(" · ", home.Crew.Where(e => e.Role != RhodesCrewRole.Visitor)
            .Select(e => RhodesHomePlayer.Name(e.Id)));
        f.Label(33, 405, 690, Text("LongStay", fixedNames), .72f, Muted);
        f.Label(25, 431, 704, Text("CalendarHelp"), .69f, Muted);
    }
}
