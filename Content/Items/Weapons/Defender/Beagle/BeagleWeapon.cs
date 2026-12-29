namespace ArknightsMod.Content.Items.Weapons.Defender.Beagle;

public sealed class BeagleWeapon : DefenderWeapon
{
    public override void SetDefaults()
    {
        base.SetDefaults();
        Item.damage = 82;
    }
    protected override int Interval => 25;
}
