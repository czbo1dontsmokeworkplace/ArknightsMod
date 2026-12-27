using Terraria;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.Guard.Frostleaf;

public sealed class Frostleaf_Player : ModPlayer
{
    private int sequence;
    internal int NextAttack()
    {
        int attack = sequence & 1;
        sequence = (sequence + 1) & 1;
        return attack;
    }
}
