using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Astrology;

public sealed partial class AstesiaObserver
{
    private readonly List<int> formation = new();
    private uint formationTick = uint.MaxValue;

    internal Vector2 SentrySeat(Projectile sentry)
    {
        if (formationTick != Main.GameUpdateCount)
        {
            formationTick = Main.GameUpdateCount;
            formation.Clear();
            foreach (Projectile p in Main.ActiveProjectiles)
                if (p.owner == Player.whoAmI && AstesiaSentries.Turret(p)) formation.Add(p.identity);
            // Owner identity stays the same across peers even if array indices differ.
            formation.Sort();
        }
        int index = formation.BinarySearch(sentry.identity);
        if (index < 0) { index = ~index; formation.Insert(index, sentry.identity); }
        int row = index / 6;
        int count = Math.Min(formation.Count - row * 6, 6);
        float x = (index % 6 - (count - 1) * .5f) * 54;
        return Player.MountedCenter + new Vector2(x, (-58f - row * 54f - .002f * x * x) * Player.gravDir);
    }
}

// Leave the original weapon AI, firing cadence, sentry count and lifetime intact.
// After it has fired, move the platform, not the minion or the shots it fired.
public sealed class AstesiaSentries : GlobalProjectile
{
    public override bool InstancePerEntity => true;
    private bool following, originalCollision;
    internal static bool Turret(Projectile p) => p.sentry && !p.hostile && !p.minion && (uint)p.owner < Main.maxPlayers;
    public override bool AppliesToEntity(Projectile entity, bool lateInstantiation) => lateInstantiation && entity.sentry;

    public override void PostAI(Projectile projectile)
    {
        if (!Turret(projectile) || !Main.player[projectile.owner].TryGetModPlayer<AstesiaObserver>(out var owner)
            || !owner.Knows(StarPath.Summon, 5))
        {
            if (following)
            {
                projectile.tileCollide = originalCollision;
                following = false;
                if (projectile.owner == Main.myPlayer) projectile.netUpdate = true;
            }
            return;
        }
        bool acquired = !following;
        if (acquired)
        {
            originalCollision = projectile.tileCollide;
            following = true;
        }
        Vector2 goal = owner.SentrySeat(projectile);
        float distance = Vector2.DistanceSquared(goal, projectile.Center);
        projectile.tileCollide = false;
        projectile.velocity = Vector2.Zero;
        bool warp = distance > 640f * 640f;
        projectile.Center = warp || distance < .25f ? goal : Vector2.Lerp(projectile.Center, goal, .27f);
        if ((warp || acquired) && projectile.owner == Main.myPlayer) projectile.netUpdate = true;
        if (!Main.dedServ && projectile.numUpdates == 0 && (Main.GameUpdateCount + projectile.identity) % 6 == 0)
        {
            float angle = Main.GameUpdateCount * .08f + projectile.identity;
            Vector2 orbit = new(MathF.Cos(angle) * 19, MathF.Sin(angle) * 5);
            var d = Dust.NewDustPerfect(projectile.Bottom + orbit, Terraria.ID.DustID.TintableDustLighted,
                Vector2.Zero, 65, AstesiaChart.Hue(StarPath.Summon), .9f);
            d.noGravity = true;
        }
    }
}
