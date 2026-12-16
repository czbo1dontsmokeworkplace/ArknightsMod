using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;

namespace ArknightsMod.Content.NPCs.Friendly;

public sealed class ForgeRhythm : ModPlayer
{
    internal const int Rest = 96;
    internal const int Burst = 8;
    private ulong lastRound;
    private bool hasFired;
    private int rounds;
    private ulong nextFx;
    internal int LastOrder;

    public override bool CanUseItem(Item item) =>
        Main.dedServ || Player.whoAmI != Main.myPlayer || !NianForgePanel.OwnsPointer();

    internal void TryFlare(Vector2 position, Vector2 direction, ForgeKind kind, bool boosted)
    {
        ulong now = Main.GameUpdateCount;
        if (Player.whoAmI != Main.myPlayer || nextFx > now) return;
        nextFx = now + 24;
        RedForgeFlare.Spawn(Player.GetSource_FromThis(), position, direction.SafeNormalize(Vector2.UnitX), Player.whoAmI,
            (int)kind + 1, boosted ? 0 : 1);
    }

    internal int RegisterRound(ulong tick, bool imprinted)
    {
        bool cold = !hasFired || tick - lastRound >= Rest;
        hasFired = true;
        lastRound = tick;
        rounds = cold ? 1 : Math.Min(rounds + 1, Burst + 2);
        // Stock copies also advance the same meter, so swapping copies cannot reset the furnace.
        if (!imprinted) return 0;
        return rounds <= Burst ? (rounds == 1 ? 2 : 1) : (rounds == Burst + 1 ? -2 : -1);
    }

    internal static int Apply(int damage, int phase) =>
        phase == 0 ? damage : Math.Max(1, (int)MathF.Round(damage * (phase > 0 ? 1.65f : .65f)));
}
