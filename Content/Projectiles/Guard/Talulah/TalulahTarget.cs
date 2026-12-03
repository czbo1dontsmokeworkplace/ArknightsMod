using System;
using System.Collections.Generic;
using System.IO;
using ArknightsMod.Content.ElementalImpairment.Effect;
using ArknightsMod.Content.Items.Armor;
using ArknightsMod.Content.Items.Weapons.Guard.Talulah;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace ArknightsMod.Content.Projectiles.Guard.Talulah;

internal static class TalulahHitNet
{
    internal static void Report(Projectile projectile, NPC target, int damage)
    {
        if (Main.netMode == NetmodeID.Server || projectile.owner != Main.myPlayer || damage <= 0)
            return;

        var status = TalulahTarget.For(target);
        if (projectile.ModProjectile is TalulahImpact { Kind: TalulahImpactKind.Cinder })
            status.RecordVolley(projectile);
        if (Main.netMode == NetmodeID.SinglePlayer)
        {
            status.Apply(projectile, TalulahTarget.Root(target), damage);
            return;
        }

        var packet = ModContent.GetInstance<global::ArknightsMod.ArknightsMod>().GetPacket();
        packet.Write((short)global::ArknightsMod.ArknightsMod.ArkMessageID.TalulahHit);
        packet.Write(projectile.identity);
        packet.Write((short)target.whoAmI);
        packet.Write((ushort)Math.Clamp(damage, 0, ushort.MaxValue));
        packet.Send();
    }

    internal static void Receive(BinaryReader reader, int sender)
    {
        int identity = reader.ReadInt32();
        int targetIndex = reader.ReadInt16();
        int damage = reader.ReadUInt16();
        if (Main.netMode != NetmodeID.Server || damage <= 0 || (uint)sender >= Main.maxPlayers || (uint)targetIndex >= Main.maxNPCs)
            return;

        Player player = Main.player[sender];
        NPC target = Main.npc[targetIndex];
        if (!player.active || player.dead || !target.active || target.friendly || target.dontTakeDamage || target.immortal)
            return;

        foreach (Projectile projectile in Main.ActiveProjectiles)
        {
            if (projectile.owner != sender || projectile.identity != identity)
                continue;

            bool plausible = projectile.ModProjectile switch
            {
                TalulahSwing => player.HeldItem.ModItem is TalulahSword
                    && Vector2.DistanceSquared(player.MountedCenter, target.Hitbox.ClosestPointInRect(player.MountedCenter)) < 180f * 180f
                    && Collision.CanHitLine(player.Center, 1, 1, target.position, target.width, target.height),
                TalulahImpact impact when impact.Kind is TalulahImpactKind.Cinder or TalulahImpactKind.WhiteNight or TalulahImpactKind.Counter
                    => impact.Colliding(projectile.Hitbox, target.Hitbox) == true,
                _ => false
            };
            NPC root = TalulahTarget.Root(target);
            if (plausible && projectile.damage > 0 && (projectile.ModProjectile switch
            {
                TalulahSwing swing => swing.AcceptHitReport(),
                TalulahImpact impact => impact.AcceptHitReport(root.whoAmI),
                _ => false
            }))
                TalulahTarget.For(root).Apply(projectile, root, damage);
            return;
        }
    }
}

public sealed class TalulahTarget : GlobalNPC
{
    private Dictionary<long, uint> volleys;
    private uint nextPrune;
    private byte fear;
    private sbyte fleeDirection;

    public override bool InstancePerEntity => true;

    internal static NPC Root(NPC target) =>
        (uint)target.realLife < Main.maxNPCs && Main.npc[target.realLife].active
        ? Main.npc[target.realLife] : target;

    internal static TalulahTarget For(NPC target) => Root(target).GetGlobalNPC<TalulahTarget>();

    internal static bool IsBurning(NPC target) =>
        Root(target).GetGlobalNPC<AfflictionGlobalNPC>().Container?.Afflictions.Exists(a =>
            a is BurnImpairment && a.State is AfflictionState.Burst or AfflictionState.Cooldown) == true;

    public override void SetDefaults(NPC npc)
    {
        volleys = null;
        fear = 0;
        fleeDirection = 0;
        nextPrune = 0;
    }

    private static long Key(Projectile projectile, int id) => ((long)projectile.owner << 32) | (uint)id;

    internal bool VolleySeen(Projectile projectile) =>
        volleys != null && volleys.TryGetValue(Key(projectile, (int)projectile.ai[2]), out uint time) && Main.GameUpdateCount - time <= 120;

    internal void RecordVolley(Projectile projectile) =>
        (volleys ??= new())[Key(projectile, (int)projectile.ai[2])] = Main.GameUpdateCount;

    internal void Apply(Projectile projectile, NPC target, int reportedDamage)
    {
        if (!target.active || target.friendly || target.dontTakeDamage || target.immortal || reportedDamage <= 0)
            return;

        if (projectile.ModProjectile is TalulahImpact impact)
        {
            switch (impact.Kind)
            {
                case TalulahImpactKind.Cinder:
                    RecordVolley(projectile);
                    if (IsBurning(target))
                        return;
                    break;
                case TalulahImpactKind.WhiteNight:
                    if (!target.boss && target.realLife < 0 && !target.noGravity && target.knockBackResist > .25f
                        && target.aiStyle == NPCAIStyleID.Fighter)
                    {
                        fear = 74;
                        fleeDirection = (sbyte)(target.Center.X >= Main.player[projectile.owner].Center.X ? 1 : -1);
                        target.netUpdate = true;
                    }
                    break;
                case TalulahImpactKind.Counter:
                    if (impact.TakeCounterHeal())
                    {
                        int heal = Math.Clamp(Math.Min(reportedDamage, projectile.damage) / 15, 0, 38);
                        OperatorSkillHealHelper.ApplyHeal(Main.player[projectile.owner], heal, Main.player[projectile.owner]);
                    }
                    break;
                default:
                    return;
            }
        }

        var container = target.GetGlobalNPC<AfflictionGlobalNPC>().Container;
        int buildup = Math.Max(1, (int)(Math.Min(reportedDamage, projectile.damage * 3f) * .11f));
        container?.AddAfflictionValue<BurnImpairment>(buildup);
    }

    public override void PostAI(NPC npc)
    {
        if (fear > 0)
        {
            fear--;
            if (!npc.boss && npc.realLife < 0 && !npc.noGravity && npc.aiStyle == NPCAIStyleID.Fighter
                && npc.knockBackResist > .25f)
            {
                npc.velocity.X = MathHelper.Lerp(npc.velocity.X, fleeDirection * 2.85f, .26f);
                npc.direction = fleeDirection;
            }
        }

        if (volleys == null || Main.GameUpdateCount < nextPrune)
            return;
        nextPrune = Main.GameUpdateCount + 120;
        foreach (var entry in volleys)
            if (Main.GameUpdateCount - entry.Value > 120)
                volleys.Remove(entry.Key);
    }

    public override void SendExtraAI(NPC npc, BitWriter bits, BinaryWriter writer)
    {
        bits.WriteBit(fear > 0);
        if (fear > 0)
        {
            writer.Write(fear);
            writer.Write(fleeDirection);
        }
    }

    public override void ReceiveExtraAI(NPC npc, BitReader bits, BinaryReader reader)
    {
        bool fleeing = bits.ReadBit();
        fear = fleeing ? reader.ReadByte() : (byte)0;
        fleeDirection = fleeing ? reader.ReadSByte() : (sbyte)0;
    }
}
