using System;
using Microsoft.Xna.Framework;

namespace ArknightsMod.Content.Items.Weapons.BlastCasters;

public enum BlastCasterKind { Corroserum, Ifrit, Aphrissa }

internal static class BlastCasterRules
{
    internal const float RelayPlacementRange = 560f;
    internal const float RelayTetherRange = 720f;
    internal const int RelayLife = 1200;
    internal static int Interval(BlastCasterKind kind) => kind switch
    { BlastCasterKind.Corroserum => 4, BlastCasterKind.Ifrit => 3, _ => 2 };
    // The jet decelerates for half a second. Center travel = 30 * speed - 93 px.
    internal const int FlameLife = 30;
    internal const float FlameDrag = .2f;
    internal static float FlameSpeed(BlastCasterKind kind) => kind switch
    { BlastCasterKind.Corroserum => 14f, BlastCasterKind.Ifrit => 19f, _ => 24f };
    // Stay inside the reach of the flame center. The muzzle offset and expanding
    // hitbox leave a margin against moving targets for deployed operators.
    internal static int FlameReach(BlastCasterKind kind)
        => (int)MathF.Round(FlameLife * FlameSpeed(kind) - FlameDrag * FlameLife * (FlameLife + 1) / 2);
    internal static bool FlamePassesWalls(BlastCasterKind kind, int mode)
        => kind != BlastCasterKind.Corroserum && !(kind == BlastCasterKind.Ifrit && mode == 3);
    internal static float ShotSize(BlastCasterKind kind, int mode)
        => SizeMultiplier(kind) * (kind == BlastCasterKind.Ifrit && mode == 2 ? 1.5f
            : kind == BlastCasterKind.Aphrissa && mode == 2 ? 1.4f : 1f);
    internal static float SizeMultiplier(BlastCasterKind kind) => kind switch
    { BlastCasterKind.Ifrit => 1.2f, BlastCasterKind.Aphrissa => 1.5f, _ => 1f };
    internal static Color FluxAccent(BlastCasterKind kind) => kind switch
    { BlastCasterKind.Corroserum => new(238, 205, 72), BlastCasterKind.Ifrit => new(255, 159, 54), _ => new(240, 201, 92) };
    internal static bool ConsumesGel(int volley) => volley % 3 == 0;
    internal static float RankScale(int rank) => (Math.Clamp(rank, 1, 10) - 1) / 9f;
    internal static float DamageMultiplier(BlastCasterKind kind, int mode, int rank)
    {
        float r = RankScale(rank);
        return (kind, mode) switch
        {
            (BlastCasterKind.Corroserum, 1) => 1.35f + .45f * r,
            (BlastCasterKind.Corroserum, 2) => 1.15f + .35f * r,
            (BlastCasterKind.Ifrit, 1) => 1.15f + .25f * r,
            (BlastCasterKind.Ifrit, 2) => 2.2f + .8f * r,
            (BlastCasterKind.Ifrit, 3) => 1.5f + .6f * r,
            (BlastCasterKind.Aphrissa, 1) => 1.3f + .4f * r,
            (BlastCasterKind.Aphrissa, 2) => 2f + r,
            (BlastCasterKind.Aphrissa, 3) => 1.5f + .5f * r,
            _ => 1f
        };
    }
    internal static float RateMultiplier(BlastCasterKind kind, int mode, int rank)
        => mode == 1 && kind == BlastCasterKind.Ifrit ? 1.3f + .2f * RankScale(rank)
        : mode == 3 && kind == BlastCasterKind.Aphrissa ? 1.5f : 1f;
    internal static bool ChargedShot(BlastCasterKind kind, int index)
        => index == 1 && kind != BlastCasterKind.Corroserum;
    internal static Color Tint(BlastCasterKind kind) => kind switch
    { BlastCasterKind.Corroserum => new(153, 229, 77), BlastCasterKind.Ifrit => new(255, 117, 31), _ => new(66, 225, 212) };
    internal static Color Spectrum(float phase)
    {
        float p = (phase % 1f + 1f) % 1f * 3;
        Color a = new(54, 220, 218), b = new(166, 232, 66), c = new(255, 156, 49);
        return p < 1 ? Color.Lerp(a, b, p) : p < 2 ? Color.Lerp(b, c, p - 1) : Color.Lerp(c, a, p - 2);
    }
    // Shared by held sprite and actual muzzle. Placeholder art is a horizontal gun.
    internal const string GunTexture = "ArknightsMod/Content/Items/Weapons/Sniper/Fiammetta/FiammettaHandCannon";
    internal static float GunWidth(BlastCasterKind kind) => 58f + (int)kind * 10f;
    // Ifrit's sprite is mirrored on load. The emitter coordinates are post-mirror.
    internal static FirearmMount Mount(BlastCasterKind kind) => kind switch
    {
        BlastCasterKind.Ifrit => new(24, 13, 108, 3, GunWidth(kind) / 108),
        BlastCasterKind.Corroserum => new(59, 32, 114, 17, GunWidth(kind) / 114),
        _ => new(16, 19, 72, 10, GunWidth(kind) / 72)
    };
}
