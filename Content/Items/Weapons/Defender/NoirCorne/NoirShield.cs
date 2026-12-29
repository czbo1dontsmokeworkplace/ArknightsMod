namespace ArknightsMod.Content.Items.Weapons.Defender.NoirCorne;

public sealed class NoirShield : DefenderWeapon
{
    public override void SetDefaults()
    {
        base.SetDefaults();
        Item.damage = 98;
    }
    protected override int Interval => 36;
}
