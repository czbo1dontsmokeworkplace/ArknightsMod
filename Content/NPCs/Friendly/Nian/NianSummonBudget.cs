using System;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.NPCs.Friendly;

internal sealed class NianSummonBudget : ModSystem
{
    internal static bool Staff(Item item)
    {
        if (!item.CountsAsClass(DamageClass.Summon)
            || item.CountsAsClass(DamageClass.SummonMeleeSpeed) || item.shoot <= ProjectileID.None
            || ProjectileID.Sets.IsAWhip[item.shoot])
            return false;

        return ContentSamples.ProjectilesByType.TryGetValue(item.shoot, out Projectile sample)
            && (sample.minion || sample.sentry);
    }

    private static bool Imprinted(Item item) => item.TryGetGlobalItem(out ForgeImprint imprint)
        && imprint.Mode == ForgeKind.SmallWonders && NianForge.Supports(item, imprint.Mode);

    public override void Load()
    {
        On_Player.FreeUpPetsAndMinions += ReserveMinionSlots;
        On_Player.UpdateMaxTurrets += LimitSentries;
    }

    public override void Unload()
    {
        On_Player.FreeUpPetsAndMinions -= ReserveMinionSlots;
        On_Player.UpdateMaxTurrets -= LimitSentries;
    }

    private static void ReserveMinionSlots(On_Player.orig_FreeUpPetsAndMinions orig, Player player, Item staff)
    {
        if (player.whoAmI != Main.myPlayer || !Imprinted(staff))
        {
            orig(player, staff);
            return;
        }

        // Terraria makes room before the spawned projectile's minionSlots are applied.
        // Use its own staff-specific reservation; never replace modded multi-minion costs with .5.
        float full = ItemID.Sets.StaffMinionSlotsRequired[staff.type];
        try
        {
            ItemID.Sets.StaffMinionSlotsRequired[staff.type] = full * .5f;
            orig(player, staff);
        }
        finally
        {
            ItemID.Sets.StaffMinionSlotsRequired[staff.type] = full;
        }
    }

    private static void LimitSentries(On_Player.orig_UpdateMaxTurrets orig, Player player)
    {
        if (player.whoAmI != Main.myPlayer)
        {
            orig(player);
            return;
        }

        // Vanilla's sentry limit counts individual projectiles and has no fractional field.
        // Use half-slot integer units; keep vanilla's oldest-first replacement policy.
        int units = 0;
        bool anyMini = false;
        foreach (Projectile p in Main.ActiveProjectiles)
        {
            if (!p.sentry || p.owner != player.whoAmI) continue;
            bool mini = NianSmallSummon.IsReduced(p);
            anyMini |= mini;
            units += mini ? 1 : 2;
        }
        if (!anyMini)
        {
            orig(player);
            return;
        }

        int limit = Math.Max(0, player.maxTurrets) * 2;
        while (units > limit)
        {
            Projectile oldest = null;
            foreach (Projectile p in Main.ActiveProjectiles)
                if (p.sentry && p.owner == player.whoAmI && (oldest == null || p.timeLeft < oldest.timeLeft))
                    oldest = p;
            if (oldest == null) break;

            units -= NianSmallSummon.IsReduced(oldest) ? 1 : 2;
            oldest.Kill();
            if (oldest.active) break; // Do not loop on a third-party kill veto.
        }
    }
}
