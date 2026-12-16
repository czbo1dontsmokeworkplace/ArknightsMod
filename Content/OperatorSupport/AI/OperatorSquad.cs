using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.OperatorSupport;

/// <summary>Reconciles equipped plans once per player tick. Combat deployment uses singleplayer-only native weapon actors.</summary>
public sealed class OperatorSquad : ModPlayer
{
    private readonly int[] desired = new int[OperatorDispatcher.SlotCount];
    private int count;
    private ulong seen;

    public static void SetDesired(Player player, IReadOnlyList<int> ids)
    {
        if (!OperatorWeaponRuntime.Available) return;
        var self = player.GetModPlayer<OperatorSquad>();
        self.seen = Main.GameUpdateCount;
        self.count = 0;
        if (player.dead || ids == null) return;
        for (int i = 0; i < ids.Count && self.count < self.desired.Length; i++)
        {
            int id = ids[i];
            if (!OperatorCatalog.TryGet(id, out OperatorProfile profile)) continue;
            // Keep the stored terminal plan intact: only the actor already on the landship
            // is skipped. The squad automatically re-forms when the traveller returns.
            if (RhodesIslandShip.AboardLandship && RhodesHomeCrew.IsPresent(id)) continue;
            bool duplicate = false;
            for (int j = 0; j < self.count; j++)
                if (OperatorCatalog.TryGet(self.desired[j], out OperatorProfile prior) && prior.Identity == profile.Identity)
                { duplicate = true; break; }
            if (!duplicate) self.desired[self.count++] = id;
        }
    }

    public static void Clear(Player player) => SetDesired(player, Array.Empty<int>());

    private sealed class RuntimeEntry
    {
        internal int Slot = -1;
        internal int Retry;
        internal int LastFormation = -1;
    }
    private readonly Dictionary<int, RuntimeEntry> states = new();

    public override void PostUpdate()
    {
        if (!OperatorWeaponRuntime.Available) return;
        int freshCount = seen == Main.GameUpdateCount && Player.active && !Player.dead ? count : 0;
        foreach (var pair in states)
        {
            RuntimeEntry e = pair.Value;
            if (e.Retry > 0) e.Retry--;
            if (e.Slot < 0) continue;
            bool keep = false;
            for (int i = 0; i < freshCount; i++) if (desired[i] == pair.Key) { keep = true; break; }
            if (!TryGetProjectile(pair.Key, e.Slot, out var actor)) { e.Slot = -1; continue; }
            if (!keep)
            {
                actor.BeginWithdrawal();
            }
        }
        for (int order = 0; order < freshCount; order++)
        {
            int id = desired[order];
            if (!states.TryGetValue(id, out RuntimeEntry e)) states[id] = e = new RuntimeEntry();
            if (TryGetProjectile(id, e.Slot, out var active))
            {
                if (active.IsDeparting) continue; // Finish withdrawal before spawning a replacement.
                if (e.LastFormation != order)
                {
                    active.Projectile.ai[1] = order;
                    active.Projectile.netUpdate = true;
                    e.LastFormation = order;
                }
                continue;
            }
            if (e.Retry > 0) continue;
            Vector2 spawn = Player.Center + new Vector2(-Player.direction * (30f + 17f * order), -8f);
            if (Collision.SolidCollision(spawn - new Vector2(10f,20f),20,38)) spawn = Player.Center;
            int index = Projectile.NewProjectile(Player.GetSource_Misc("OperatorDispatch"), spawn, Vector2.Zero,
                ModContent.ProjectileType<FieldOperator>(), 0, 0f, Player.whoAmI, id, order, -FieldOperator.ArrivalTicks);
            if ((uint)index < Main.maxProjectiles)
            {
                e.Slot = index;
                e.LastFormation = order;
                Main.projectile[index].netUpdate = true;
            }
            else e.Retry = 30;
        }
    }

    public override void Kill(double damage, int hitDirection, bool pvp, PlayerDeathReason damageSource)
        => WithdrawOnDeath();

    public override void UpdateDead() => WithdrawOnDeath();

    private void WithdrawOnDeath()
    {
        if (!OperatorWeaponRuntime.Available || OperatorWeaponRuntime.IsSurrogate(Player)) return;
        count = 0; // Require a fresh accessory update after respawn; retain the terminal's saved plan.
        foreach (var pair in states)
        {
            RuntimeEntry entry = pair.Value;
            entry.Retry = 0;
            if (TryGetProjectile(pair.Key, entry.Slot, out var actor))
                actor.BeginWithdrawal(); // Keep tracking until the animation ends, even on an immediate revive.
            else
                entry.Slot = -1;
        }
    }

    // Surrogates are usually dormant outside a narrow native weapon input scope. If another
    // native mechanic sees one inside that scope, still never treat it as a damageable player.
    public override bool ImmuneTo(PlayerDeathReason damageSource, int cooldownCounter, bool dodgeable)
        => OperatorWeaponRuntime.IsSurrogate(Player);
    public override bool CanBeHitByNPC(NPC npc, ref int cooldownSlot) => !OperatorWeaponRuntime.IsSurrogate(Player);
    public override bool CanBeHitByProjectile(Projectile proj) => !OperatorWeaponRuntime.IsSurrogate(Player);
    public override bool PreKill(double damage, int hitDirection, bool pvp, ref bool playSound, ref bool genGore,
        ref PlayerDeathReason damageSource) => !OperatorWeaponRuntime.IsSurrogate(Player);

    private bool TryGetProjectile(int id, int index, out FieldOperator field)
    {
        field = null;
        if ((uint)index >= Main.maxProjectiles) return false;
        var p = Main.projectile[index];
        if (!p.active || p.owner != Player.whoAmI || (int)p.ai[0] != id ||
            p.ModProjectile is not FieldOperator { Terminal: null } found) return false;
        field = found;
        return true;
    }

}
