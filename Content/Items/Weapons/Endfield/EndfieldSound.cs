using Terraria.Audio;

namespace ArknightsMod.Content.Items.Weapons.Endfield;

internal static class EndfieldSound
{
    private static SoundStyle Effect(string name) => new("ArknightsMod/Assets/Sounds/Endfield/" + name)
        { MaxInstances = 3, PitchVariance = .06f };

    internal static readonly SoundStyle ForgeSwing = Effect(nameof(ForgeSwing));
    internal static readonly SoundStyle ForgeBurst = Effect(nameof(ForgeBurst));
    internal static readonly SoundStyle ForgeAwaken = Effect(nameof(ForgeAwaken));
    internal static readonly SoundStyle RimeSwing = Effect(nameof(RimeSwing));
    internal static readonly SoundStyle RimeBurst = Effect(nameof(RimeBurst));
    internal static readonly SoundStyle RimeBloom = Effect(nameof(RimeBloom));
    internal static readonly SoundStyle TideShot = Effect(nameof(TideShot));
    internal static readonly SoundStyle TideWave = Effect(nameof(TideWave));
    internal static readonly SoundStyle TideEye = Effect(nameof(TideEye));
    internal static readonly SoundStyle PistolShot = Effect(nameof(PistolShot));
    internal static readonly SoundStyle PistolIce = Effect(nameof(PistolIce));
    internal static readonly SoundStyle PistolShatter = Effect(nameof(PistolShatter));
    internal static readonly SoundStyle RelayCast = Effect(nameof(RelayCast));
    internal static readonly SoundStyle RelayBolt = Effect(nameof(RelayBolt));
    internal static readonly SoundStyle RelayDrop = Effect(nameof(RelayDrop));
    internal static readonly SoundStyle ShoreThrow = Effect(nameof(ShoreThrow));
    internal static readonly SoundStyle ShoreHit = Effect(nameof(ShoreHit));
    internal static readonly SoundStyle ShoreRain = Effect(nameof(ShoreRain));
}
