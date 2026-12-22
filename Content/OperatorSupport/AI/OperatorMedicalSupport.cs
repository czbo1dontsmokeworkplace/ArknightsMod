using System;
using ArknightsMod.Content.Items.Weapons.Medic;
using ArknightsMod.Content.Items.Weapons.Medic.ReedFlameShadow;
using ArknightsMod.Content.Projectiles.Medic.ReedFlameShadow;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.OperatorSupport;

internal static class OperatorMedicalSupport
{
    private const float CastRange = 560f;

    internal static bool TryGetFieldOwner(Player fighter, out Player owner)
    {
        owner = null;
        return OperatorWeaponRuntime.IsSurrogate(fighter) &&
            OperatorWeaponRuntime.TryGetOwner(fighter.whoAmI, out owner);
    }

    internal static Player SelfRecipient(Player fighter) =>
        TryGetFieldOwner(fighter, out Player owner) ? owner : fighter;

    internal static bool CanRecover(Player patient) =>
        patient is { active: true, dead: false, statLife: > 0 } && patient.statLife < patient.statLifeMax2 &&
        !patient.GetModPlayer<global::ArknightsMod.Players.IncomingHealingPlayer>().HealingBlocked;

    // One pass through the real player's existing incoming healing hook. Keep its visual local,
    // even though the native action is temporarily executing under the surrogate's player index.
    internal static int HealFieldOwner(Player owner, int requested)
    {
        if (requested <= 0 || !CanRecover(owner)) return 0;
        int before = owner.statLife, local = Main.myPlayer;
        try
        {
            Main.myPlayer = owner.whoAmI;
            owner.Heal(Math.Min(requested, owner.statLifeMax2 - before));
        }
        finally { Main.myPlayer = local; }
        return Math.Max(0, owner.statLife - before);
    }

    internal static void RestoreFieldOwner(Player owner, int targetLife)
    {
        if (!CanRecover(owner) || targetLife <= owner.statLife) return;
        owner.GetModPlayer<global::ArknightsMod.Players.IncomingHealingPlayer>().RestoreLife(targetLife);
    }

    // Terraria's positive regeneration uses 120 accumulated units per restored point.
    // Only accumulate the active weapon's own contribution, never the surrogate's base regen.
    internal static void TickFieldRegeneration(Player fighter, int rate, ref int units)
    {
        if (rate <= 0 || !TryGetFieldOwner(fighter, out Player owner) || !CanRecover(owner))
        {
            units = 0;
            return;
        }
        units += rate;
        int heal = units / 120;
        units %= 120;
        if (heal > 0) RestoreFieldOwner(owner, owner.statLife + heal);
    }

    internal static bool IsImmediateRecoverySkill(Item weapon, int skill) =>
        weapon.ModItem?.Name == "CardiWeapon" || (weapon.ModItem?.Name == "MataimaruGlaive" && skill == 0);

    internal static bool IsDedicatedMedic(Item item) => item.ModItem is MedicWeapon;

    internal static bool Supports(int id) => OperatorCatalog.TryGet(id, out var profile)
        && ItemLoader.GetItem(profile.WeaponType) is MedicWeapon or ReedFlameShadowStaff;

    private static bool Alive(Player p) => p is { active: true, dead: false, statLife: > 0 };

    internal static bool SameSide(Player owner, Player patient) => ReferenceEquals(owner, patient)
        || owner.team != 0 && owner.team == patient.team;

    private static bool PvpOpponent(Player owner, Player patient) =>
        owner.hostile && patient.hostile && !SameSide(owner, patient);

    internal static bool IsPatient(Player owner, Player patient, OperatorMedicPolicy policy)
    {
        if (!Alive(owner) || !Alive(patient) || OperatorWeaponRuntime.IsSurrogate(patient)) return false;
        if (ReferenceEquals(owner, patient)) return true;
        // Single-player teammates are synthetic. A coincident team colour or PvP setting
        // must not make a hunter, hostile phantom or unselected companion eligible.
        if (Main.netMode == NetmodeID.SinglePlayer)
            return policy.HealCompanions && PhantomLink.IsFriendlyCompanion(owner, patient);
        return SameSide(owner, patient) || policy.HealEnemies && PvpOpponent(owner, patient);
    }

    internal static bool IsTownPatient(NPC npc) =>
        npc is { active: true, townNPC: true, friendly: true, life: > 0 } && npc.life < npc.lifeMax;

    internal static int HealTown(Player healer, NPC npc, int amount)
    {
        if (Main.netMode == NetmodeID.MultiplayerClient || !TryGetFieldOwner(healer, out var owner) || !Alive(owner)
            || !Supports(OperatorWeaponRuntime.ProfileIdFor(healer))
            || !OperatorMedicSettings.Get(owner, OperatorWeaponRuntime.ProfileIdFor(healer)).HealTown
            || !IsTownPatient(npc) || amount <= 0) return 0;
        amount = Math.Min(amount, npc.lifeMax - npc.life);
        npc.life += amount;
        if (!Main.dedServ) npc.HealEffect(amount);
        if (Main.netMode == NetmodeID.Server) npc.netUpdate = true;
        return amount;
    }

    internal static Entity FindPatient(Player owner, Vector2 origin, Item held, int operatorId)
    {
        var policy = OperatorMedicSettings.Get(owner, operatorId);
        MedicProfile profile = (held.ModItem as MedicWeapon)?.Profile;
        bool Reachable(Entity p)
        {
            if (Vector2.DistanceSquared(origin, p.Center) > CastRange * CastRange) return false;
            if (profile?.Branch == MedicBranch.MultiTarget)
                return TryGroundPoint(p, profile.FieldRadius, out _);
            return profile?.Branch is MedicBranch.Chain or MedicBranch.Therapist
                || Collision.CanHitLine(origin, 1, 1, p.Center, 1, 1);
        }
        bool Candidate(Player p) => IsPatient(owner, p, policy) && CanRecover(p) && Reachable(p);
        bool inSolo = Main.netMode == NetmodeID.SinglePlayer;
        bool includeCompanions = PhantomLink.Enabled && policy.HealCompanions;
        bool selfFirst = !policy.LowestLife || inSolo && !includeCompanions;
        if (selfFirst && Candidate(owner)) return owner;

        Entity best = null;
        int tier = int.MaxValue;
        float bestLife = float.PositiveInfinity, bestDistance = float.PositiveInfinity;
        void Consider(Entity patient, int priority, float life)
        {
            float distance = Vector2.DistanceSquared(origin, patient.Center);
            if (priority > tier || priority == tier &&
                (life > bestLife || life == bestLife && distance >= bestDistance)) return;
            best = patient;
            tier = priority;
            bestLife = life;
            bestDistance = distance;
        }

        if (!inSolo || includeCompanions)
            foreach (Player p in Main.ActivePlayers)
                if (Candidate(p))
                    Consider(p, inSolo || SameSide(owner, p) ? 0 : 2, p.statLife / (float)p.statLifeMax2);
        if (policy.HealTown)
            foreach (NPC npc in Main.ActiveNPCs)
                if (IsTownPatient(npc) && Reachable(npc))
                    Consider(npc, 1, npc.life / (float)npc.lifeMax);
        return best;
    }

    internal static bool TryGroundPoint(Entity patient, float fieldRadius, out Vector2 center)
    {
        center = default;
        if (patient == null || fieldRadius <= 0 || !float.IsFinite(patient.Bottom.Y)) return false;
        // Drop down in world space so the effect rests on a real tile or platform.
        // Inverted or airborne players still need an actual floor inside the healing radius.
        Vector2 at = patient.Bottom - new Vector2(2f, 5f);
        if (at.X < 32 || at.Y < 32 || at.X >= (Main.maxTilesX - 2) * 16f) return false;
        for (int depth = 0; depth < fieldRadius; depth += 8)
        {
            if (at.Y >= (Main.maxTilesY - 2) * 16f) return false;
            Vector2 descent = Collision.TileCollision(at, new Vector2(0f, 8f), 4, 4);
            if (descent.Y < 7.99f)
            {
                center = at + new Vector2(2f, descent.Y + 2f);
                return Vector2.DistanceSquared(center, patient.Center) <= fieldRadius * fieldRadius;
            }
            at += new Vector2(0f, 8f);
        }
        return false;
    }

    internal static void HealFromReedFlame(Projectile projectile, NPC target, Player owner, int damageDone)
    {
        // Reed's offensive Arts keep their original damage and aiming. For a deployed Reed,
        // only a direct flame hitting a real foe can grant the supporting heal, never its
        // lingering marks, secondary bursts, or unrelated player projectiles.
        if (damageDone <= 0 || target.friendly || projectile.ModProjectile is not ReedFlameShadowFlame)
            return;
        Player medic = Main.player[projectile.owner];
        if (medic.HeldItem.ModItem is not ReedFlameShadowStaff) return;
        Entity patient = FindPatient(owner, target.Center, medic.HeldItem, OperatorWeaponRuntime.ProfileIdFor(medic));
        int amount = Math.Clamp(damageDone / 12, 2, 8);
        if (patient is Player teammate) MedicHealingNet.Heal(medic, teammate, amount, 32);
        else if (patient is NPC villager) HealTown(medic, villager, amount);
    }

    internal static int HealVampiricOwner(Player owner, int amount)
    {
        if (Main.netMode != NetmodeID.SinglePlayer || owner is not { active: true, dead: false, statLife: > 0 }
            || owner.moonLeech) return 0;
        int actual = Math.Min(amount, owner.statLifeMax2 - owner.statLife);
        if (actual <= 0) return 0;
        // Preserve anti-heal mechanics but do not amplify the 50% transfer with armor.
        var incoming = owner.GetModPlayer<global::ArknightsMod.Players.IncomingHealingPlayer>();
        if (incoming.HealingBlocked) return 0;
        incoming.HealFinal(actual);
        return actual;
    }
}
