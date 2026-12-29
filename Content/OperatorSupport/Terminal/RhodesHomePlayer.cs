using System;
using System.Collections.Generic;
using System.Linq;
using ArknightsMod.Systems;
using InnoVault.Scenarios;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace ArknightsMod.Content.OperatorSupport;

internal enum RhodesCrewRole { Staff, Pinned, Visitor }
internal sealed record RhodesCrewEntry(int Id, int Slot, int Zone, RhodesCrewRole Role);

/// <summary>Personal journal, resident invitations and voyage effects. This never moves or consumes a weapon.</summary>
public sealed partial class RhodesHomePlayer : ModPlayer
{
    internal const int Amiya = -1, Kaltsit = 61, Closure = 62, Bagpipe = 12;
    private const int PinLimit = 2, SupportLimit = 2, DutyLast = 3, MaxDay = 1000000;
    private static readonly int[] Staff = { Amiya, Kaltsit, Closure };
    private static readonly int[] StarterGuests = { 1, 2, 3, 6, 7, 9, 10, Bagpipe };
    private readonly List<int> owned = new();
    private readonly List<int> pins = new(PinLimit);
    private readonly HashSet<int> met = new();
    private readonly List<int> support = new(SupportLimit);
    private IReadOnlyList<RhodesCrewEntry> crew = Array.Empty<RhodesCrewEntry>();
    private IReadOnlyList<int> registered = Array.Empty<int>();
    private bool dirty = true, registeredDirty = true, wasAboard, sawMainTime, previousDaytime;
    private Guid clockWorld;
    private bool heardVoice;
    internal long VoiceHintUntil { get; private set; }

    internal void NotifyFirstVoice()
    {
        if (heardVoice) return;
        heardVoice = true;
        VoiceHintUntil = OperatorPanelClock.Now + 7500;
    }

    private int restDay = -1, scanDelay, quietWait, threatScan;
    private bool nearbyThreat;

    internal int Day { get; private set; }
    internal int VisitCount { get; private set; }
    internal int DutyStage { get; private set; }
    internal string DutyText => Text("Duty" + DutyStage);
    internal bool IsRegistered(int id) => IsStaff(id) || owned.Contains(id);
    internal bool HasMet(int id) => met.Contains(OperatorCatalog.Identity(id));
    internal bool IsPinned(int id) => pins.Contains(id);
    internal bool IsSupport(int id) => support.Contains(id);
    internal bool CanRest => AboardHere && !Player.dead && DutyStage == DutyLast && restDay != Day;
    private bool AboardHere => Player.whoAmI == Main.myPlayer && Main.netMode == NetmodeID.SinglePlayer
        && RhodesIslandShip.AboardLandship && !ScenarioDirector.IsTraveling;
    private static bool IsStaff(int id) => Array.IndexOf(Staff, id) >= 0;
    private static bool Valid(int id) => id == Amiya || OperatorCatalog.TryGet(id, out _);
    internal static string Text(string key) => Language.GetTextValue("Mods.ArknightsMod.RhodesHome." + key);
    internal new static string Name(int id) => id == Amiya ? Text("Amiya")
        : OperatorCatalog.TryGet(id, out var p) ? Language.GetTextValue(p.NameKey) : Text("Unknown");

    internal IReadOnlyList<int> Registered
    {
        get
        {
            if (registeredDirty)
            {
                registered = Staff.Concat(owned.Where(id => !IsStaff(id)).OrderBy(id => id)).ToArray();
                registeredDirty = false;
            }
            return registered;
        }
    }

    internal IReadOnlyList<RhodesCrewEntry> Crew
    {
        get
        {
            if (!dirty) return crew;
            var entries = new List<RhodesCrewEntry>(5 + Beds);
            var identities = new HashSet<int>();
            void Add(int id, int slot, int zone, RhodesCrewRole role)
            {
                if (id != 0 && Valid(id) && identities.Add(OperatorCatalog.Identity(id)))
                    entries.Add(new(id, slot, zone, role));
            }
            for (int i = 0; i < Staff.Length; i++) Add(Staff[i], i, i, RhodesCrewRole.Staff);
            for (int i = 0; i < pins.Count; i++) Add(pins[i], 3 + i, CurrentRoom(3 + i), RhodesCrewRole.Pinned);

            RefreshBookings();
            for (int i = 0; i < Beds; i++)
                Add(bookings[i], 5 + i, CurrentRoom(5 + i), RhodesCrewRole.Visitor);
            crew = entries.ToArray();
            dirty = false;
            return crew;
        }
    }

    private bool CanChange() => !Main.gameMenu && Main.netMode == NetmodeID.SinglePlayer
        && Player.whoAmI == Main.myPlayer && !Player.dead && !OperatorWeaponRuntime.IsSurrogate(Player);

    internal bool TryTogglePin(int id)
    {
        if (!CanChange() || !IsRegistered(id) || IsStaff(id)) return false;
        if (pins.Remove(id))
        {
            if (stage is 1 or 2 && sender == id) stage = sender = recipient = 0;
            dirty = true;
            return true;
        }
        if (!Outfitted(id)) return false;
        int identity = OperatorCatalog.Identity(id);
        if (Staff.Any(s => OperatorCatalog.Identity(s) == identity)) return false;
        int old = pins.FindIndex(other => OperatorCatalog.Identity(other) == identity);
        if (old >= 0) pins[old] = id;
        else if (pins.Count < PinLimit) pins.Add(id);
        else return false;
        if (stage is 1 or 2 && OperatorCatalog.Identity(sender) == identity) sender = id;
        dirty = true;
        return true;
    }

    internal bool CanMeet(int id) => CanChange() && AboardHere && Crew.Any(e => e.Id == id)
        && RhodesHomeCrew.TryLocate(id, out var position)
        && Player.DistanceSQ(position) <= 112f * 112f
        && Collision.CanHitLine(Player.position, Player.width, Player.height, position, 1, 1);

    internal bool Meet(int id)
    {
        if (!CanMeet(id)) return false;
        met.Add(OperatorCatalog.Identity(id));
        return true;
    }

    internal bool CanAssignSupport(int id) => CanChange() && AboardHere && IsRegistered(id) && HasMet(id)
        && Crew.Any(e => e.Id == id) && support.Count < SupportLimit && !support.Any(other => Perk(other) == Perk(id));

    internal bool TryToggleSupport(int id)
    {
        if (!CanChange() || !AboardHere || !IsRegistered(id) || !HasMet(id)) return false;
        if (support.Remove(id)) return true;
        if (!CanAssignSupport(id)) return false;
        support.Add(id);
        return true;
    }

    // Six jobs, paired by benefit rather than by identical game stats. No stacking the
    // same benefit through an alter or by sending two operators of the same vocation.
    private enum Benefit { Building, Triage, Tools, Routes, Foraging, Fortification }
    private static Benefit Perk(int id) => id switch
    {
        Amiya => Benefit.Building, Kaltsit => Benefit.Triage, Closure => Benefit.Tools, Bagpipe => Benefit.Routes,
        _ => OperatorCatalog.TryGet(id, out var p) ? p.Attack switch
        {
            OperatorAttack.Heal => Benefit.Triage, OperatorAttack.Bolt => Benefit.Tools,
            OperatorAttack.Shield => Benefit.Fortification, OperatorAttack.Summon or OperatorAttack.Water => Benefit.Foraging,
            _ => Benefit.Routes
        } : Benefit.Building
    };

    internal string SupportText(int id) => Text("Perk" + Perk(id));
    internal string Dialogue(int id)
    {
        string key = id switch
        {
            Amiya => "TalkAmiya", Kaltsit => "TalkKaltsit", Closure => "TalkClosure", Bagpipe => "TalkBagpipe",
            1 => "TalkFang", 2 => "TalkKroos", 3 => "TalkBeagle", 6 => "TalkTexas",
            7 => "TalkOrchid", 9 => "TalkKroosAlter", 10 => "TalkVulcan", _ => "Talk" + Perk(id)
        };
        return Text(key + ((Day + Math.Max(0, id)) & 1));
    }

    internal bool TryAdvanceDuty()
    {
        if (!CanChange() || !AboardHere) return false;
        bool ready = DutyStage switch
        {
            0 => HasMet(Amiya),
            1 => HasMet(Kaltsit) && HasMet(Closure),
            2 => Crew.Any(e => e.Role == RhodesCrewRole.Visitor && HasMet(e.Id)),
            _ => false
        };
        if (!ready) return false;
        DutyStage++;
        return true;
    }

    internal bool TryRest()
    {
        if (!CanChange() || !CanRest) return false;
        int hp = Math.Max(0, Player.statLifeMax2 - Player.statLife);
        int mana = Math.Max(0, Player.statManaMax2 - Player.statMana);
        if (hp == 0 && mana == 0 && !Player.HasBuff(BuffID.Poisoned) && !Player.HasBuff(BuffID.Bleeding)) return false;
        restDay = Day;
        if (hp > 0) Player.Heal(hp);
        if (mana > 0) { Player.statMana = Player.statManaMax2; Player.ManaEffect(mana); }
        Player.ClearBuff(BuffID.Poisoned);
        Player.ClearBuff(BuffID.Bleeding);
        return true;
    }

    private void Discover(Item item)
    {
        if (OperatorDispatcher.TryProfile(item, out var p) && !IsRegistered(p.Id))
        {
            owned.Add(p.Id);
            registeredDirty = dirty = true;
        }
        if (item?.ModItem is OperatorDispatcher terminal)
            for (int i = 0; i < OperatorDispatcher.SlotCount; i++)
            {
                var weapon = terminal.Stored(i);
                if (weapon != null && OperatorDispatcher.TryProfile(weapon, out var stored) && !IsRegistered(stored.Id))
                {
                    owned.Add(stored.Id);
                    registeredDirty = dirty = true;
                }
            }
    }

    public override void OnEnterWorld()
    {
        scanDelay = 0;
        sawMainTime = false;
        threatScan = 0;
    }

    public override void PostUpdate()
    {
        if (!CanChange()) return;
        bool aboard = AboardHere;
        if (aboard && !wasAboard) VisitCount = Math.Min(MaxDay, VisitCount + 1);
        wasAboard = aboard;
        bool homeworld = (!ScenarioDirector.InSession || ScenarioDirector.IsHome) && !ScenarioDirector.IsTraveling;
        if (homeworld)
            outside = Main.bloodMoon && !Main.dayTime ? 3 : Main.raining ? 2 : Math.Abs(Main.windSpeedCurrent) > .4f ? 1 : 0;
        if (aboard && shift != Watch)
        {
            shift = Watch;
            dirty = true;
        }
        if (!aboard) shift = -1;
        if (homeworld && Main.ActiveWorldFileData is { } world)
        {
            bool daytime = EncounterClock.CalendarDay;
            if (sawMainTime && clockWorld == world.UniqueId && !previousDaytime && daytime)
            {
                Day = Math.Min(MaxDay, Day + 1);
                dirty = true;
                ResetDaily();
            }
            previousDaytime = daytime;
            clockWorld = world.UniqueId;
            sawMainTime = true;
        }
        else sawMainTime = false;

        if (--scanDelay <= 0)
        {
            scanDelay = 20;
            foreach (var item in Player.inventory) if (item != null && !item.IsAir) Discover(item);
            var equipped = Player.GetModPlayer<OperatorTerminalPlayer>().Equipped;
            if (equipped != null) Discover(equipped.Item);
        }
        if (quietWait > 0) quietWait--;
        if (--threatScan <= 0)
        {
            threatScan = 20;
            nearbyThreat = false;
            if (support.Count > 0 && homeworld)
                foreach (NPC npc in Main.ActiveNPCs)
                    if (npc.boss || (npc.CanBeChasedBy() && npc.DistanceSQ(Player.Center) < 600f * 600f))
                    {
                        nearbyThreat = true;
                        break;
                    }
        }
    }

    private bool CanUseVoyage => Main.netMode == NetmodeID.SinglePlayer && Player.whoAmI == Main.myPlayer
        && support.Count > 0 && !OperatorWeaponRuntime.IsSurrogate(Player)
        && !ScenarioDirector.IsTraveling && (!ScenarioDirector.InSession || ScenarioDirector.IsHome);

    public override void OnHurt(Player.HurtInfo info) => quietWait = 480;

    public override void PostUpdateEquips()
    {
        if (!CanUseVoyage) return;
        foreach (int id in support)
            switch (Perk(id))
            {
                case Benefit.Building: Player.tileSpeed += .15f; Player.wallSpeed += .15f; break;
                case Benefit.Tools: Player.pickSpeed *= .92f; break;
                case Benefit.Foraging when !nearbyThreat && quietWait <= 0: Player.manaRegenBonus += 4; break;
                case Benefit.Fortification when !nearbyThreat && quietWait <= 0: Player.noFallDmg = true; break;
            }
    }

    public override void PostUpdateRunSpeeds()
    {
        if (!CanUseVoyage || nearbyThreat || quietWait > 0) return;
        foreach (int id in support)
            if (Perk(id) == Benefit.Routes)
            {
                Player.maxRunSpeed *= 1.08f;
                Player.accRunSpeed *= 1.08f;
            }
    }

    public override void UpdateLifeRegen()
    {
        if (!CanUseVoyage || nearbyThreat || quietWait > 0 || Player.lifeRegen < 0) return;
        foreach (int id in support)
            if (Perk(id) == Benefit.Triage) Player.lifeRegen += 2;
    }

    public override void SaveData(TagCompound tag)
    {
        if (dirty) _ = Crew;
        tag["berths"] = Beds;
        tag["bookings"] = bookings.ToList();
        SaveVisits(tag);
        if (heardVoice) tag["rhodesVoiceHeard"] = true;
        tag["rosterCursor"] = cursor;
        tag["day"] = Day;
        tag["visits"] = VisitCount;
        tag["duty"] = DutyStage;
        tag["restDay"] = restDay;
        tag["known"] = owned.ToList();
        tag["pinned"] = pins.ToList();
        tag["met"] = met.OrderBy(id => id).ToList();
        tag["voyage"] = support.ToList();
    }

    public override void LoadData(TagCompound tag)
    {
        Day = Math.Clamp(tag.GetInt("day"), 0, MaxDay);
        VisitCount = Math.Clamp(tag.GetInt("visits"), 0, MaxDay);
        DutyStage = Math.Clamp(tag.GetInt("duty"), 0, DutyLast);
        restDay = tag.ContainsKey("restDay") ? Math.Clamp(tag.GetInt("restDay"), -1, Day) : -1;
        owned.Clear();
        owned.AddRange(tag.GetList<int>("known").Where(id => Valid(id) && !IsStaff(id)).Distinct().Take(OperatorCatalog.Profiles.Count));
        met.Clear();
        foreach (int id in tag.GetList<int>("met").Where(Valid)) met.Add(OperatorCatalog.Identity(id));
        pins.Clear();
        pins.AddRange(tag.GetList<int>("pinned").Where(id => !IsStaff(id) && IsRegistered(id) && Outfitted(id))
            .DistinctBy(OperatorCatalog.Identity).Take(PinLimit));
        LoadBookings(tag);
        LoadVisits(tag);
        heardVoice = tag.GetBool("rhodesVoiceHeard");
        VoiceHintUntil = 0;
        support.Clear();
        support.AddRange(tag.GetList<int>("voyage").Where(id => IsRegistered(id) && HasMet(id))
            .DistinctBy(Perk).Take(SupportLimit));
        dirty = registeredDirty = true;
        sawMainTime = wasAboard = false;
        scanDelay = quietWait = threatScan = 0;
        nearbyThreat = false;
    }
}
