using System.IO;
using Terraria.ModLoader.IO;
using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.NPCs.Friendly;

public sealed class NianSmallSummon : GlobalProjectile
{
    public override bool InstancePerEntity => true;
    private bool reduced;

    internal static bool IsReduced(Projectile projectile) =>
        projectile.TryGetGlobalProjectile(out NianSmallSummon effect) && effect.reduced;

    public override void OnSpawn(Projectile projectile, IEntitySource source)
    {
        reduced = false;
        // Ranged minions such as the imp are non-contact bodies with friendly=false.
        if (projectile.owner != Main.myPlayer || projectile.hostile
            || (!projectile.minion && !projectile.sentry) || ProjectileID.Sets.IsAWhip[projectile.type])
            return;

        if (source is not EntitySource_ItemUse use || projectile.owner != use.Player.whoAmI
            || !use.Item.TryGetGlobalItem(out ForgeImprint imprint)
            || imprint.Mode != ForgeKind.SmallWonders || !NianForge.Supports(use.Item, imprint.Mode))
            return;

        ReduceBody(projectile);
        projectile.netUpdate = true;
        // Damage and originalDamage already travel in the vanilla projectile packet.
        if (projectile.damage > 0) projectile.damage = Math.Max(1, (int)MathF.Round(projectile.damage * .6f));
        if (projectile.originalDamage > 0)
            projectile.originalDamage = Math.Max(1, (int)MathF.Round(projectile.originalDamage * .6f));
    }

    public override void SendExtraAI(Projectile projectile, BitWriter bits, BinaryWriter writer) => bits.WriteBit(reduced);

    public override void ReceiveExtraAI(Projectile projectile, BitReader bits, BinaryReader reader)
    {
        if (bits.ReadBit() && !reduced && (projectile.minion || projectile.sentry)) ReduceBody(projectile);
    }

    private void ReduceBody(Projectile projectile)
    {
        reduced = true;
        Vector2 center = projectile.Center;
        projectile.scale *= .6f;
        projectile.width = Math.Max(1, (int)MathF.Round(projectile.width * .6f));
        projectile.height = Math.Max(1, (int)MathF.Round(projectile.height * .6f));
        projectile.Center = center;
        if (projectile.minion) projectile.minionSlots *= .5f;
    }
}
