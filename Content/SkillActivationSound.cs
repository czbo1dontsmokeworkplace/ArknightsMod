using Terraria;
using Terraria.Audio;

namespace ArknightsMod.Content;

/// <summary>只控制通用开启提示音。按本次触发来源判断，兼容同一技能的手动和自动入口。</summary>
internal static class SkillActivationSound
{
    private static readonly SoundStyle Default = new("ArknightsMod/Sounds/SkillActive1")
    {
        Volume = 0.5f,
        MaxInstances = 2
    };

    internal static void Play(Player player, bool automatic, bool? enabled = null)
        => Play(player, Default, automatic, enabled);

    // 特殊技能可显式指定 enabled，默认只在手动开启时播放。
    internal static void Play(Player player, in SoundStyle sound, bool automatic, bool? enabled = null)
    {
        if (!Main.dedServ && (enabled ?? !automatic))
            SoundEngine.PlaySound(sound, player.Center);
    }
}
