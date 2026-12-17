using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using ArknightsMod.Content.Items.Weapons.Guard.Astesia;
using ArknightsMod.Content.Items.Weapons.Defender.Nian;
using ArknightsMod.Content.Items.Weapons.Medic;
using ArknightsMod.Content.Items.Weapons.Sniper.Exusiai;
using ArknightsMod.Content.Items.Weapons.Sniper.Wisadel;
using ArknightsMod.Content.Items.Weapons.Specialist.Rope;

namespace ArknightsMod.Content.NPCs.Friendly;

// Town NPCs do not have Player input/ownership state. Do not use OperatorWeaponRuntime:
// it leases virtual player slots, only works in single player, and runs full player ItemCheck.
public sealed class OperatorTownDefense : GlobalNPC
{
    internal enum Style { Hook, Vector = 2, Sword, Cannon, Staff, Mon3tr, Nian }

    public override bool InstancePerEntity => true;

    private int next;

    internal static Style? Resolve(int type)
    {
        if (type == ModContent.NPCType<NianForge>()) return Style.Nian;
        if (type == ModContent.NPCType<Rope>()) return Style.Hook;
        if (type == ModContent.NPCType<ExusiaiAmmoVendor>()) return Style.Vector;
        if (type == ModContent.NPCType<Astesia>()) return Style.Sword;
        if (type == ModContent.NPCType<Wisadel>()) return Style.Cannon;
        if (type == ModContent.NPCType<Kaltsit>()) return Style.Mon3tr;
        if (type == ModContent.NPCType<HibiscusPharmacist>()) return Style.Staff;
        return null;
    }

    internal static int Weapon(Style style) => style switch
    {
        Style.Nian => ModContent.ItemType<NianWeapon>(),
        Style.Hook => ModContent.ItemType<RopeClaw>(),
        Style.Vector => ModContent.ItemType<ExusiaiVector>(),
        Style.Sword => ModContent.ItemType<AstraSword>(),
        Style.Cannon => ModContent.ItemType<WisadelCannon>(),
        Style.Staff => ModContent.ItemType<HibiscusStaff>(),
        _ => 0
    };

    internal static int Reach(Style style) => style switch
    {
        Style.Hook => 140, Style.Vector => 432, Style.Sword => 88,
        Style.Cannon => 416, Style.Mon3tr => 150, Style.Nian => 94, _ => 230
    };

    private static int Cooldown(Style style) => style switch
    {
        Style.Hook => 58, Style.Vector => 38, Style.Sword => 49,
        Style.Cannon => 86, Style.Mon3tr => 65, _ => 92
    };

    internal static bool Threat(NPC npc) => npc.active && !npc.friendly && !npc.townNPC &&
        !npc.dontTakeDamage && !npc.immortal && npc.damage > 0 && npc.CanBeChasedBy();

    internal static bool WithinLine(Entity actor, Entity other, int reach)
    {
        Vector2 closest = Vector2.Clamp(actor.Center, other.position, other.position + other.Size);
        return actor.DistanceSQ(closest) <= reach * reach &&
            Collision.CanHitLine(actor.position, actor.width, actor.height, other.position, other.width, other.height);
    }

    public override void PostAI(NPC npc)
    {
        if (!npc.townNPC || !npc.friendly || !npc.active || npc.life <= 0 || Resolve(npc.type) is not Style style)
            return;

        // Town sprites are authored facing left and the native renderer flips for +1.
        // Follow actual travel while walking; leave pathfinding's direction untouched.
        bool walking = MathF.Abs(npc.velocity.X) >= .55f;
        if (walking)
            npc.spriteDirection = Math.Sign(npc.velocity.X);
        if (Main.netMode == NetmodeID.MultiplayerClient) return;

        if (next > 0 && --next > 0) return;
        // Stagger recurring passes; no full scan is performed on a per-tick basis.
        next = 18 + npc.whoAmI % 7;
        NPC target = null;
        float best = float.MaxValue;
        int range = Reach(style);
        foreach (NPC hostile in Main.ActiveNPCs)
        {
            if (!Threat(hostile)) continue;
            float distance = hostile.DistanceSQ(npc.Center);
            if (distance >= best || !WithinLine(npc, hostile, range)) continue;
            best = distance;
            target = hostile;
        }
        if (target == null) return;

        Entity aimedAt = target;
        bool isPlayer = false;
        if (style == Style.Staff)
        {
            aimedAt = null;
            float mostMissing = 0f;
            foreach (NPC ally in Main.ActiveNPCs)
            {
                if (!ally.friendly || !ally.townNPC || ally.life <= 0 || ally.life >= ally.lifeMax ||
                    !WithinLine(npc, ally, range)) continue;
                float missing = 1f - (float)ally.life / ally.lifeMax;
                if (missing <= mostMissing) continue;
                mostMissing = missing;
                aimedAt = ally;
            }

            foreach (Player ally in Main.ActivePlayers)
            {
                if (!KaltsitRecovery.Alive(ally) || ally.statLife >= ally.statLifeMax2 || !WithinLine(npc, ally, range) ||
                    KaltsitRecovery.HealingBlocked(ally)) continue;
                float missing = 1f - (float)ally.statLife / ally.statLifeMax2;
                if (missing <= mostMissing) continue;
                mostMissing = missing;
                aimedAt = ally;
                isPlayer = true;
            }
            if (aimedAt == null) return;
        }

        Vector2 direction = (aimedAt.Center - npc.Center).SafeNormalize(new Vector2(npc.direction == -1 ? -1 : 1, 0));
        if (!walking)
            npc.direction = npc.spriteDirection = direction.X < 0 ? -1 : 1;
        npc.netUpdate = true;
        int index = Projectile.NewProjectile(npc.GetSource_FromAI(), npc.Center, direction,
            ModContent.ProjectileType<OperatorTownWeaponAction>(), 0, 0f, Main.myPlayer,
            (int)style, npc.whoAmI, isPlayer ? -aimedAt.whoAmI - 1 : aimedAt.whoAmI + 1);
        if ((uint)index < Main.maxProjectiles)
        {
            Main.projectile[index].localAI[2] = aimedAt is NPC enemy ? enemy.type : 0;
            next = Cooldown(style);
        }
    }
}
