using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace ArknightsMod.Content.OperatorSupport;

/// <summary>One persisted order and one player-intent signal for the entire deployment.</summary>
public sealed class OperatorAttackOrderPlayer : ModPlayer
{
    private const int HitFocusTicks = 42;
    private const int CursorCandidates = 4;
    private const float AimRadius = 78f;
    private readonly HashSet<int> overrideIds = new();
    private readonly int[] aimIndices = new int[CursorCandidates];
    private readonly float[] aimScores = new float[CursorCandidates];
    private int hitIndex = -1, hitType, aimCount;
    private ulong hitTick, aimTick = ulong.MaxValue;
    private Vector2 priorAim;

    internal bool DirectAttack { get; private set; } = true;
    internal bool HasOverrides => overrideIds.Count != 0;
    internal bool DirectAttackFor(int operatorId) => DirectAttack != overrideIds.Contains(operatorId);

    internal void SetDirectAttack(bool direct)
    {
        DirectAttack = direct;
        overrideIds.Clear();
    }

    internal void SetDirectAttack(int operatorId, bool direct)
    {
        if (operatorId <= 0) return;
        if (direct == DirectAttack) overrideIds.Remove(operatorId);
        else overrideIds.Add(operatorId);
    }

    internal bool AllowsAttackFor(int operatorId) => OperatorTactics.IsDefender(operatorId)
        ? OperatorTactics.Preference(Player, operatorId) == OperatorTactic.DefenderAttack
        : AllowsSentryAttack(operatorId);
    internal bool AllowsSentryAttack(int operatorId) => DirectAttackFor(operatorId) || IsIssuingAttack;
    internal bool AllowsAttack => DirectAttack || IsIssuingAttack;

    internal static bool IsAttackItem(Item item) =>
        item is { IsAir: false, damage: > 0, useStyle: > 0, pick: 0, axe: 0, hammer: 0 }
        && item.createTile < 0 && item.createWall < 0 && item.ModItem is not AdvancedOperatorDispatcher;

    private bool IsIssuingAttack =>
        Player.whoAmI == Main.myPlayer && !Player.dead && !Player.noItems && !Player.CCed
        && !Player.mouseInterface && !Main.playerInventory && !Main.mapFullscreen
        && !Main.drawingPlayerChat && !Main.blockInput && !Main.gameMenu
        && IsAttackItem(Player.HeldItem)
        && (Player.controlUseItem || Player.ItemAnimationActive
            || Player.controlUseTile && Player.altFunctionUse == 2);

    public override void SaveData(TagCompound tag)
    {
        if (!DirectAttack) tag["operatorCommandAttack"] = true;
        if (HasOverrides) tag["operatorAttackOverrides"] = new List<int>(overrideIds);
    }

    public override void LoadData(TagCompound tag)
    {
        DirectAttack = !tag.GetBool("operatorCommandAttack");
        overrideIds.Clear();
        foreach (int id in tag.GetList<int>("operatorAttackOverrides"))
            if (id > 0) overrideIds.Add(id);
    }

    public override void OnEnterWorld()
    {
        hitIndex = -1;
        aimCount = 0;
        aimTick = ulong.MaxValue;
    }

    public override void OnHitNPCWithItem(Item item, NPC target, NPC.HitInfo hit, int damageDone)
    {
        if (IsAttackItem(item)) RememberHit(target, damageDone);
    }

    public override void OnHitNPCWithProj(Projectile proj, NPC target, NPC.HitInfo hit, int damageDone)
    {
        // Minions and the virtual operators' own attacks must not manufacture player commands.
        if (proj.owner == Player.whoAmI && !OperatorWeaponRuntime.IsWeaponProjectile(proj)
            && !proj.minion && !proj.sentry && !proj.DamageType.CountsAsClass(DamageClass.Summon))
            RememberHit(target, damageDone);
    }

    private void RememberHit(NPC target, int damageDone)
    {
        if (damageDone <= 0 || Player.whoAmI != Main.myPlayer || OperatorWeaponRuntime.IsSurrogate(Player)
            || !FieldOperator.IsHostile(target))
            return;
        hitIndex = target.whoAmI;
        hitType = target.type;
        hitTick = Main.GameUpdateCount;
    }

    internal NPC PreferredTarget(Func<NPC, bool> usable)
    {
        if (Player.whoAmI != Main.myPlayer) return null;
        if ((uint)hitIndex < Main.maxNPCs && Main.GameUpdateCount - hitTick <= HitFocusTicks
            && Main.npc[hitIndex] is { active: true } hitNpc && hitNpc.type == hitType && usable(hitNpc))
            return hitNpc;

        if (!IsIssuingAttack) return null;
        Vector2 cursor = Main.MouseWorld;
        ulong now = Main.GameUpdateCount;
        if (aimTick != now && (aimTick == ulong.MaxValue || now - aimTick >= 4
            || Vector2.DistanceSquared(cursor, priorAim) >= 24f * 24f))
        {
            aimTick = now;
            priorAim = cursor;
            aimCount = 0;
            foreach (var npc in Main.ActiveNPCs)
            {
                if (!FieldOperator.IsHostile(npc)) continue;
                Rectangle box = npc.Hitbox;
                Vector2 closest = new(MathHelper.Clamp(cursor.X, box.Left, box.Right),
                    MathHelper.Clamp(cursor.Y, box.Top, box.Bottom));
                float distance = Vector2.DistanceSquared(closest, cursor);
                if (distance > AimRadius * AimRadius) continue;
                // Center proximity breaks ties among overlapping boxes without treating large bosses as hard to aim at.
                float score = distance + Math.Min(36f, Vector2.DistanceSquared(npc.Center, cursor) * .01f);
                if (aimCount == CursorCandidates && score >= aimScores[CursorCandidates - 1]) continue;
                int i = Math.Min(aimCount, CursorCandidates - 1);
                while (i > 0 && score < aimScores[i - 1])
                {
                    aimIndices[i] = aimIndices[i - 1];
                    aimScores[i] = aimScores[i - 1];
                    i--;
                }
                aimIndices[i] = npc.whoAmI;
                aimScores[i] = score;
                aimCount = Math.Min(aimCount + 1, CursorCandidates);
            }
        }
        for (int i = 0; i < aimCount; i++)
            if (Main.npc[aimIndices[i]] is { active: true } aimed && usable(aimed))
                return aimed;
        return null;
    }
}
