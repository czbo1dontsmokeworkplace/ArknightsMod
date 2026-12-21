using ArknightsMod.Content.Items.Weapons.Supporter.Magallan;
using ArknightsMod.Content.Projectiles.Supporter.Magallan;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Buffs.Supporter.Magallan;

public sealed class MagallanLaserBuff : MagallanDroneBuff { protected override int Module => 1; }
public sealed class MagallanMissileBuff : MagallanDroneBuff { protected override int Module => 2; }

public class MagallanDroneBuff : ModBuff
{
    protected virtual int Module => 0;
    public override string Texture => $"ArknightsMod/Content/Buffs/Supporter/Magallan/MagallanDroneBuff_{Module + 1}";
    internal static int ForModule(int module) => module switch {
        1 => ModContent.BuffType<MagallanLaserBuff>(),
        2 => ModContent.BuffType<MagallanMissileBuff>(),
        _ => ModContent.BuffType<MagallanDroneBuff>()
    };

    public override void SetStaticDefaults()
    {
        Main.buffNoSave[Type] = true;
        Main.buffNoTimeDisplay[Type] = true;
    }

    public override void Update(Player player, ref int buffIndex)
    {
        foreach (Projectile p in Main.ActiveProjectiles)
        {
            if (p.owner == player.whoAmI && p.ModProjectile is MagallanDrone d && !d.Recalling && d.Module == Module)
            {
                player.buffTime[buffIndex] = 2;
                return;
            }
        }
        player.DelBuff(buffIndex--);
    }
}
