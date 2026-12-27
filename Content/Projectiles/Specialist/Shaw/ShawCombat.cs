using System;
using System.Collections.Generic;
using ArknightsMod.Content.Items.Weapons.Specialist.Shaw;
using ArknightsMod.Players;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.Specialist.Shaw;

internal static class ShawCombat
{
    internal static bool Spend(Player player, ShawAction action)
    {
        var skills = player.GetModPlayer<WeaponPlayer>();
        if (player.HeldItem.ModItem is not ShawAxe || !ShawAxe.Ready(player, skills) ||
            skills.Skill + 1 != (int)action) return false;

        skills.SkillTimer = 0;
        skills.SkillActive = true;
        skills.DelStockCount();
        SoundEngine.PlaySound(new SoundStyle("ArknightsMod/Sounds/SkillActive1") { Volume = .45f }, player.Center);
        return true;
    }

    internal static void Push(Projectile shot, NPC target, Vector2 direction, float strength)
    {
        if (Main.netMode == NetmodeID.MultiplayerClient && shot.owner != Main.myPlayer) return;
        PushTarget(target, direction, strength);
    }

    internal static void Push(Player owner, NPC target, Vector2 direction, float strength)
    {
        if (Main.netMode == NetmodeID.MultiplayerClient && owner.whoAmI != Main.myPlayer) return;
        PushTarget(target, direction, strength);
    }

    private static void PushTarget(NPC target, Vector2 direction, float strength)
    {
        float speed = Force(target) * strength;
        if (speed <= 0) return;
        target.velocity += Collision.TileCollision(target.position, direction * speed, target.width, target.height);
        target.netUpdate = true;
    }

    // Keep the visual release point unless starting there would skip a wall or a
    // contact-range enemy. Never use an enemy position to choose the shot angle.
    internal static Vector2 ClearMuzzle(Player owner, Vector2 muzzle)
    {
        Vector2 start = owner.MountedCenter;
        if (!float.IsFinite(muzzle.X) || !float.IsFinite(muzzle.Y) ||
            !Collision.CanHitLine(start, 1, 1, muzzle, 1, 1) ||
            // A clear point is not enough. A 14 px spell can start partly inside
            // the adjacent tile. Reserve space for the widest of these shots.
            Collision.SolidCollision(muzzle - new Vector2(8), 16, 16))
            return start;

        foreach (NPC npc in Main.ActiveNPCs)
        {
            if (!npc.CanBeChasedBy()) continue;
            float distance = 0;
            if (Collision.CheckAABBvLineCollision(npc.position, npc.Size, start, muzzle, 4, ref distance))
                return start;
        }
        return muzzle;
    }

    // Move the head only; never break the linkage of a segmented boss.
    private static float Force(NPC n)
    {
        if (!n.active || n.life <= 0 || (n.realLife >= 0 && n.realLife != n.whoAmI)) return 0f;
        if (n.boss) return 6f;
        return 16f * Math.Clamp(n.knockBackResist, 0f, 1f) * Math.Min(1f, 52f / Math.Max(n.width, n.height));
    }

    private static bool Line(Vector2 a, Vector2 b)
    {
        Vector2 d = b - a;
        int count = Math.Max(1, (int)MathF.Ceiling(d.Length() / 4f));
        for (int i = 1; i <= count; i++)
        {
            var p = a + d * (i / (float)count);
            if (Collision.SolidCollision(p - new Vector2(1, 1), 2, 2)) return false;
        }
        return true;
    }

    private static int Group(NPC n) => n.realLife >= 0 ? n.realLife : n.whoAmI;
    private static int[] Cap(List<(NPC N, float Rank)> options, int limit)
    {
        options.Sort((a, b) =>
        {
            int order = a.Rank.CompareTo(b.Rank);
            return order != 0 ? order : a.N.whoAmI.CompareTo(b.N.whoAmI);
        });
        var groups = new HashSet<int>();
        var indices = new List<int>();
        foreach (var x in options)
        {
            if (!groups.Add(Group(x.N))) continue;
            indices.Add(x.N.whoAmI);
            if (indices.Count >= limit) break;
        }
        return indices.ToArray();
    }

    internal static int[] Pick(Vector2 from, Vector2 axis, float reach, float width, int limit, bool groundOnly)
    {
        var options = new List<(NPC, float)>();
        foreach (var n in Main.ActiveNPCs)
        {
            if (!n.CanBeChasedBy() || (groundOnly && n.noGravity && !n.boss)) continue;
            Vector2 d = n.Center - from;
            float line = Vector2.Dot(d, axis), side = MathF.Abs(d.X * axis.Y - d.Y * axis.X);
            if (line < 0 || line > reach || side > width || !Line(from, n.Center)) continue;
            options.Add((n, d.LengthSquared()));
        }
        return Cap(options, limit);
    }

    internal static Vector2 WaterVelocity(Vector2 origin, Vector2 axis, ref Vector2 nozzle, Vector2 target, out int ticks)
    {
        // A point-blank target may be between the player and the nozzle.
        if (Vector2.Dot(target - nozzle, axis) <= 0f || !Line(nozzle, target)) nozzle = origin;
        Vector2 delta = target - nozzle;
        ticks = Math.Clamp((int)MathF.Ceiling(delta.Length() / 13f), 2, 18);
        return delta / ticks - new Vector2(0, .08f * (ticks + 1));
    }

    internal static NPC WaterContact(Projectile shot)
    {
        // The chosen enemy sets the arc. Only a ground target actually crossing the step can trigger splash.
        Vector2 start = shot.Center, end = start + shot.velocity;
        float best = float.PositiveInfinity;
        NPC found = null;
        foreach (NPC n in Main.ActiveNPCs)
        {
            if ((n.noGravity && !n.boss) || !n.CanBeChasedBy()) continue;
            float along = 0f;
            if (!shot.Hitbox.Intersects(n.Hitbox) &&
                !Collision.CheckAABBvLineCollision(n.position, n.Size, start, end, shot.width, ref along)) continue;
            if (along >= best || !Line(start, n.Center)) continue;
            found = n;
            best = along;
        }
        return found;
    }

    internal static int[] Splash(Vector2 at, int primary, int limit)
    {
        var options = new List<(NPC, float)>();
        foreach (var n in Main.ActiveNPCs)
        {
            if (!n.CanBeChasedBy()) continue;
            float ds = Vector2.DistanceSquared(at, n.Center);
            if (ds > 64 * 64 || !Line(at, n.Center)) continue;
            options.Add((n, n.whoAmI == primary ? -1 : ds));
        }
        return Cap(options, limit);
    }

    internal static void Hit(Projectile source, int id, int percent)
    {
        var n = Main.npc[id];
        int dmg = (int)Math.Clamp((long)source.damage * percent / 100, 1, int.MaxValue);
        int i = Projectile.NewProjectile(source.GetSource_FromThis(), n.Center, Vector2.Zero,
            ModContent.ProjectileType<ShawImpact>(), dmg, percent == 100 ? source.knockBack : 0f, source.owner, id + 1, percent, source.ai[2]);
        if ((uint)i < Main.maxProjectiles) Main.projectile[i].Damage();
    }
}
