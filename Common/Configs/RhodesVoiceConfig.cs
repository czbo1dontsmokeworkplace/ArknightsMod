using System.ComponentModel;
using Terraria.ModLoader.Config;

namespace ArknightsMod.Common.Configs;

public enum RhodesDialoguePosition { Top, Bottom }
public enum RhodesDialogueArt { Sprite, Portrait }

public sealed class RhodesVoiceConfig : ModConfig
{
    public override ConfigScope Mode => ConfigScope.ClientSide;

    [DefaultValue(RhodesDialoguePosition.Top)]
    public RhodesDialoguePosition DialoguePosition { get; set; } = RhodesDialoguePosition.Top;

    [DefaultValue(RhodesDialogueArt.Sprite)]
    public RhodesDialogueArt DialogueArt { get; set; } = RhodesDialogueArt.Sprite;

    [DefaultValue(true)]
    public bool EnableOperatorVoice { get; set; } = true;

    [DefaultValue(true)]
    public bool EnableDeepSeekChat { get; set; } = true;
}
