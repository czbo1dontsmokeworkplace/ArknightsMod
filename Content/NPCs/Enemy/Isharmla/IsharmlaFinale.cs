using Microsoft.Xna.Framework;
using Terraria;

namespace ArknightsMod.Content.NPCs.Enemy.Isharmla;

internal static class IsharmlaFinale
{
    // Transition counts down. The attack clock starts at zero when it ends.
    internal const int PullTicks = 75, SweepTicks = 108, DrainTicks = 90;
    internal const int DissolveTicks = PullTicks + SweepTicks + DrainTicks;
    internal const int Opening = IsharmlaDragon.FinalBreathPatternLength;
    internal const int Phrase = 300;
    internal const int Coda = Opening + 4 * Phrase;
    internal const int DragonExitAt = Coda + 810;
    internal static int Elapsed(Isharmla boss) => Isharmla.FinaleTransitionTicks +
        (boss.Transition > 0 ? -boss.Transition : boss.Timer);

    internal static Isharmla For(Player player, bool includeDead = false)
    {
        if (Main.gameMenu || player is not { active: true } || !includeDead && (player.dead || player.ghost))
            return null;
        var boss = IsharmlaWorld.ActiveBoss();
        return boss is { Initialized: true, Stage: TideStage.Finale, Victorious: false, NPC: { active: true, life: > 0 } }
            && boss.Timer < IsharmlaRules.FinaleTime && player.DistanceSQ(boss.NPC.Center) < 5800f * 5800f ? boss : null;
    }

    // All three parts of the opening breath are also used in regular
    // combat. Check the projectile's own encounter after a successful hit.
    internal static void OnBreathHit(Isharmla boss, Player target, Player.HurtInfo info)
    {
        if (boss is { Stage: TideStage.Finale, Transition: 0 } &&
            !Main.dedServ && target.whoAmI == Main.myPlayer && !target.dead && info.Damage > 0)
            target.KillMe(info.DamageSource, info.Damage, info.HitDirection, info.PvP);
    }
}

public sealed partial class Isharmla
{
    // Four currents between the three-way discharge and the dragon breaking up.
    // Their gaps are locked to a snapshot; the player can cross the safe lane
    // even if they reverse direction during a warning.
    private void RunFinaleCurrents(Player player)
    {
        int elapsed = Timer - IsharmlaFinale.Opening;
        int phrase = elapsed / IsharmlaFinale.Phrase;
        int beat = elapsed % IsharmlaFinale.Phrase;
        if (beat == 0)
        {
            if (Authority)
            {
                Aim = IsharmlaRules.BoundedAim(player.Center);
                NPC.netUpdate = true;
            }
            IsharmlaPresentation.Cue(5, NPC.Center);
        }
        if (!Authority) return;
        if (phrase is 0 or 2)
        {
            // Rising undertow, then an oblique return. Alternate which side
            // of the centre is open, allowing a full second to change lanes.
            if (beat > 144 || beat % 72 != 0) return;
            int wave = beat / 72;
            Vector2 axis = (-Vector2.UnitY).RotatedBy(phrase == 0 ? 0 : .72f);
            Vector2 normal = new(-axis.Y, axis.X);
            float shift = (wave == 1 ? 1 : -1) * 112f;
            for (int i = -7; i <= 7; i++)
            {
                float offset = i * 108f;
                if (System.Math.Abs(offset - shift) < 148) continue;
                SpawnShot(TideShot.Canticle, Aim - axis * 690 + normal * offset,
                    axis * 10f, TideDamage.Spray, 50, duration: 150, style: IsharmlaHazard.VoiceCurtainStyle);
            }
        }
        else
        {
            // Two broken rings close on the same mark. Leave opposing doors
            // through the ring and end each shot before it reaches the centre.
            if (beat is not (0 or 114)) return;
            float turn = (phrase == 1 ? .35f : -.55f) + (beat == 0 ? 0 : .92f);
            for (int i = 0; i < 24; i++)
            {
                if (i % 12 is 0 or 1 or 11) continue;
                Vector2 radial = (turn + MathHelper.TwoPi * i / 24).ToRotationVector2();
                SpawnShot(TideShot.Canticle, Aim + radial * 880, -radial * 7.8f,
                    TideDamage.Spray, 58, duration: 96, style: IsharmlaHazard.VoiceCurtainStyle);
            }
        }
    }
}
