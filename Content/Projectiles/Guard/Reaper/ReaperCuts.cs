using Microsoft.Xna.Framework;
using Terraria.ID;

namespace ArknightsMod.Content.Projectiles.Guard.Reaper;

internal static class ReaperCuts
{
    internal static void Scatter(Vector2 point, bool humus, int count) =>
        OperatorDust.Scatter(point, humus ? DustID.Torch : DustID.IceTorch, count);
}
