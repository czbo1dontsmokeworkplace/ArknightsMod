using ArknightsMod.Content.Projectiles.Defender;
using Terraria;
using Terraria.ID;

namespace ArknightsMod.Content.Items.Weapons.Defender;

// Inventory and world art share the same equipment selection.
public abstract class RoutedDefenderWeapon : DefenderWeapon
{
    private DefenderRouteNode Node => DefenderRouteCatalog.Find(Name);
    public override string Texture => DefenderRules.Icon(Name);
    protected override int Interval => Node.Interval;
    public override void SetDefaults()
    {
        base.SetDefaults();
        Item.DamageType = Node.Branch == "SentinelProtector" ? Terraria.ModLoader.DamageClass.Magic : Terraria.ModLoader.DamageClass.Melee;
        Item.rare = Node.Tier >= 4 ? ItemRarityID.Lime : Node.Tier == 3 ? ItemRarityID.Pink : ItemRarityID.Orange;
        Item.value = Item.sellPrice(gold: Node.Tier * 2);
    }
}
public sealed class BisonShield : RoutedDefenderWeapon {
    public override void SetDefaults()
    {
        base.SetDefaults();
        Item.damage = 192;
    }
}
public sealed class HeavyrainBlade : RoutedDefenderWeapon {
    public override void SetDefaults()
    {
        base.SetDefaults();
        Item.damage = 167;
    }
}
public sealed class HoshigumaShield : RoutedDefenderWeapon {
    public override string Texture => "ArknightsMod/Content/Items/Weapons/Defender/HoshigumaShield";
    public override void SetDefaults()
    {
        base.SetDefaults();
        Item.damage = 350;
        Item.channel = true;
        Item.knockBack = 1f;
    }
}
public sealed class LutonHammer : RoutedDefenderWeapon {
    public override void SetDefaults()
    {
        base.SetDefaults();
        Item.damage = 73;
    }
}
public sealed class BlitzPistol : RoutedDefenderWeapon {
    public override void SetDefaults()
    {
        base.SetDefaults();
        Item.damage = 92;
    }
}
public sealed class JessicaLiberatedGun : RoutedDefenderWeapon {
    public override void SetDefaults()
    {
        base.SetDefaults();
        Item.damage = 79;
    }
}
public sealed class MechanistGun : RoutedDefenderWeapon {
    public override void SetDefaults()
    {
        base.SetDefaults();
        Item.damage = 162;
    }
}
public sealed class FaithMixer : RoutedDefenderWeapon {
    public override void SetDefaults()
    {
        base.SetDefaults();
        Item.damage = 135;
    }
}
public sealed class AsbestosBlade : RoutedDefenderWeapon {
    public override void SetDefaults()
    {
        base.SetDefaults();
        Item.damage = 218;
    }
}
public sealed class ShalemBlade : RoutedDefenderWeapon {
    public override void SetDefaults()
    {
        base.SetDefaults();
        Item.damage = 207;
    }
}
public sealed class CzernyBlade : RoutedDefenderWeapon {
    public override void SetDefaults()
    {
        base.SetDefaults();
        Item.damage = 159;
    }
}
public sealed class HoshigumaBlazingBlade : RoutedDefenderWeapon {
    public override void SetDefaults()
    {
        base.SetDefaults();
        Item.damage = 490;
    }
}
public sealed class AshlockLauncher : FirewhistleLauncher
{
    public override void SetDefaults()
    {
        SetLauncherDefaults();
        Item.damage = 101;
    }
    protected override int Interval => 38;
}
public sealed class BubbleMaul : RoutedDefenderWeapon {
    public override void SetDefaults()
    {
        base.SetDefaults();
        Item.damage = 31;
    }
}
public sealed class AuroraAxe : RoutedDefenderWeapon {
    public override void SetDefaults()
    {
        base.SetDefaults();
        Item.damage = 106;
    }
}
public sealed class CementMaul : RoutedDefenderWeapon {
    public override void SetDefaults()
    {
        base.SetDefaults();
        Item.damage = 108;
    }
}
public sealed class MatterhornBlade : RoutedDefenderWeapon {
    public override void SetDefaults()
    {
        base.SetDefaults();
        Item.damage = 49;
    }
}
public sealed class PhilaeBlade : RoutedDefenderWeapon {
    public override void SetDefaults()
    {
        base.SetDefaults();
        Item.damage = 153;
    }
}
public sealed class BasslineBlade : RoutedDefenderWeapon {
    public override void SetDefaults()
    {
        base.SetDefaults();
        Item.damage = 184;
    }
}
public sealed class UnderflowBlade : RoutedDefenderWeapon {
    public override void SetDefaults()
    {
        base.SetDefaults();
        Item.damage = 172;
    }
}
public sealed class YuBlade : RoutedDefenderWeapon {
    public override void SetDefaults()
    {
        base.SetDefaults();
        Item.damage = 238;
    }
}
public sealed class SanbyBlade : RoutedDefenderWeapon {
    public override void SetDefaults()
    {
        base.SetDefaults();
        Item.damage = 238;
    }
}
