using ArknightsMod.Content.Projectiles.Sniper.Artillery;

namespace ArknightsMod.Content.Projectiles.Sniper.Meteorite;

public sealed class MeteoriteHoldout : ArtilleryPose
{
    protected override bool Meteorite => true;
    public override string Texture => "ArknightsMod/Content/Items/Weapons/Sniper/Meteorite/MeteoriteCannon";
}
