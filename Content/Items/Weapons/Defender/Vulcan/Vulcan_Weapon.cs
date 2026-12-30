namespace ArknightsMod.Content.Items.Weapons.Defender.Vulcan;

public sealed class Vulcan_Weapon : DefenderWeapon
{
    public override void SetDefaults()
    {
        base.SetDefaults();
        Item.damage = 216;
    }
    protected override int Interval => 35;
}
