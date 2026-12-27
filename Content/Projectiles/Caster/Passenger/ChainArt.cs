using System;
using ArknightsMod.Content.Items.Weapons.Caster;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;

namespace ArknightsMod.Content.Projectiles.Caster.Passenger;

internal static class ChainArt
{
    private const string Root = "ArknightsMod/Content/Projectiles/Caster/Passenger/Assets/";
    // Default outfit effects. Keep the cast's mode on every hop, including links
    // that are still visible after the player changes skill or the buff expires.
    internal static Color Tint(ChainKind kind, int mode) => kind switch
    {
        ChainKind.Pudding => new(36, 237, 255), // 4004_pudd_09
        ChainKind.Leizi => mode == 2 ? new(255, 77, 77) : new(77, 122, 255),
        _ => new(255, 165, 57)
    };

}
