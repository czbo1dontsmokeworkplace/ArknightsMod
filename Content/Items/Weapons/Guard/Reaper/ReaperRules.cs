using Microsoft.Xna.Framework;

namespace ArknightsMod.Content.Items.Weapons.Guard.Reaper;

public enum ReaperKind { Humus, LaPluma, Entelechia }

internal static class ReaperRules
{
    internal static Color Color(ReaperKind kind) => kind switch {
        ReaperKind.Humus => new(179, 153, 69), ReaperKind.LaPluma => new(89, 196, 205),
        ReaperKind.Entelechia => new(199, 43, 100), _ => new(218, 211, 160) };
    internal static Color Edge(ReaperKind kind) => kind switch {
        ReaperKind.Humus => new(255, 227, 144), ReaperKind.LaPluma => new(205, 250, 255),
        ReaperKind.Entelechia => new(255, 179, 208), _ => new(255, 251, 222) };
}
