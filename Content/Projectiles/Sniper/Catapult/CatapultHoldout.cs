using ArknightsMod.Content.Projectiles.Sniper.Artillery;

namespace ArknightsMod.Content.Projectiles.Sniper.Catapult;

public sealed class CatapultHoldout : ArtilleryPose
{
    protected override float LaunchSpeed => 20f;
    protected override float Drop => .56f;
    protected override bool Meteorite => false;
    public override string Texture => "ArknightsMod/Content/Items/Weapons/Sniper/Catapult/CatapultLauncher";
}
