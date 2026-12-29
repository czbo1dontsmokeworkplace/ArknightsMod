namespace ArknightsMod.Content.Items.Weapons.Defender.Durnar;

public sealed class DN_Weapon : DefenderWeapon
{
    public override void SetDefaults()
    {
        base.SetDefaults();
        Item.damage = 70;
    }
    protected override int Interval => 25;
}
