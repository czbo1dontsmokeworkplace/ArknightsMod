namespace ArknightsMod.Content.Items.Weapons.Defender.Nian;

public sealed class NianWeapon : DefenderWeapon
{
    public override void SetDefaults()
    {
        base.SetDefaults();
        Item.damage = 124;
    }
    protected override int Interval => 45;
}
