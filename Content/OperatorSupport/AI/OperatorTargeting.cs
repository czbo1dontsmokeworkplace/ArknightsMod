
using System;
using ArknightsMod.Content.Items.Weapons.BlastCasters;
using ArknightsMod.Content.Items.Weapons.Guard.Blaze;
using ArknightsMod.Content.Items.Weapons.Guard.Gavial;
using ArknightsMod.Content.Items.Weapons.Guard.Specter;
using ArknightsMod.Content.Projectiles.Sniper.Artillery;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using SiegeBoss = ArknightsMod.Content.NPCs.Enemy.MaterialistAntagonizer.MaterialistAntagonizer;

namespace ArknightsMod.Content.OperatorSupport;

internal static class OperatorTargeting
{
    internal static float ViewRadius(Vector2 screen, Vector2 zoom) =>
        .7f * MathF.Max(screen.X / MathF.Max(.25f, zoom.X), screen.Y / MathF.Max(.25f, zoom.Y));

    internal static float ViewRadius() => Main.dedServ
        ? ViewRadius(new(1920, 1080), Vector2.One)
        : ViewRadius(new(Main.screenWidth, Main.screenHeight), Main.GameViewMatrix.Zoom);

    internal static bool IsSaw(Item item) => item.ModItem is BlazeGreatsword or SpecterBoneSaw or GavialChainsaw;

    internal static bool Boss(NPC npc)
    {
        if (npc is not { active: true }) return false;
        if (BossBody(npc)) return true;
        return (uint)npc.realLife < Main.maxNPCs && npc.realLife != npc.whoAmI &&
            Main.npc[npc.realLife] is { active: true } root && BossBody(root);
    }

    private static bool BossBody(NPC npc) => npc.boss || npc.BossBar != null ||
        ((uint)npc.type < NPCID.Sets.ShouldBeCountedAsBoss.Length && NPCID.Sets.ShouldBeCountedAsBoss[npc.type]) ||
        npc.type is NPCID.DungeonGuardian or NPCID.MourningWood or NPCID.Pumpking or NPCID.Everscream or NPCID.SantaNK1 or NPCID.IceQueen;

    internal static bool HardTarget(NPC npc, int weaponDamage)
    {
        if (npc.type == NPCID.DungeonGuardian || npc.defense >= Math.Max(80, weaponDamage * 1.65f) ||
            npc.ModNPC is SiegeBoss { DeploymentProtection: true }) return true;

        // Use the optional mod's own DR query; don't invoke incoming-hit hooks merely to score a target.
        if (ModLoader.TryGetMod("CalamityMod", out var calamity))
        {
            object dr = calamity.Call("GetDamageReduction", npc);
            return dr is float f && f >= .82f || dr is double d && d >= .82;
        }
        return false;
    }

    // Invulnerable targets never fire. Armor/DR only affects selection; the last
    // damageable opponent is always eligible.
    internal const int PursuitTier = 4;
    internal static int Tier(bool boss, bool hard, bool guardian, bool otherBoss, bool ready) =>
        guardian && otherBoss ? int.MaxValue : (ready ? 0 : PursuitTier) + (hard ? 2 : 0) + (boss ? 0 : 1);

    // Scores within the same eligibility tier are expressed in pixels. A fast fly-by that
    // misses the player should not outrank an enemy actually closing on the formation.
    internal static float ThreatDiscount(Vector2 offset, Vector2 relative, float radius, int damage)
    {
        if (damage <= 0) return 0f;
        float speedSq = relative.LengthSquared();
        float time = speedSq > .01f ? Math.Clamp(-Vector2.Dot(offset, relative) / speedSq, 0f, 24f) : 0f;
        float gap = Math.Max(0f, (offset + relative * time).Length() - radius);
        float urgency = Math.Clamp(1f - gap / 180f, 0f, 1f) * (1f - time / 32f);
        return Math.Min(120f, damage * .8f) + urgency * (180f + Math.Min(180f, damage * 1.5f));
    }

    internal static float Score(Vector2 origin, Player owner, NPC npc, bool sentry)
    {
        float distance = MathF.Sqrt(HitboxGap(origin, npc));
        float radius = Math.Min(npc.width, npc.height) * .5f + 14f;
        float danger = ThreatDiscount(npc.Center - origin, npc.velocity, radius, npc.damage);
        if (!sentry)
            danger = Math.Max(danger, ThreatDiscount(npc.Center - owner.Center,
                npc.velocity - owner.velocity, radius, npc.damage));
        return distance - danger;
    }

    internal static float HitboxGap(Vector2 from, NPC npc) =>
        Vector2.DistanceSquared(from, OperatorAim.Contact(from, npc));

    internal static int BlastGroup(NPC target)
    {
        int count = 0;
        Vector2 impact = OperatorAim.Advance(target.Center, target.velocity, 8f, 112f);
        foreach (NPC nearby in Main.ActiveNPCs)
        {
            if (nearby == target || !FieldOperator.IsHostile(nearby)) continue;
            // Treat worm segments as one enemy, not an artificial cluster.
            if (Root(nearby) == Root(target)) continue;
            Vector2 projected = OperatorAim.Advance(nearby.Center, nearby.velocity, 8f, 112f);
            if (Vector2.DistanceSquared(impact, projected) > ArtilleryBlast.Radius * ArtilleryBlast.Radius * .72f) continue;
            if (++count == 5) break;
        }
        return count;
    }

    internal static int Root(NPC npc) => npc.realLife >= 0 ? npc.realLife : npc.whoAmI;

    internal static Vector2 FlamePosition(Projectile actor, Player owner, NPC target, float reach)
    {
        int side = actor.Center.X < target.Center.X ? -1 : 1;
        Vector2 line = OperatorAim.Advance(target.Center, target.velocity, 5f, 70f);
        Vector2 best = actor.Center;
        float bestScore = float.NegativeInfinity;
        float hold = Math.Clamp(reach * .50f, 110f, 310f);
        float leash = Math.Min(ViewRadius() + 160f, 1400f);
        void Try(Vector2 point, float bonus)
        {
            if (Vector2.DistanceSquared(point, owner.Center) > leash * leash ||
                Vector2.DistanceSquared(point, line) > reach * reach * .91f ||
                !OperatorTerrain.Clear(point - actor.Size * .5f, actor.width, actor.height) ||
                !OperatorAim.TryVisiblePoint(point, target, out _)) return;
            Vector2 ray = (line - point).SafeNormalize(Vector2.UnitX);
            int aligned = 0;
            foreach (NPC nearby in Main.ActiveNPCs)
            {
                if (nearby == target || !FieldOperator.IsHostile(nearby) || Root(nearby) == Root(target)) continue;
                Vector2 delta = nearby.Center - point;
                float forward = Vector2.Dot(delta, ray);
                if (forward <= 0 || forward > reach || MathF.Abs(delta.X * ray.Y - delta.Y * ray.X) >
                    Math.Clamp(Math.Min(nearby.width, nearby.height) * .5f + 20f, 24f, 56f) ||
                    !Collision.CanHitLine(point, 2, 2, nearby.Center, 2, 2)) continue;
                if (++aligned >= 4) break;
            }
            float score = aligned * 48f + bonus - MathF.Abs(line.Y - point.Y) * .85f
                - Vector2.Distance(point, actor.Center) * .17f;
            if (score > bestScore) { bestScore = score; best = point; }
        }
        Try(actor.Center, 15f);
        Try(line + new Vector2(side * hold, 0f), 5f);
        Try(line + new Vector2(side * hold * .62f, 0f), 1f);
        Try(line - new Vector2(side * hold, 0f), -8f);
        Try(line + new Vector2(side * hold, -60f * owner.gravDir), 0f);
        if (float.IsNegativeInfinity(bestScore)) return line + new Vector2(side * hold * .64f, 0f);
        return best;
    }
}

