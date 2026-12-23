using System.ComponentModel;
using Terraria.ModLoader.Config;

namespace ArknightsMod.Common.Configs;

public sealed class RhodesVoiceConfig : ModConfig
{
    public override ConfigScope Mode => ConfigScope.ClientSide;

    [DefaultValue(true)]
    public bool EnableOperatorVoice { get; set; } = true;

    [DefaultValue(true)]
    public bool EnableDeepSeekChat { get; set; } = true;
}
