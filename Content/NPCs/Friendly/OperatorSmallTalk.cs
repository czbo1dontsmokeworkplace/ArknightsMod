using System.Collections.Generic;
using Terraria;
using Terraria.Localization;
using Terraria.ModLoader;

namespace ArknightsMod.Content.NPCs.Friendly;

internal static class OperatorSmallTalk
{
    private static readonly Dictionary<string, int> LastChoice = new();

    private static int Next(ModNPC speaker, int count)
    {
        int choice;
        if (LastChoice.TryGetValue(speaker.Name, out int last))
        {
            choice = Main.rand.Next(count - 1);
            if (choice >= last)
                choice++;
        }
        else
            choice = Main.rand.Next(count);

        LastChoice[speaker.Name] = choice;
        return choice;
    }

    internal static string Merchant(ModNPC speaker) =>
        Language.GetTextValue($"Mods.ArknightsMod.Dialogue.{speaker.Name}.Dialogue{Next(speaker, 8) + 1}");

    // Keep one service line, two personal lines and one relevant observation in rotation.
    internal static string Pick(ModNPC speaker, string service)
    {
        int choice = Next(speaker, 4);
        if (choice == 0)
            return service;
        string key = choice switch
        {
            1 => "Idle",
            2 => "Story",
            _ when Main.bloodMoon && !Main.dayTime => "BloodMoon",
            _ when Main.raining => "Rain",
            _ => Main.dayTime ? "Day" : "Night"
        };
        return Language.GetTextValue($"Mods.ArknightsMod.OperatorTalk.{speaker.Name}.{key}");
    }
}
