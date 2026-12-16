using System;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Items.Weapons.Sniper.Meteor;

// Original recordings are optional local sidecars and are not packaged in the mod.
internal enum MeteorCue { NormalContact, SkillOneRelease, SkillTwoStart }

internal sealed class MeteorOriginalAudio : ModSystem
{
    private SoundEffect normal;
    private SoundEffect skillTwo;
    private SoundEffect skillOne;
    private bool initialized;

    internal static bool TryPlay(int owner, Vector2 position, MeteorCue cue)
    {
        if (Main.dedServ || owner != Main.myPlayer || Main.soundVolume <= 0f)
            return false;

        var bank = ModContent.GetInstance<MeteorOriginalAudio>();
        if (!bank.initialized)
        {
            bank.initialized = true;
            bank.normal = bank.LoadLocal("p_atk_arrow_n");
            bank.skillTwo = bank.LoadLocal("b_char_atkboost");
            bank.skillOne = bank.LoadLocal("p_atk_arrow_h");
        }

        var clip = cue switch
        {
            MeteorCue.SkillOneRelease => bank.skillOne,
            MeteorCue.SkillTwoStart => bank.skillTwo,
            _ => bank.normal
        };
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
            Mod.Logger.Warn($"Meteor original cue '{cue}' was skipped: {ex.GetType().Name}.");
            return null;
        }
    }

    public override void Unload()
    {
        normal?.Dispose();
        skillTwo?.Dispose();
        skillOne?.Dispose();
        normal = skillTwo = skillOne = null;
        initialized = false;
    }
}

internal sealed class MeteorOriginalContact : GlobalProjectile
{
    public override bool InstancePerEntity => true;
    private bool fromMeteor;
    internal bool SuppressNormal;

    public override void OnSpawn(Projectile projectile, IEntitySource source)
    {
        fromMeteor = source is EntitySource_ItemUse_WithAmmo { Item.ModItem: MeteorBow };
    }

    public override void OnHitNPC(Projectile projectile, NPC target, NPC.HitInfo hit, int damageDone)
    {
        if (fromMeteor && !SuppressNormal && damageDone > 0 && projectile.owner == Main.myPlayer)
        {
            SuppressNormal = true;
            MeteorOriginalAudio.TryPlay(projectile.owner, target.Center, MeteorCue.NormalContact);
        }
    }
}