namespace ArknightsMod.Content.Items.Weapons.Defender.Beagle;

public sealed class BeagleWeapon : DefenderWeapon
{
    public override void SetDefaults()
    {
        base.SetDefaults();
        Item.damage = 37;
    }
    protected override int Interval => 25;
}
