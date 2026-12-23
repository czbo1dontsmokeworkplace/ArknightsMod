using Microsoft.Xna.Framework;
using Terraria;

namespace ArknightsMod.Content.Projectiles.Caster.Passenger;

internal static class PassengerTargeting
{
    internal static int EnemyIdentity(NPC npc) => Main.npc.IndexInRange(npc.realLife) && Main.npc[npc.realLife].active
        ? npc.realLife : npc.whoAmI;

    internal static bool HasNearbyEnemy(Player player, float range)
    {
        foreach (var n in Main.ActiveNPCs)
            if (n.CanBeChasedBy(player) && n.Distance(player.MountedCenter) <= range) return true;
        return false;
    }
    internal static bool ClearPath(Vector2 start, Vector2 end) => Collision.CanHitLine(start, 1, 1, end, 1, 1);

    internal static NPC FindInitialTarget(Player player, Vector2 mouse, float range)
    {
        NPC best = null;
        float bestDistance = 240f * 240f;
        foreach (NPC npc in Main.ActiveNPCs)
        {
            if (!npc.CanBeChasedBy(player) || npc.Distance(player.MountedCenter) > range
                || !ClearPath(player.MountedCenter, npc.Center))
                continue;
            float distance = Vector2.DistanceSquared(mouse, npc.Center);
            if (distance >= bestDistance)
                continue;
            bestDistance = distance;
            best = npc;
        }
        return best;
    }

    internal static NPC FindStormTarget(Player player, Vector2 mouse)
    {
        NPC best = null;
        foreach (NPC npc in Main.ActiveNPCs)
        {
            if (!npc.CanBeChasedBy(player) || npc.Distance(player.MountedCenter) > 960f
                || !ClearPath(player.MountedCenter, npc.Center))
                continue;
            // 辉煌裂片优先当前生命值最高者；多节敌人按本体生命值比较。
            int hp = Main.npc[EnemyIdentity(npc)].life;
            int bestHp = best == null ? -1 : Main.npc[EnemyIdentity(best)].life;
            if (hp > bestHp || hp == bestHp && Vector2.DistanceSquared(mouse, npc.Center) < Vector2.DistanceSquared(mouse, best.Center))
                best = npc;
        }
        return best;
    }

}
