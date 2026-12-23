using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;

namespace ArknightsMod.Content.NPCs.Enemy.Isharmla;

public sealed partial class IsharmlaHazard
{
    private bool Tempest => Kind is TideShot.StormVeil or TideShot.StormBolt or TideShot.SeaFunnel or TideShot.SurgeColumn;

    private bool TempestArmed(int time) => Kind switch
    {
        TideShot.StormBolt => time is >= 0 and < 10,
        TideShot.SeaFunnel => time >= 12 && time < Duration - 15,
        TideShot.SurgeColumn => time >= 3 && time < Duration - 11,
        _ => false
    };

    private float TempestReach(int time)
    {
        float progress = Kind switch
        {
            TideShot.SurgeColumn => IsharmlaRules.Smooth((time + 2) / 23f),
            TideShot.SeaFunnel => IsharmlaRules.Smooth((time + 2) / 29f),
            _ => 1
        };
        return progress * Length;
    }

    private bool TempestCollision(Rectangle hitbox)
    {
        int time = Age - Delay;
        if (!TempestArmed(time)) return false;
        float distance = 0;
        Vector2 start = Projectile.Center;
        Vector2 end = start + Direction * TempestReach(time);
        if (Kind != TideShot.SeaFunnel)
            return Collision.CheckAABBvLineCollision(hitbox.TopLeft(), hitbox.Size(), start, end, Width, ref distance);
        // Match the expanding footprint; the mouth is wider than the base.
        for (int i = 0; i < 4; i++)
        {
            float from = i * .25f, to = (i + 1) * .25f;
            if (Collision.CheckAABBvLineCollision(hitbox.TopLeft(), hitbox.Size(), Vector2.Lerp(start, end, from),
                Vector2.Lerp(start, end, to), Width * MathHelper.Lerp(.40f, 1, (from + to) * .5f), ref distance))
                return true;
        }
        return false;
    }

    private void TempestParticles(int time)
    {
        if (Main.dedServ || time < 0 || Kind == TideShot.StormVeil) return;
        Vector2 at = Projectile.Center;
        if (time == 0)
        {
            if (Kind == TideShot.StormBolt)
                SoundEngine.PlaySound(SoundID.DD2_LightningBugZap with { Volume = .55f, MaxInstances = 1 }, at + Direction * 650);
            else
            {
                TidalParticles.Splash(at, true, Kind == TideShot.SeaFunnel ? 1.2f : .85f);
                IsharmlaPresentation.Cue(4, at);
            }
        }
        if (TempestArmed(time) && time % 4 == 0)
        {
            float section = .12f + ((time * .071f + (Projectile.identity & 7) * .13f) % .73f);
            Vector2 stream = Direction.SafeNormalize(-Vector2.UnitY);
            IsharmlaWaterDebris.NativeTrail(at + stream * (TempestReach(time) * section), stream * 6,
                time % 8 == 0, false, .93f, .85f);
        }
        if (Kind is not (TideShot.StormBolt or TideShot.StormVeil) && time % 6 == 0)
        {
            float reach = TempestReach(time);
            Vector2 offset = new(Main.rand.NextFloat(-Width * .34f, Width * .34f), -Main.rand.NextFloat() * reach);
            TidalParticles.Emit(TideParticle.Foam, at + offset,
                new Vector2(Main.rand.NextFloat(-1.4f, 1.4f), -Main.rand.NextFloat(3, 9)),
                new Vector2(4, 8), IsharmlaVisuals.Crest, 19);
        }
    }

    private void DrawTempest()
    {
        int time = Age - Delay;
        Vector2 at = Projectile.Center;
        float age = Math.Max(0, time);
        float fade = IsharmlaRules.Smooth((Duration - age) / 15f);
        if (Kind == TideShot.StormVeil)
        {
            float envelope = IsharmlaRules.Envelope(age, 0, Duration, 44);
            // Muted distant clouds and floating flecks form atmosphere only. Avoid the
            // double-rail silhouettes reserved for threats.
            for (int i = 0; i < 3; i++)
                IsharmlaVisuals.DrawField(at + new Vector2(i * 700 - 700 + age * Style * .7f, -575 - i * 44),
                    new Vector2(990, 222), .04f, new Color(78, 135, 232) * (.23f * envelope), "Cloud");
            for (int i = 0; i < 14; i++)
            {
                float u = ((i * .137f + age * .0019f) % 1) - .5f;
                Vector2 p = at + new Vector2(u * 2350, -365 + MathF.Sin(i * 4.38f + age * .009f) * 135);
                IsharmlaVisuals.Orb(p, new Vector2(5 + i % 4), IsharmlaVisuals.Cyan * (.29f * envelope));
            }
            return;
        }

        Color tint = IsharmlaVisuals.ShotBlue;
        if (time < 0)
        {
            float warning = IsharmlaRules.Smooth(Age / (float)Math.Max(1, Delay));
            Vector2 mid = at + Direction * (Length * .5f);
            // Discussed rail style is kept for body dashes. Storm warnings are a soft
            // charged volume, so a pending strike doesn't look like two rigid pipes.
            IsharmlaVisuals.DrawField(mid, new Vector2(Length, Width * 1.62f), Direction.ToRotation(),
                tint * (.40f + warning * .53f), "TempestCharge", IsharmlaVisuals.WarningBrightness);
            Vector2 source = Kind == TideShot.StormBolt ? at + Direction * Math.Min(Length * .14f, 95) : at;
            IsharmlaVisuals.Orb(source, new Vector2(Math.Min(75, Width * .62f + 16), 17 + warning * 11),
                tint * (.20f + warning * .46f));
            return;
        }

        if (Kind == TideShot.StormBolt)
        {
            float flash = (1 - IsharmlaRules.Smooth(time / (float)Duration)) * fade;
            IsharmlaVisuals.LuminousBeam(at, Direction, Length, Width * 2.25f, flash,
                "TempestBolt", .11f + Math.Abs(Style % 37) / 37f);
            return;
        }
        float reach = TempestReach(time);
        if (reach < 2) return;
        Vector2 end = at + Direction * reach;
        bool funnel = Kind == TideShot.SeaFunnel;
        float energy = fade * (TempestArmed(time) ? 1 : .47f);
        if (funnel)
        {
            IsharmlaVisuals.DrawField((at + end) * .5f, new Vector2(reach, Width * 1.30f),
                Direction.ToRotation(), tint * (.95f * energy), "TempestFunnel");
        }
        else
        {
            IsharmlaVisuals.DrawField((at + end) * .5f, new Vector2(reach, Width * 1.20f),
                Direction.ToRotation(), tint * (.98f * energy), "TempestSurge", lightOnly: true);
            IsharmlaVisuals.LuminousBeam(at, Direction, reach, Width * .90f, energy * .56f);
            for (int i = -2; i <= 2; i++)
            {
                float lift = MathF.Sin(time * .33f + i * 2.3f) * 6;
                Vector2 crest = end + new Vector2(i * Width * .18f, 9 + Math.Abs(i) * 4 + lift);
                IsharmlaVisuals.Orb(crest, new Vector2(Width * .65f, 43 - Math.Abs(i) * 4),
                    Color.Lerp(tint, Color.White, .48f) * (.49f * energy));
            }
            IsharmlaVisuals.Orb(at, new Vector2(Width * 1.5f, 29), tint * (.44f * energy));
        }
    }
}
