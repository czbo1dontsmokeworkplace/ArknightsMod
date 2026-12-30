namespace ArknightsMod.Content.Items.Weapons.Defender.Vulcan;

public sealed class Vulcan_Weapon : DefenderWeapon
{
    public override void SetDefaults()
    {
        base.SetDefaults();
        Item.damage = 112;
    }
    protected override int Interval => 35;
}
