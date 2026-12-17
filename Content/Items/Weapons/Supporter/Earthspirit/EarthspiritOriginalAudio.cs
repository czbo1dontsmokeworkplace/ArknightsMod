using System;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Items.Weapons.Supporter.Earthspirit;

// Original recordings are optional local sidecars and are not packaged in the mod.
internal sealed class EarthspiritOriginalAudio : ModSystem
{
    private SoundEffect normal;
    private SoundEffect skill;
    private bool initialized;

    internal static bool TryPlay(int owner, Vector2 position, bool skillStart)
    {
        if (Main.dedServ || owner != Main.myPlayer || Main.soundVolume <= 0f)
            return false;

        var bank = ModContent.GetInstance<EarthspiritOriginalAudio>();
        if (!bank.initialized)
        {
            bank.initialized = true;
            bank.normal = bank.LoadLocal("p_imp_darkmag_n");
            bank.skill = bank.LoadLocal("b_char_tactboost");
        }

        var clip = skillStart ? bank.skill : bank.normal;
        if (clip is null)
            return false;

        Vector2 offset = position - Main.screenPosition - new Vector2(Main.screenWidth, Main.screenHeight) * .5f;
        float volume = Main.soundVolume * .72f * MathHelper.Clamp(1f - offset.Length() / 1450f, 0f, 1f);
        if (volume <= .001f)
            return false;

        clip.Play(volume, 0f, MathHelper.Clamp(offset.X / Math.Max(1, Main.screenWidth), -1f, 1f));
        return true;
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
            Mod.Logger.Warn($"Earthspirit original cue '{cue}' was skipped: {ex.GetType().Name}.");
            return null;
        }
    }

    public override void Unload()
    {
        normal?.Dispose();
        skill?.Dispose();
        normal = skill = null;
        initialized = false;
    }
}

internal sealed class EarthspiritOriginalProjectileAudio : GlobalProjectile
{
    public override bool InstancePerEntity => true;
    private bool playOnHit;

    public override void OnSpawn(Projectile projectile, IEntitySource source)
    {
        playOnHit = projectile.type == ProjectileID.MagicMissile
            && source is EntitySource_ItemUse itemUse && itemUse.Item.ModItem is EarthspiritWand;
    }

    public override void OnHitNPC(Projectile projectile, NPC target, NPC.HitInfo hit, int damageDone)
    {
        if (!playOnHit || damageDone <= 0)
            return;

        playOnHit = false;
        EarthspiritOriginalAudio.TryPlay(projectile.owner, target.Center, false);
    }
}