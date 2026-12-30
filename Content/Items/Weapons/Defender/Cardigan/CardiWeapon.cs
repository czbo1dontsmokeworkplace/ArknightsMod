namespace ArknightsMod.Content.Items.Weapons.Defender.Cardigan;

public sealed class CardiWeapon : DefenderWeapon
{
    public override void SetDefaults()
    {
        base.SetDefaults();
        Item.damage = 37;
    }
    protected override int Interval => 25;
}
