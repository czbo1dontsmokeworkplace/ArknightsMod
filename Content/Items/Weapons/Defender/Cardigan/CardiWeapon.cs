namespace ArknightsMod.Content.Items.Weapons.Defender.Cardigan;

public sealed class CardiWeapon : DefenderWeapon
{
    public override void SetDefaults()
    {
        base.SetDefaults();
        Item.damage = 86;
    }
    protected override int Interval => 25;
}
