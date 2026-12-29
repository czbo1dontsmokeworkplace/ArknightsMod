namespace ArknightsMod.Content.Items.Weapons.Defender.Cuora;

public sealed class CuoraWeapon : DefenderWeapon
{
    public override void SetDefaults()
    {
        base.SetDefaults();
        Item.damage = 132;
    }
    protected override int Interval => 25;
}
