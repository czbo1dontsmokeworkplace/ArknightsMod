namespace ArknightsMod.Content.Items.Weapons.Defender.Nian;

public sealed class NianWeapon : DefenderWeapon
{
    public override void SetDefaults()
    {
        base.SetDefaults();
        Item.damage = 905;
    }
    protected override int Interval => 45;
}
