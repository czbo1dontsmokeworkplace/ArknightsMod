using System;
using System.Collections.Generic;
using System.Linq;
using Terraria;
using Terraria.Localization;
using Terraria.ModLoader.IO;

namespace ArknightsMod.Content.OperatorSupport;

public sealed partial class RhodesHomePlayer
{
    private int shift = -1, outside;
    internal int Watch => Main.dayTime ? Main.time < 27000 ? 0 : 1 : Main.time < 16200 ? 2 : 3;
    private int CurrentRoom(int slot)
    {
        int room = (slot + 1 + Day + Watch) % 6;
        return room < 3 ? 3 : room - 3;
    }

    private readonly Dictionary<int,int> trust = new();
    private readonly HashSet<int> greeted = new();
    private int sender, recipient, stage;
    private static string Visit(string key, params object[] args)
        => Language.GetTextValue("Mods.ArknightsMod.RhodesHomeUI." + key, args);
    internal int Trust(int id) => trust.GetValueOrDefault(OperatorCatalog.Identity(id));
    private void Bond(int id, int n) => trust[OperatorCatalog.Identity(id)] = Math.Min(10, Trust(id) + n);

    internal (int item, int count, int silver) Quote(int id)
    {
        var pack = Offer(id);
        if (Trust(id) >= 3) pack.silver = (pack.silver * 4 + 2) / 5;
        return pack;
    }

    private void ResetDaily()
    {
        greeted.Clear();
        stage = sender = recipient = 0;
    }

    private void SaveVisits(TagCompound tag)
    {
        tag["familiar"] = trust.Select(kv => new TagCompound { ["id"] = kv.Key, ["score"] = kv.Value }).ToList();
        tag["greeted"] = greeted.ToList();
        tag["courier"] = new[] { stage, sender, recipient };
    }

    private void LoadVisits(TagCompound tag)
    {
        ResetDaily();
        shift = -1;
        trust.Clear();
        foreach (var pair in tag.GetList<TagCompound>("familiar"))
            if (Valid(pair.GetInt("id"))) trust[OperatorCatalog.Identity(pair.GetInt("id"))] = Math.Clamp(pair.GetInt("score"), 0, 10);
        foreach (int id in tag.GetList<int>("greeted").Where(Valid)) greeted.Add(OperatorCatalog.Identity(id));
        int[] order = tag.GetIntArray("courier");
        if (order.Length == 3 && order[0] is >= 1 and <= 3 && Valid(order[1]) && IsStaff(order[2]) && order[1] != order[2])
            (stage, sender, recipient) = (order[0], order[1], order[2]);
    }

    internal string Context(int id)
    {
        int zone = Crew.First(e => e.Id == id).Zone;
        return Visit("Scene", Day + 1, Visit("Watch" + Watch), Visit("Weather" + outside), Visit("Zone" + zone));
    }

    internal string Background(int id)
    {
        string key = id switch
        {
            Amiya => "Lead", Kaltsit => "Doctor", Closure => "Tech",
            1 or 2 or 3 or 4 or 5 or 6 or 7 or 8 or 9 or 10 or 11 or 12 or 14 or 15 or 16 or 19 or 21 or 25 => "Guest" + id,
            _ => null
        };
        return key == null ? SupportText(id) + " / " + Dialogue(id) : Visit(key);
    }

    internal RhodesSmallTalk.Branch SmallTalk(int id) => new(Dialogue(id), Visit("AskWatch"),
        Visit("AskRoute"), Visit("WatchReply" + Watch), Visit("Climate" + outside));

    internal string CheckIn(int id)
    {
        if (!Meet(id)) return Visit("ActionUnavailable");
        bool first = greeted.Add(OperatorCatalog.Identity(id));
        if (first) Bond(id, 1);
        RhodesHomeResident.React(id);
        int room = Crew.First(e => e.Id == id).Zone;
        return Visit("SmallTalk" + room) + (first ? "  " + Visit("Closer") : "");
    }

    internal int? ErrandTarget => stage switch { 1 => recipient, 2 => sender, _ => null };
    internal string ErrandNote => stage switch
    {
        1 => Visit("Carry", Name(sender), Name(recipient)),
        2 => Visit("ReturnTo", Name(sender)),
        3 => Visit("Settled", Name(sender)),
        _ => Visit("NoAssignment")
    };

    private int Destination(int id)
    {
        int index = (Day + id + 3) % Staff.Length;
        if (Staff[index] == id) index = (index + 1) % Staff.Length;
        return Staff[index];
    }

    internal string RequestLine(int id) => stage == 0
        ? Visit("Request" + Array.IndexOf(Staff, Destination(id)), Name(Destination(id))) : ErrandNote;
    internal bool CanContinue(int id) => stage == 0 || ErrandTarget == id;

    internal string RunErrand(int id)
    {
        if (!CanContinue(id) || !Meet(id)) return ErrandNote;
        RhodesHomeResident.React(id);
        if (stage == 0)
        {
            sender = id;
            recipient = Destination(id);
            stage = 1;
            return ErrandNote;
        }
        if (stage == 1)
        {
            stage = 2;
            return Visit("Reply" + Array.IndexOf(Staff, recipient)) + " " + ErrandNote;
        }
        stage = 3;
        Bond(sender, 2);
        var pack = Offer(sender);
        Player.QuickSpawnItem(Player.GetSource_Misc("RhodesIsland.Courier"), pack.item, pack.count);
        return Visit("Thanks", Lang.GetItemNameValue(pack.item), pack.count);
    }
}
