using System;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Items.Weapons.Supporter.Beanstalk;

// These original cues are optional local files, not mod assets.
internal sealed class BeanstalkOriginalAudio : ModSystem
{
    private bool initialized;
    private SoundEffect impact;
    private SoundEffect skill;

    internal static bool TryPlay(int owner, Vector2 world, bool skillStart)
    {
        if (Main.dedServ || owner != Main.myPlayer || Main.soundVolume <= 0f)
            return false;

        var bank = ModContent.GetInstance<BeanstalkOriginalAudio>();
        if (!bank.initialized)
        {
            bank.initialized = true;
            bank.impact = bank.LoadLocal("p_imp_crossbow_n");
            bank.skill = bank.LoadLocal("b_char_tactboost");
        }

        var clip = skillStart ? bank.skill : bank.impact;
        if (clip is null)
            return false;

        Vector2 offset = world - Main.screenPosition - new Vector2(Main.screenWidth, Main.screenHeight) * .5f;
        float volume = Main.soundVolume * .72f * MathHelper.Clamp(1f - offset.Length() / 1450f, 0f, 1f);
        return volume > .001f && clip.Play(volume, 0f,
            MathHelper.Clamp(offset.X / Math.Max(1, Main.screenWidth), -1f, 1f));
    }

    private SoundEffect LoadLocal(string cue)
    {
        try
        {
            var file = new FileInfo(Path.Combine(Main.SavePath, "ArknightsOperatorAudio", "FourStar", cue + ".wav"));
            if (!file.Exists || file.Length is < 44 or > 1_500_000)
                return null;
            using FileStream stream = file.OpenRead();
            return SoundEffect.FromStream(stream);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException
            or InvalidOperationException or NotSupportedException or FormatException)
        {
            Mod.Logger.Warn($"Beanstalk original cue '{cue}' was skipped: {ex.GetType().Name}.");
            return null;
        }
    }

    public override void Unload()
    {
        impact?.Dispose();
        skill?.Dispose();
        impact = skill = null;
        initialized = false;
    }
}

internal sealed class BeanstalkOriginalImpact : GlobalProjectile
{
    public override bool InstancePerEntity => true;
    private bool fromBeanstalk;

    public override void OnSpawn(Projectile projectile, IEntitySource source)
    {
        fromBeanstalk = source is EntitySource_ItemUse_WithAmmo { Item.ModItem: BeanstalkOrb };
    }

    public override void OnHitNPC(Projectile projectile, NPC target, NPC.HitInfo hit, int damageDone)
    {
        if (fromBeanstalk && damageDone > 0)
            BeanstalkOriginalAudio.TryPlay(projectile.owner, target.Center, skillStart: false);
    }
}
