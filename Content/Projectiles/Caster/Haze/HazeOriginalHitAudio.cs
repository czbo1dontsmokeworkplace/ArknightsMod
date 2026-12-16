using System;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;
using Terraria;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.Caster.Haze;

// Original recordings are optional local sidecars and are not packaged in the mod.
internal sealed class HazeOriginalHitAudio : ModSystem
{
    private SoundEffect normal;
    private SoundEffect crimson;
    private bool initialized;

    internal static void Play(Projectile projectile, Vector2 position, bool isCrimson)
    {
        if (Main.dedServ || projectile.owner != Main.myPlayer || Main.soundVolume <= 0f)
            return;

        var bank = ModContent.GetInstance<HazeOriginalHitAudio>();
        if (!bank.initialized)
        {
            bank.initialized = true;
            bank.normal = bank.LoadLocal("p_atk_gmag_n");
            bank.crimson = bank.LoadLocal("p_imp_darkmag_n");
        }

        var clip = isCrimson ? bank.crimson : bank.normal;
        if (clip is null)
            return;

        Vector2 offset = position - Main.screenPosition - new Vector2(Main.screenWidth, Main.screenHeight) * .5f;
        float volume = Main.soundVolume * .72f * MathHelper.Clamp(1f - offset.Length() / 1450f, 0f, 1f);
        if (volume > .001f)
            clip.Play(volume, 0f, MathHelper.Clamp(offset.X / Math.Max(1, Main.screenWidth), -1f, 1f));
    }

    private SoundEffect LoadLocal(string cue)
    {
        var file = new FileInfo(Path.Combine(Main.SavePath, "ArknightsOperatorAudio", "FourStar", cue + ".wav"));
        try
        {
            if (!file.Exists || file.Length is < 44 or > 1_500_000)
                return null;

            using FileStream stream = file.OpenRead();
            return SoundEffect.FromStream(stream);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException
            or InvalidOperationException or NotSupportedException or FormatException)
        {
            Mod.Logger.Warn($"Haze original hit cue '{cue}' was skipped: {ex.GetType().Name}.");
            return null;
        }
    }

    public override void Unload()
    {
        normal?.Dispose();
        crimson?.Dispose();
        normal = crimson = null;
        initialized = false;
    }
}
