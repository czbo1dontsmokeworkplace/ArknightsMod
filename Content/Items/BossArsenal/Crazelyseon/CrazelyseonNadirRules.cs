using System;

namespace ArknightsMod.Content.Items.BossArsenal.Crazelyseon;

// Legendary Nadir's left-only ratios; Ceaseless Gnawing deliberately keeps its own base damage.
internal static class CrazelyseonNadirRules
{
    internal const int AttackTime = 17, ResetAfter = 40, MaxMarks = 10, MarkDelay = 240, MarkDecay = 24;
    internal const int WellTime = 96;
    internal static int Startup(int stage) => stage == 2 ? 3 : 4;
    internal static int Recovery(int stage) => stage == 2 ? 8 : 5;
    internal static int Next(int stage) => (stage + 1) % 3;
    internal static int Marks(int stage) => stage + 1;
    internal static int AddMarks(int count, int add) => Math.Min(MaxMarks, count + add);
    internal static int Bolts(int stage) => stage == 2 ? 3 : 2;
    internal static float StageScale(int stage) => stage == 0 ? 1f : stage == 1 ? 1.2f : 1.7f;
    internal static float Angle(int stage, float eased) => stage switch { 0 => -80f + 198f * eased, 1 => 118f - 198f * eased, _ => 26f - 52f * eased };
    internal static float ImpactRadius(int stage) => stage switch { 0 => 72f, 1 => 88f, _ => 112f };
    internal static float ImpactScale(int stage) => stage switch { 0 => .28f, 1 => .36f, _ => .55f };
    internal static float PullRange(int stage) => stage switch { 0 => 150f, 1 => 190f, _ => 240f };
    internal static float PullScale(int stage) => stage switch { 0 => .60f, 1 => .95f, _ => 0f };
    internal static bool ComboExpires(int idle) => idle > ResetAfter;
    internal static bool CreatesSingularity(int stage) => stage == 2;
    internal static bool WellSpits(int age) => age % 20 == 10 && age < WellTime - 18;
}
