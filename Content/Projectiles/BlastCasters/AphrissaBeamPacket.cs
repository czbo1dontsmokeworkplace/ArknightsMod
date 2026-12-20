using System;
using System.Collections.Generic;
using System.IO;
using ArknightsMod.Content.Items.Weapons.BlastCasters;
using ArknightsMod.Systems.Gameplay.Damage;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.BlastCasters;

public sealed class AphrissaBeamPacket : ModProjectile
{
    private const float SurfaceClearance = .02f;
    internal const int FadeTicks = 6;
    private readonly List<Vector2> corners = new();
    private readonly HashSet<int> visited = new();
    private Vector2 legStart, legEnd;
    private int contact = -1;
    private int hitDirection;
    private float distance;
    private bool fading, retiring, swept;
    // 0..1 brightness of this laser emission. Below 1 the laser is still brightening and deals no damage.
    private float brightness = 1f;
    private bool Spent => brightness < .999f;
    internal void SetBrightness(float value) { brightness = Math.Clamp(value, 0f, 1f); Projectile.netUpdate = true; }

    internal IReadOnlyList<Vector2> Corners => corners;
    internal Vector2 LaunchAxis { get; private set; }
    internal ulong LaunchTick { get; private set; }
    internal float Distance => distance;
    internal float VisualOpacity => (fading ? Projectile.timeLeft / (float)FadeTicks : 1f) * brightness;
    internal float WidthScale => BlastCasterRules.ShotSize(BlastCasterKind.Aphrissa, (int)Projectile.ai[0]);
    private float RemainingRange => Math.Max(0f, BlastCasterRules.Range((int)Projectile.ai[0]) - distance);

    public override string Texture => "Terraria/Images/MagicPixel";
    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 30;
        Projectile.friendly = true;
        Projectile.DamageType = DamageClass.Ranged;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        // The laser hits one enemy, then disappears (terrain refraction is unchanged).
        Projectile.penetrate = -1; // ends through retiring after the first damaging hit
        Projectile.timeLeft = 600;
        Projectile.extraUpdates = BlastCasterRules.OpticalUpdates - 1;
        Projectile.usesLocalNPCImmunity = true;
        Projectile.localNPCHitCooldown = -1;
    }

    public override void OnSpawn(IEntitySource source)
        => InitializePath();

    private void InitializePath()
    {
        Projectile.GetGlobalProjectile<ArtsProjectileMarker>().IsArtsDamage = true;
        LaunchAxis = Projectile.velocity.SafeNormalize(Vector2.UnitX);
        LaunchTick = Main.GameUpdateCount;
        corners.Add(Projectile.Center);
    }

    public override bool ShouldUpdatePosition() => false;
    public override bool? CanDamage() => swept && !fading && !Spent ? null : false;
    public override bool? CanHitNPC(NPC target) => target.whoAmI == contact ? null : false;
    public override bool PreDraw(ref Color lightColor) => false;

    public override void AI()
    {
        if (corners.Count == 0) InitializePath();
        if (fading) return;
        if (retiring || RemainingRange <= SurfaceClearance)
        {
            Fade();
            return;
        }

        contact = -1;
        swept = false;
        Vector2 axis = Projectile.velocity.SafeNormalize(LaunchAxis);
        float budget = Math.Min(BlastCasterRules.OpticalStep, RemainingRange);
        while (budget > .0001f)
        {
            Vector2 start = Projectile.Center;
            bool hitsBlock = AphrissaTerrainRay.Hit(start, axis, budget, out float legLength, out Vector2 normal);
            NPC npc = FindContact(start, axis, hitsBlock ? Math.Max(0f, legLength - SurfaceClearance) : legLength,
                out float contactDistance);
            legStart = start;
            legEnd = start + axis * (npc == null ? legLength : contactDistance);
            swept = true;
            Projectile.Center = legEnd;
            distance += npc == null ? legLength : contactDistance;

            if (npc != null)
            {
                contact = npc.whoAmI;
                // Fully bright: damage this one enemy, then the beam ends here.
                // While still brightening the beam deals no damage and keeps its old path.
                if (!Spent)
                {
                    // Fully bright: damage this enemy, then the beam ends here.
                    visited.Add(contact);
                    retiring = true;
                    if (Projectile.owner == Main.myPlayer && Main.netMode != NetmodeID.SinglePlayer) Projectile.netUpdate = true;
                    return;
                }
                hitDirection = axis.X < 0f ? -1 : 1;
                visited.Add(contact);
                Vector2 bend = Refract(legEnd, axis);
                if (bend != axis) RecordCorner(legEnd);
                Projectile.velocity = bend * BlastCasterRules.OpticalStep;
                if (Projectile.owner == Main.myPlayer && Main.netMode != NetmodeID.SinglePlayer) Projectile.netUpdate = true;
                return;
            }

            if (!hitsBlock) break;
            RecordCorner(legEnd);
            axis = Vector2.Reflect(axis, normal).SafeNormalize(-axis);
            Projectile.velocity = axis * BlastCasterRules.OpticalStep;
            budget -= legLength;
            // Step off the surface on the outgoing side. This consumes travelled range too.
            float clearance = Math.Min(budget, SurfaceClearance);
            Projectile.Center += axis * clearance;
            distance += clearance;
            budget -= clearance;
        }

        if (Projectile.numUpdates == 0 && !Main.dedServ)
            Lighting.AddLight(Projectile.Center, BlastCasterRules.Tint(BlastCasterKind.Aphrissa).ToVector3() * .32f);
        retiring = RemainingRange <= SurfaceClearance;
    }

    private NPC FindContact(Vector2 start, Vector2 axis, float limit, out float nearest)
    {
        nearest = limit;
        if (limit <= 0f) return null;
        Vector2 end = start + axis * limit;
        float width = BlastCasterRules.FluxContactRadius * 2f * WidthScale;
        NPC target = null;
        foreach (NPC npc in Main.ActiveNPCs)
        {
            if (npc.friendly || npc.dontTakeDamage || visited.Contains(npc.whoAmI)) continue;
            float hitDistance = 0f;
            if (!Collision.CheckAABBvLineCollision(npc.position, npc.Size, start, end, width, ref hitDistance)
                || hitDistance >= nearest) continue;
            Vector2 laserPoint = start + axis * hitDistance;
            Vector2 targetPoint = Vector2.Clamp(laserPoint, npc.position, npc.position + npc.Size);
            var reach = targetPoint - laserPoint;
            if (reach.LengthSquared() > SurfaceClearance * SurfaceClearance
                && AphrissaTerrainRay.Hit(laserPoint, Vector2.Normalize(reach), reach.Length(), out _, out _)) continue;
            nearest = hitDistance;
            target = npc;
        }
        return target;
    }

    private Vector2 Refract(Vector2 point, Vector2 incoming)
    {
        float nearest = RemainingRange * RemainingRange;
        Vector2 outgoing = incoming;
        foreach (NPC npc in Main.ActiveNPCs)
        {
            if (visited.Contains(npc.whoAmI) || !npc.CanBeChasedBy(Projectile)) continue;
            Vector2 delta = npc.Center - point;
            float lengthSquared = delta.LengthSquared();
            if (lengthSquared >= nearest || lengthSquared <= SurfaceClearance * SurfaceClearance) continue;
            float length = MathF.Sqrt(lengthSquared);
            Vector2 direction = delta / length;
            if (AphrissaTerrainRay.Hit(point, direction, length, out _, out _)) continue;
            nearest = lengthSquared;
            outgoing = direction;
        }
        return outgoing;
    }

    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
    {
        if (!swept) return false;
        if (contact >= 0 && targetHitbox == Main.npc[contact].Hitbox) return true;
        float ignored = 0f;
        return Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(), targetHitbox.Size(), legStart, legEnd,
            BlastCasterRules.FluxContactRadius * 2f * WidthScale, ref ignored);
    }

    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
    {
        target.AddBuff(BuffID.OnFire3, 300);
        if (Projectile.ai[0] == 3f) target.AddBuff(BuffID.Ichor, 180);
    }

    public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers)
        => modifiers.HitDirectionOverride = hitDirection;

    private void RecordCorner(Vector2 corner)
    {
        if (Vector2.DistanceSquared(corners[^1], corner) > .0625f) corners.Add(corner);
    }

    private void Fade()
    {
        fading = true;
        swept = false;
        Projectile.friendly = false;
        Projectile.extraUpdates = 0;
        Projectile.numUpdates = -1;
        Projectile.timeLeft = FadeTicks;
    }

    public override void SendExtraAI(BinaryWriter writer)
    {
        writer.Write(distance);
        writer.Write(brightness);
        writer.WriteVector2(LaunchAxis);
        writer.Write((byte)visited.Count);
        foreach (int npc in visited) writer.Write((byte)npc);
        // Synchronize reached corners with enemy turns. Terrain is predicted locally between turns.
        writer.Write((ushort)corners.Count);
        foreach (Vector2 corner in corners) writer.WriteVector2(corner);
    }

    public override void ReceiveExtraAI(BinaryReader reader)
    {
        if (corners.Count == 0) InitializePath();
        distance = reader.ReadSingle();
        brightness = Math.Clamp(reader.ReadSingle(), 0f, 1f);
        if (RemainingRange > SurfaceClearance)
        {
            retiring = fading = false;
            Projectile.friendly = true;
            Projectile.extraUpdates = BlastCasterRules.OpticalUpdates - 1;
        }
        LaunchAxis = reader.ReadVector2();
        visited.Clear();
        int visitedCount = reader.ReadByte();
        for (int i = 0; i < visitedCount; i++) visited.Add(reader.ReadByte());
        int count = reader.ReadUInt16();
        if (count == 0) return;
        corners.Clear();
        for (int i = 0; i < count; i++) corners.Add(reader.ReadVector2());
    }
}
