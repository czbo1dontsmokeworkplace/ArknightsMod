using System;
using Microsoft.Xna.Framework;

namespace ArknightsMod.Content.Items.Weapons.Sniper.Exusiai;

// Real ticks, independent of extraUpdates. Keep tenths of a tick so that
// prefixes can change a three-tick interval without rounding back to three.
public sealed class VectorMagazine
{
    public const int TimeScale = 10, Interval = 3, EmpoweredShotLimit = 12;
    public int EmpoweredShots { get; private set; }
    private int cooldown;

    public void Restore(int empowered)
    {
        EmpoweredShots = Math.Clamp(empowered, 0, EmpoweredShotLimit);
        cooldown = 0;
    }
    public VectorMagazine Copy() => (VectorMagazine)MemberwiseClone();

    public void Tick()
    {
        // Carry fractional overshoot into the next shot only during sustained fire.
        cooldown = cooldown > 0 ? cooldown - TimeScale : 0;
    }
    public bool CanFire => cooldown <= 0;
    public void Fire(int interval)
    {
        cooldown += Math.Max(TimeScale, interval);
        if (EmpoweredShots > 0) EmpoweredShots--;
    }
    public void Empower() => EmpoweredShots = EmpoweredShotLimit;
    public void ClearEmpowerment() => EmpoweredShots = 0;
}

public static class VectorBalance
{
    public const int PanelDamage = 29;
    public const int InnateArmorPenetration = 10;
    public const float TargetRatio = 1.5f;
    public static int Lanes(int mode) => mode == 3 ? 3 : mode is 1 or 2 ? 2 : 1;
    // SHPC: centered main shot, close secondary origins and small angular divergence.
    public static float LaneOffset(int mode, int index) => index switch { 1=>2.5f, 2=>-4f, _=>0 };
    public static float LaneAngle(int mode,int index,float sample)
    {
        if(index==0)return 0;
        sample=Math.Clamp(sample,-1,1);
        float sign=Lanes(mode)==3?(index==1?1:-1):(sample<0?-1:1);
        return sign*MathHelper.ToRadians(MathHelper.Lerp(.45f,2.2f,Math.Abs(sample)));
    }
    public static float ShotsPerSecond => 60f / VectorMagazine.Interval;

    // Direct per-shot damage, including ammo and the real player modifiers.
    // High rate of fire no longer divides every bullet below enemy defense.
    public static float ExactDamage(float weapon, float ammo, int mode)
    {
        float multiplier=mode switch {1=>1.16f,2=>1.22f,3=>1.30f,_=>1};
        return weapon*multiplier+ammo;
    }
    public static int Damage(float legacyBase, float ammo, int mode) => Math.Max(1, (int)MathF.Ceiling(ExactDamage(legacyBase, ammo, mode)));
}
