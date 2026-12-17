using System;
using System.Collections.Generic;
using System.Reflection;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Items.Developer.BossProgress;

internal static class RedemptionProgress
{
    // These fights normally start through Wielder, Porakone and the laboratory, respectively.
    internal static bool CanSummon(ModNPC npc) =>
        npc?.Mod.Name != "Redemption" || npc.Name is not ("OmegaCleaver" or "Gigapora" or "PZ");

    internal static void Register(Action<ModNPC, string, Func<bool>, Action<bool>> add, HashSet<int> excluded)
    {
        if (!ModLoader.TryGetMod("Redemption", out var mod)) return;

        // Separate progress for event waves, quest stages and encounter parts would be misleading.
        foreach (var npc in mod.GetContent<ModNPC>())
        {
            if (npc.Name is "PalebatImp" or "ErhanSpirit" or "KeeperSpirit" or "KS3_Start" or "KS3_Clone" or
                "KS3_Friendly" or "KS3_ScannerDrone" or "Wielder" or "Porakone" or "Gigapora_BodySegment" or
                "Gigapora_ShieldCore" or "PZ_Kari" or "PZ_Body_Holo" or "PZ_Inactive" or "Ukko" or "Akka" or
                "Neb_Start" or "Nebuleus_Clone" or "Nebuleus2" or "Nebuleus2_Clone" or "Cockatrice" or "Basan" or
                "Calavia" or "JanitorBot" or "IrradiatedBehemoth" or "Blisterface" or "Stage3Scientist" or
                "ProtectorVolt" or "MACEProject")
                excluded.Add(npc.Type);
        }

        Type flags = mod.Code.GetType("Redemption.Globals.RedeBossDowned");
        if (flags == null) return;

        // Redemption 0.8.0.4502, CrossMod/WeakReferences.cs. Includes the three minibosses
        // marked as bosses in Terraria, each with its own world flag.
        Bind("FowlEmperor", "downedFowlEmperor");
        Bind("Thorn", "downedThorn");
        Bind("Erhan", "downedErhan");
        Bind("SkullDigger", "downedSkullDigger");
        Bind("EaglecrestGolem", "downedEaglecrestGolem");
        Bind("Keeper", "downedKeeper");
        Bind("SoI", "downedSeed");
        Bind("KS3", "downedSlayer");
        Bind("OmegaCleaver", "downedOmega1");
        Bind("Gigapora", "downedOmega2");
        Bind("OO", "downedOmega3");
        Bind("PZ", "downedPZ");
        Bind("EaglecrestGolem2", "downedADD"); // Ancient Sigil spawns this form before Ukko and Akka.
        Bind("Nebuleus", "downedNebuleus");

        void Bind(string name, string key)
        {
            if (!mod.TryFind<ModNPC>(name, out var npc)) return;
            const BindingFlags lookup = BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly;
            var field = flags.GetField(key, lookup);
            if (field?.FieldType == typeof(bool) && !field.IsInitOnly && !field.IsLiteral)
            {
                add(npc, key, () => (bool)field.GetValue(null), value => field.SetValue(null, value));
                return;
            }

            var property = flags.GetProperty(key, lookup);
            if (property?.PropertyType == typeof(bool) && property.GetIndexParameters().Length == 0 &&
                property.GetGetMethod() is { } get && property.GetSetMethod() is { } set)
                add(npc, key, get.CreateDelegate<Func<bool>>(), set.CreateDelegate<Action<bool>>());
        }
    }
}
