using ArknightsMod.Content.Items.Weapons.Caster.Durin;
using ArknightsMod.Content.Items.Weapons.Caster.Haze;
using ArknightsMod.Content.Items.Weapons.Caster.Hoolheyak;
using System;
using ArknightsMod.Content.Items.Weapons.Caster.Steward;
using ArknightsMod.Content.Projectiles.Caster.CoreCasters;
using Terraria;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Items.Weapons.Caster.CoreCasters;

internal static class CoreCasterCadence
{
    // Attack duration and release key at double speed. Looping spells use their repeatable clip.
    // Reach is the visible distance from the grip to the focal point in world pixels.
    internal readonly record struct Pose(CoreCasterKind? Kind, int Duration, int Release, float Reach, float Lift, int OldMana)
    {
        // Terraria charged mana once per animation (not once per projectile). Necrass had its own 40-tick window.
        internal int Mana => (int)MathF.Round(OldMana * Duration / (Kind.HasValue ? 26f : 40f));
    }

    internal static Pose For(ModItem staff) => Profile(staff switch
    {
        DurinWand => CoreCasterKind.Durin,
        StewardStaff => CoreCasterKind.Steward,
        HazeMagicBook => CoreCasterKind.Haze,
        CoreCasterStaff caster => caster.Kind,
        HoolheyakWindArts => CoreCasterKind.Hoolheyak,
        _ => null
    });

    internal static Pose Profile(CoreCasterKind? kind) => kind switch
    {
        CoreCasterKind.Durin => new(kind, 45, 23, 16, .67f, 5),
        CoreCasterKind.Steward => new(kind, 26, 15, 32, .85f, 7),
        CoreCasterKind.Haze => new(kind, 25, 10, 17, .28f, 8),
        CoreCasterKind.Nightmare => new(kind, 54, 22, 43, 1.06f, 8),
        CoreCasterKind.Absinthe => new(kind, 48, 18, 34, .24f, 8),
        CoreCasterKind.Eyjafjalla => new(kind, 36, 20, 48, .94f, 10),
        CoreCasterKind.Hoolheyak => new(kind, 48, 12, 72, .70f, 10),
        _ => new(null, 48, 15, 72, 1.14f, 9)
    };

    // Combine the former 3 hits/26 ticks or 2 hits/5 ticks AFTER defense. Never multiply a servant,
    // a lasting wind field or a skill splash. A stored proc only replaced one hit in the original volley.
    internal static float DirectHit(CoreCasterKind? kind, float proc = 1f, int targets = 1)
    {
        float hits = Profile(kind).Duration * (kind.HasValue ? 3f / 26 : 2f / 5);
        return 1f + (hits - 1f) / (proc * targets);
    }

    internal static void Apply(Item item)
    {
        Pose pose = For(item.ModItem);
        item.useTime = item.useAnimation = pose.Duration;
        item.mana = pose.Mana;
        item.useLimitPerAnimation = 1;
        item.noUseGraphic = true;
        item.reuseDelay = 0;
    }
}
