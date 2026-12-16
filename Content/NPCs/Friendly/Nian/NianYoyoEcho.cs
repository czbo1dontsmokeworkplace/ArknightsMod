using System.IO;
using Terraria.ModLoader.IO;
using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.NPCs.Friendly;

/// <summary>Same-type yoyo echoes: keep the projectile's native/mod AI and hit callbacks.</summary>
public sealed class NianYoyoEcho : GlobalProjectile
{
    public override bool InstancePerEntity => true;
    private bool rangeLimited;
    private Vector2 viewMin, viewMax;
    private bool rootPending;
    private int rootIndex = -1;
    private int rootIdentity = -1;
    private int missingTicks;
    private int formationSlot;
    private int orbitTick;
    private byte childrenCreated;

    private static bool IsYoyo(Projectile projectile) => projectile.friendly && !projectile.hostile
        && projectile.aiStyle == ProjAIStyleID.Yoyo;

    public override void OnSpawn(Projectile projectile, IEntitySource source)
    {
        rangeLimited = rootPending = false;
        viewMin = viewMax = Vector2.Zero;
        rootIndex = rootIdentity = -1;
        missingTicks = orbitTick = 0;
        childrenCreated = 0;
        if (projectile.owner != Main.myPlayer || !IsYoyo(projectile)) return;

        if (source is EntitySource_Parent { Entity: Projectile parent }
            && parent.owner == projectile.owner && parent.type == projectile.type
            && parent.TryGetGlobalProjectile(out NianYoyoEcho root) && root.rootPending
            && root.childrenCreated is >= 1 and <= 3)
        {
            // The spawn loop's explicit source context distinguishes our echoes from native companions.
            if (source.Context != "NianTripleOrbit") return;
            rangeLimited = true;
            rootIndex = parent.whoAmI;
            rootIdentity = parent.identity;
            formationSlot = root.childrenCreated - 1;
            return;
        }

        if (source is not EntitySource_ItemUse use || projectile.owner != use.Player.whoAmI
            || !use.Item.TryGetGlobalItem(out ForgeImprint imprint)
            || imprint.Mode != ForgeKind.OrbitTrinity || !NianForge.Supports(use.Item, imprint.Mode))
            return;

        // Only one leader per deployment, even if a modded item shoots several yoyos on one use.
        rangeLimited = true;
        foreach (Projectile other in Main.ActiveProjectiles)
            if (other.whoAmI != projectile.whoAmI && other.owner == projectile.owner
                && other.TryGetGlobalProjectile(out NianYoyoEcho candidate) && candidate.rootPending)
                return;

        rootPending = true;
    }

    public override void SendExtraAI(Projectile projectile, BitWriter bits, BinaryWriter writer)
    {
        bits.WriteBit(rangeLimited);
        if (!rangeLimited) return;
        // Distances from the owner to the four visible edges, never the observer's screen.
        writer.Write((ushort)Math.Clamp(-viewMin.X, 0f, ushort.MaxValue));
        writer.Write((ushort)Math.Clamp(-viewMin.Y, 0f, ushort.MaxValue));
        writer.Write((ushort)Math.Clamp(viewMax.X, 0f, ushort.MaxValue));
        writer.Write((ushort)Math.Clamp(viewMax.Y, 0f, ushort.MaxValue));
        bits.WriteBit(rootIdentity >= 0);
        if (rootIdentity < 0) return;
        writer.Write(rootIdentity);
        writer.Write((byte)formationSlot);
        writer.Write((byte)orbitTick);
    }

    public override void ReceiveExtraAI(Projectile projectile, BitReader bits, BinaryReader reader)
    {
        if (!bits.ReadBit()) { rangeLimited = false; rootIndex = rootIdentity = -1; return; }
        rangeLimited = IsYoyo(projectile);
        viewMin = new Vector2(-reader.ReadUInt16(), -reader.ReadUInt16());
        viewMax = new Vector2(reader.ReadUInt16(), reader.ReadUInt16());
        if (!bits.ReadBit()) { rootIndex = rootIdentity = -1; return; }
        int identity = reader.ReadInt32();
        byte slot = reader.ReadByte();
        orbitTick = reader.ReadByte() % 60;
        if (!IsYoyo(projectile) || identity < 0 || identity == projectile.identity || slot >= 3) return;
        rootIdentity = identity;
        formationSlot = slot;
    }

    private bool Matches(Projectile leader, Projectile echo) => leader.active &&
        leader.identity == rootIdentity && leader.owner == echo.owner && leader.type == echo.type;

    public override bool PreAI(Projectile projectile)
    {
        if (rootIdentity < 0) return true;
        if (rootIndex >= 0 && Matches(Main.projectile[rootIndex], projectile)) return true;
        // whoAmI is local to each peer. A late join may receive an echo before its leader.
        rootIndex = -1;
        foreach (Projectile candidate in Main.ActiveProjectiles)
            if (Matches(candidate, projectile))
            {
                rootIndex = candidate.whoAmI;
                missingTicks = 0;
                return true;
            }
        if (projectile.owner == Main.myPlayer || ++missingTicks > 30) projectile.Kill();
        return false;
    }

    public override void PostAI(Projectile projectile)
    {
        if (!rangeLimited || !projectile.active || projectile.ai[0] < 0f
            || (uint)projectile.owner >= (uint)Main.maxPlayers) return;
        if (rootIdentity >= 0) UpdateOrbit(projectile);
        if (projectile.ai[0] < 0f) return; // Native return must be free to reach the player.
        LimitReach(projectile, Main.player[projectile.owner]);
        if (projectile.owner == Main.myPlayer && rootPending && childrenCreated == 0)
        {
            int damage = Math.Max(1, (int)MathF.Round(projectile.damage * .2f));
            for (byte i = 1; i <= 3; i++)
            {
                childrenCreated = i;
                Vector2 offset = (MathHelper.TwoPi * (i - 1) / 3f).ToRotationVector2() * 10f;
                int index = Projectile.NewProjectile(projectile.GetSource_FromThis("NianTripleOrbit"),
                    projectile.Center + offset, projectile.velocity, projectile.type, damage,
                    projectile.knockBack * .2f, projectile.owner, projectile.ai[0], projectile.ai[1], projectile.ai[2]);
                if ((uint)index >= (uint)Main.maxProjectiles) continue;
                Projectile echo = Main.projectile[index];
                echo.originalDamage = Math.Max(1, (int)MathF.Round(projectile.originalDamage * .2f));
                echo.netUpdate = true;
                echo.CritChance = projectile.CritChance;
                echo.ArmorPenetration = projectile.ArmorPenetration;
            }
        }
    }

    private void LimitReach(Projectile projectile, Player owner)
    {
        // Mirror AI_099_2's string and attack speed modifiers without editing the shared type table.
        float reach = ProjectileID.Sets.YoyosMaximumRange[projectile.type];
        if (float.IsFinite(reach) && reach > 0f)
        {
            if (owner.yoyoString) reach = reach * 1.25f + 30f;
            float speed = owner.GetTotalAttackSpeed(DamageClass.Melee);
            if (!float.IsFinite(speed) || speed <= 0f) speed = 1f;
            reach = reach * .8f / ((1f + 3f / speed) / 4f);
        }
        else reach = float.PositiveInfinity;

        Vector2 origin = owner.Center;
        if (projectile.owner == Main.myPlayer && Main.netMode != NetmodeID.Server
            && Main.screenWidth > 0 && Main.screenHeight > 0)
        {
            Vector2 half = new Vector2(Main.screenWidth, Main.screenHeight) * .5f;
            Vector2 center = Main.screenPosition + half - origin;
            Vector2 zoom = Main.dedServ ? Vector2.One : Main.GameViewMatrix?.Zoom ?? Vector2.One;
            Vector2 bounds = half / Vector2.Max(zoom, new Vector2(.01f)) - projectile.Size * .5f;
            Vector2 min = Vector2.Min(center - bounds, Vector2.Zero);
            Vector2 max = Vector2.Max(center + bounds, Vector2.Zero);
            if (Main.netMode == NetmodeID.MultiplayerClient
                && (viewMin == viewMax || Vector2.DistanceSquared(max - min, viewMax - viewMin) >= 4f))
                projectile.netUpdate = true;
            viewMin = min;
            viewMax = max;
        }

        // PostAI precedes movement. Constrain both endpoints, including any outward echo motion.
        Vector2 current = projectile.Center - origin;
        Vector2 next = current + projectile.velocity;
        Vector2 start = Limit(current, reach);
        Vector2 end = Limit(next, reach);
        if (start != current) projectile.Center = origin + start;
        if (start != current || end != next) projectile.velocity = end - start;
    }

    private Vector2 Limit(Vector2 offset, float reach)
    {
        if (offset.LengthSquared() > reach * reach) offset = Vector2.Normalize(offset) * reach;
        return viewMin == viewMax ? offset : Vector2.Clamp(offset, viewMin, viewMax);
    }

    private void UpdateOrbit(Projectile projectile)
    {
        if (rootIndex < 0) return;
        Projectile leader = Main.projectile[rootIndex];
        if (!leader.active || leader.identity != rootIdentity || leader.owner != projectile.owner) return;
        // Native AI still runs. Steer the echoes around their leader, then let them return normally.
        if (leader.ai[0] < 0f) { projectile.ai[0] = leader.ai[0]; return; }
        if (projectile.numUpdates == -1) orbitTick = (orbitTick + 1) % 60;
        float angle = orbitTick * (MathHelper.TwoPi / 60f)
            + formationSlot * (MathHelper.TwoPi / 3f);
        float radius = MathHelper.Clamp(leader.width * 1.45f, 24f, 56f);
        Vector2 desired = leader.Center + angle.ToRotationVector2() * radius;
        Vector2 delta = desired - projectile.Center;
        if (delta.LengthSquared() > 24f * 24f) delta = Vector2.Normalize(delta) * 24f;
        projectile.velocity = leader.velocity + delta * (.38f / Math.Max(1, projectile.MaxUpdates));
    }
}
