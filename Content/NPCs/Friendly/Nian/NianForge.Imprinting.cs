using ArknightsMod.Content.Items.Weapons.Guard.Entelechia;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.NPCs.Friendly;

internal enum ForgeKind : byte
{
    None,
    RedFurnace,
    Sundering,
    Reversal,
    BloodPact,
    AmmoSeal,
    FlameBurst,
    SoftHoming,
    OrbitTrinity,
    SmallWonders
}

public sealed partial class NianForge
{
    internal static readonly int Price = Item.buyPrice(gold: 15);

    internal static bool Eligible(Item item) =>
        !item.IsAir && item.damage > 0 && item.maxStack == 1 && !item.consumable
        && item.ModItem is not EntelechiaScythe && !item.accessory && item.ammo <= 0 && item.pick <= 0 && item.hammer <= 0 && item.axe <= 0;

    internal static bool IsSummonerWeapon(Item item) =>
        item.CountsAsClass(DamageClass.Summon) || item.CountsAsClass(DamageClass.SummonMeleeSpeed);

    internal static bool Supports(Item item, ForgeKind kind)
    {
        if (!Eligible(item)) return false;
        return kind switch
        {
            ForgeKind.RedFurnace or ForgeKind.SoftHoming => !IsSummonerWeapon(item),
            // tML has no universal 'sword' flag. A visible contact swing that also shoots
            // is the safe common shape; thrust weapons, yoyos and scripted holdouts don't qualify.
            ForgeKind.FlameBurst => item.CountsAsClass(DamageClass.Melee)
                && item.useStyle == ItemUseStyleID.Swing && !item.noMelee && !item.noUseGraphic
                && !item.channel && item.shoot > ProjectileID.None && item.useAmmo <= 0,
            ForgeKind.OrbitTrinity => item.CountsAsClass(DamageClass.Melee)
                && item.shoot > ProjectileID.None && ItemID.Sets.Yoyo[item.type],
            ForgeKind.SmallWonders => NianSummonBudget.Staff(item),
            ForgeKind.BloodPact => item.CountsAsClass(DamageClass.Magic),
            ForgeKind.AmmoSeal => item.CountsAsClass(DamageClass.Ranged) && item.useAmmo > 0,
            ForgeKind.Sundering or ForgeKind.Reversal => true,
            _ => false
        };
    }
}
