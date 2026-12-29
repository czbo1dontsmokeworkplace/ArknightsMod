using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;

namespace ArknightsMod.Content.NPCs.Enemy.Crazelyseon;

// Ordered by precedence within a game update. A row of blades has one attack
// sound, and its tell must still be audible under rapid minion hits.
internal enum EchoCue
{
    None, Hit, Shard, Seed, Rift, Bloom, Mine, Echo, Shade, Launch,
    Dash, Pressure, Spiral, Skyfall, Mirror, Sever, Crush, BlackSun,
    Lock, Draw, Infall, Fold, Unseal, Awaken, Rebirth, FinalDraw, FinalBreak
}

public sealed partial class Crazelyseon
{
    // Client-local and scoped to this spawn. Nothing is queued across beats.
    private EchoCue pendingCue;
    private Vector2 soundOrigin;
    private ulong soundFrame, nextHit, nextShard, nextEcho, nextAccent;
    private int hitVoice, shardVoice, lastOpen;

    public override void HitEffect(NPC.HitInfo hit)
    {
        if (hit.Damage > 0 && NPC.life > 1 && CanStabilize)
            Cue(EchoCue.Hit, NPC.Center);
    }

    internal void Cue(EchoCue cue, Vector2 at)
    {
        if (Main.dedServ || Main.gameMenu || !PermitsHazards) return;
        ulong now = Main.GameUpdateCount;
        if (soundFrame != now)
        {
            pendingCue = EchoCue.None;
            soundFrame = now;
        }
        // Only the secondary sounds have cooldowns. In particular a blade
        // crosses three beats after launch and needs its own impact.
        ulong earliest = cue switch
        {
            EchoCue.Hit => nextHit,
            EchoCue.Shard or EchoCue.Seed or EchoCue.Rift => nextShard,
            EchoCue.Echo => System.Math.Max(nextEcho, nextAccent),
            EchoCue.Bloom or EchoCue.Mine or EchoCue.Shade => nextAccent,
            _ => 0UL
        };
        if (cue < pendingCue || now < earliest) return;

        // In a wall of simultaneous projectiles, pan towards the nearest lane.
        if (cue == pendingCue && Main.LocalPlayer.DistanceSQ(at) >= Main.LocalPlayer.DistanceSQ(soundOrigin)) return;
        pendingCue = cue;
        soundOrigin = at;
    }

    internal void FlushSounds()
    {
        if (!PermitsHazards || Main.LocalPlayer.ghost ||
            Main.LocalPlayer.DistanceSQ(NPC.Center) > DisengageRange * DisengageRange) return;
        if (Stable > lastOpen && Stable >= Window - 16)
            Cue(EchoCue.Unseal, Main.LocalPlayer.Center);
        lastOpen = Stable;
        ulong now = Main.GameUpdateCount;
        EchoCue cue = pendingCue;
        pendingCue = EchoCue.None;
        if (soundFrame != now || cue == EchoCue.None || Attack == Move.Death && Tick < 0) return;

        if (cue == EchoCue.Hit) nextHit = now + 21;
        else if (cue <= EchoCue.Rift) nextShard = now + 18;
        else
        {
            // Hold back background chatter through the leading edge of the impact.
            if (cue == EchoCue.Echo) nextEcho = now + 29;
            nextAccent = now + (cue >= EchoCue.Sever ? 12u : 8u);
            nextHit = System.Math.Max(nextHit, now + 13);
            nextShard = System.Math.Max(nextShard, now + 12);
        }
        // Keep the bass and warnings audible when the body dashes off screen.
        Vector2 listener = Main.LocalPlayer.Center;
        Vector2 delta = soundOrigin - listener;
        float range = cue >= EchoCue.Sever ? 290f : 680f;
        Vector2 at = delta.LengthSquared() > range * range ? listener + delta.SafeNormalize(Vector2.Zero) * range : soundOrigin;
        float depth = (Phase - 1) * -.035f;
        switch (cue)
        {
            case EchoCue.Hit:
                PlayContact(at);
                break;
            case EchoCue.Shard:
                PlayShards(at);
                break;
            case EchoCue.Seed:
                Weapon("p_atk_nghtmrdisrsn_h", at, .45f, -.26f);
                break;
            case EchoCue.Rift:
                Accent(SoundID.DD2_DarkMageAttack, at, .65f, -.19f);
                break;
            case EchoCue.Bloom:
                Weapon("p_atk_iceprick_s", at, .34f, depth);
                break;
            case EchoCue.Mine:
                Weapon("p_imp_hylctrmx_h", at, .44f, -.38f);
                Accent(SoundID.DD2_MonkStaffGroundImpact, at, .44f, -.19f);
                break;
            case EchoCue.Echo:
                Accent(SoundID.DD2_SonicBoomBladeSlash, at, .85f, -.21f);
                break;
            case EchoCue.Shade:
                Weapon("p_atk_spiritbreak", at, .55f, -.33f);
                break;
            case EchoCue.Launch:
                Weapon("p_atk_nghtmrdisrsn_s", at, Attack == Move.Death ? .27f : .48f, depth);
                break;
            case EchoCue.Dash:
                Original("Rush", at, .61f, depth);
                break;
            case EchoCue.Pressure:
                Accent(SoundID.DD2_BetsyWindAttack, at, .72f, -.23f);
                break;
            case EchoCue.Spiral:
                Original("Fold", at, .55f, .10f);
                Accent(SoundID.DD2_BookStaffCast, at, .62f);
                break;
            case EchoCue.Skyfall:
                Original("TidalCrush", at, .63f, .19f);
                Accent(SoundID.DD2_MonkStaffGroundImpact, at, .48f, -.26f);
                break;
            case EchoCue.Mirror:
                Original("Refract", at, .61f, .20f);
                Weapon("p_imp_iceprick_s", at, .24f, -.21f);
                break;
            case EchoCue.Sever:
                Original("Sever", at, .72f, depth);
                Weapon("p_imp_goldsword_s", at, .29f, -.27f);
                break;
            case EchoCue.Crush:
                Original("TidalCrush", at, .76f, depth);
                Weapon("p_imp_spiritbreak", at, .28f, -.21f);
                break;
            case EchoCue.BlackSun:
                Original("BlackSun", at, .66f, depth);
                Accent(SoundID.DD2_SonicBoomBladeSlash, at, .80f, -.31f);
                break;
            case EchoCue.Lock:
                Original("Omen", at, .39f);
                break;
            case EchoCue.Draw:
                Original("TidalDraw", at, .46f);
                break;
            case EchoCue.Infall:
                Original("Undertow", at, .54f);
                break;
            case EchoCue.Fold:
                Original("Fold", at, .68f, depth);
                Weapon("p_skill_bound3_hit", at, .31f, -.36f);
                break;
            case EchoCue.Unseal:
                Accent(SoundID.DD2_DefenseTowerSpawn, at, .82f, .14f);
                Weapon("p_skill_bound3_end", at, .58f, .16f);
                break;
            case EchoCue.Awaken:
                Original("EventHorizon", at, .78f);
                break;
            case EchoCue.Rebirth:
                Original(Phase == 2 ? "EventHorizon" : "Refract", at, .78f, depth);
                Weapon("p_imp_iceprick_s", at, .29f, depth);
                break;
            case EchoCue.FinalDraw:
                Original("TidalDraw", at, .73f, .19f);
                break;
            case EchoCue.FinalBreak:
                Original("CoreFracture", at, .95f);
                break;
        }
    }

    // Small, short attacks on the shell. The rotation advances per audible
    // contact, not per damage instance, so fast weapons don't crowd out tells.
    private void PlayContact(Vector2 at)
    {
        switch (hitVoice++ % 10)
        {
            case 0: case 5: Original("Facet", at, .23f, -.12f, .22f); break;
            case 1: case 7: Accent(SoundID.DD2_LightningAuraZap, at, .54f, -.24f); break;
            case 2: Weapon("p_imp_ctlngvnl_d", at, .25f, .13f); break;
            case 3: case 8: Original("Knock", at, .21f, .12f, .16f); break;
            case 4: Weapon("p_imp_nghtmrdisrsn_h", at, .20f, .15f); break;
            case 6:
                // Once the moon opens, the shell sheds brittle crystal instead.
                if (Phase == 1) Accent(SoundID.NPCHit5, at, .16f, -.35f);
                else Accent(SoundID.DD2_CrystalCartImpact, at, .52f, -.14f);
                break;
            case 9: Weapon("p_imp_nghtmrdisrsn_s", at, .21f, -.06f); break;
        }
    }

    private void PlayShards(Vector2 at)
    {
        switch (shardVoice++ % 8)
        {
            case 0: case 4: case 6: Original("Sliver", at, .28f, .10f, .27f); break;
            case 1: Weapon("p_atk_iceprick_s", at, .25f, .18f); break;
            case 2: Accent(SoundID.DD2_BookStaffCast, at, .70f, .19f); break;
            case 3: Weapon("p_atk_nghtmrdisrsn_h", at, .35f, .22f); break;
            case 5: Accent(SoundID.Item8, at, .16f, -.29f); break;
            case 7: Accent(SoundID.DD2_DarkMageAttack, at, .62f, .16f); break;
        }
    }

    private const string OriginalPath = "ArknightsMod/Assets/Sounds/Crazelyseon/";
    private const string WeaponPath = "ArknightsMod/Sounds/Weapons1218/";
    private static void Original(string name, Vector2 at, float volume, float pitch = 0f, float variance = 0f) =>
        Accent(new SoundStyle(OriginalPath + name) { PitchVariance = variance }, at, volume, pitch);

    private static void Weapon(string name, Vector2 at, float volume, float pitch) =>
        Accent(new SoundStyle(WeaponPath + name) { PitchVariance = .08f }, at, volume, pitch);

    private static void Accent(SoundStyle sound, Vector2 at, float volume, float pitch = 0f) =>
        SoundEngine.PlaySound(sound with { Volume = volume, Pitch = pitch, MaxInstances = 2 }, at);
}
