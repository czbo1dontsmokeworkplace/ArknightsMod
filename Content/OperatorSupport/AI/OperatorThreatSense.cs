using System;
using ArknightsMod.Content.Items.Weapons.Caster.Mostima;
using ArknightsMod.Content.Items.Weapons.Caster.Steward;
using ArknightsMod.Content.Items.Weapons.Charged;
using ArknightsMod.Content.Items.Weapons.Supporter.Tragodia;
using ArknightsMod.Players;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;

namespace ArknightsMod.Content.OperatorSupport;

// Read the live NPC list, like More AI Player, independently of the terrain.
// One cached pass per owner; the encounter still has a local leash, not a global hunt.
internal sealed class OperatorThreatSense : ModPlayer
{
    internal const float CaveRange = 2080f, SurfaceRange = 1520f;
    private ulong nextScan;
    private Vector2 previousOwner;
    private NPC watched;

    private static bool Alive(NPC n) => n is { active: true, friendly: false, dontTakeDamage: false } &&
        n.CanBeChasedBy();

    internal NPC Watch()
    {
        if (!Player.active || Player.dead) return watched = null;
        float radius = Player.ZoneDirtLayerHeight || Player.ZoneRockLayerHeight || Player.ZoneUnderworldHeight
            ? CaveRange : SurfaceRange;
        radius = MathF.Max(radius, OperatorTargeting.ViewRadius());
        ulong now = Main.GameUpdateCount;
        bool valid = Alive(watched) && Vector2.DistanceSquared(watched.Center, Player.Center) <= radius * radius;
        if (now < nextScan && Vector2.DistanceSquared(previousOwner, Player.Center) < 120f * 120f &&
            (valid || watched == null)) return valid ? watched : null;
        previousOwner = Player.Center;
        nextScan = now + 8;
        NPC best = null;
        float bestScore = float.MaxValue;
        foreach (NPC npc in Main.ActiveNPCs)
        {
            if (!Alive(npc)) continue;
            Vector2 delta = npc.Center - Player.Center;
            float distance = delta.Length();
            if (distance > radius) continue;
            Vector2 relative = npc.velocity - Player.velocity;
            float closing = distance > 1f ? -Vector2.Dot(delta, relative) / distance : 0f;
            // A far, stationary mob is not an imminent threat. An approaching mob, burrower,
            // or marked/boss NPC can put the squad on alert well before an attack is possible.
            bool marked = Player.MinionAttackTargetNPC == npc.whoAmI;
            if (distance > 410f && !marked && !OperatorTargeting.Boss(npc))
            {
                if (closing < .9f) continue;
                float time = Math.Clamp(-Vector2.Dot(delta, relative) / Math.Max(1f, relative.LengthSquared()), 0f, 205f);
                if ((delta + relative * time).LengthSquared() > 575f * 575f) continue;
            }
            float score = distance - Math.Clamp(closing, 0f, 21f) * 34f -
                (OperatorTargeting.Boss(npc) ? 235f : 0f) - (marked ? 390f : 0f) - (ReferenceEquals(npc, watched) ? 36f : 0f);
            if (score < bestScore) { bestScore = score; best = npc; }
        }
        return watched = best;
    }
}

internal static class OperatorWeaponTerrain
{
    // Deliberately do not infer this from tileCollide on a holdout, a tracer, or an
    // explosion: native projectiles often perform their own collision test.
    internal static float WallRange(Item item) => item.ModItem switch
    {
        StewardStaff => 740f, // native StewardProj travels through solid tiles
        MostimaStaff => 1000f, // focus spawns its native attack at the cursor (native target cap)
        Tragodia => 1100f, // native cursor attack and its own target reacquisition
        _ => 0f
    };

    internal static bool AmbrielWallSkill(Item item) => item.ModItem is AmbrielRifle;
    internal static bool WallSkillPlanned(Player owner, int id, Item item) =>
        AmbrielWallSkill(item) && OperatorSkillSettings.Preference(owner, id) == 2;
    internal static bool WallChargeActive(Player fighter, Item item) =>
        AmbrielWallSkill(item) && ChargedOperatorPlayer.ActiveSkill(fighter) == 2;
    internal const float AmbrielWallReach = 1630f; // below the real 3200px skill beam, still inside the formation's leash
}

