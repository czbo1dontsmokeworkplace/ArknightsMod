using System.ComponentModel;
using Terraria.ModLoader.Config;

namespace ArknightsMod.Content.NPCs.Enemy.Crazelyseon;

public sealed class CrazelyseonVisualConfig : ModConfig
{
    public override ConfigScope Mode => ConfigScope.ClientSide;

    [DefaultValue(true)]
    public bool Orrery { get; set; } = true;

    [DefaultValue(true)]
    public bool Kaleidoscope { get; set; } = true;
}
