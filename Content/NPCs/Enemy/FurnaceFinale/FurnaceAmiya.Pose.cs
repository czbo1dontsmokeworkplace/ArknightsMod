using System;
using ArknightsMod.Content.OperatorSupport;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.ID;

namespace ArknightsMod.Content.NPCs.Enemy.FurnaceFinale;

public sealed partial class FurnaceAmiya
{
    // Same actor renderer as Rosmontis. The two bosses never share a pose or an atlas.
    private AdvancedRig rig;
    private Vector2 handOffset;
    private int openingTick = -1;
    private const float Scale = .395f;
    private int Facing => side == 1 ? -1 : 1;
    private Vector2 Root => NPC.Center + new Vector2(0, 101);
    private int DeathTicks => lastRite ? 36 : 76;

    // Local Muzzle bone samples on the source attack events, also available on a
    // headless server. Only the graphics client needs to open the baked mesh.
    private Vector2 Muzzle
    {
        get
        {
            Vector2 local = Action switch {
                Act.Seven => new(0, -260),
                Act.Verdict when Unbound => new(200, -279.65f),
                Act.Bind => new(200, -334.75f),
                _ => Unbound ? new(36.59f, -309.73f) : new(143, -330)
            };
            return Root + local * new Vector2(Scale * Facing, Scale);
        }
    }

    private (string clip, float frame) Pose()
    {
        int t = Tick;
        string idle = Unbound ? "B_Idle" : "A_Idle";
        switch (Action)
        {
            case Act.Open:
                return t < 45 && !Unbound ? ("A_Blink_End", t * .855f) : (idle, t * .5f);
            case Act.Quills:
                return (Unbound ? "B_Attack" : "A_Attack", t % 90);
            case Act.Verdict:
                if (!Unbound) return ("A_Attack", t % 90);
                int wind = t % 90;
                return ("B_Skill_2", wind <= 45 ? wind * (25f / 45) : 25 + (wind - 45) * (34f / 44));
            case Act.Ravens:
                return (Unbound ? "B_Move" : "A_Move", t * .55f);
            case Act.Turn:
                if (t < 40) return ("Revive_Begin", t * 1.25f);
                if (t < 80) return ("Revive_Loop", (t - 40) * 1.5f);
                return ("Revive_End", (t - 80) * 1.25f);
            case Act.Seven:
                if (t < 45) return ("B_Skill_1", t);
                if (t < 215) return ("B_Skill_Loop", (t - 45) * .69f);
                return ("B_Skill_End", (t - 215) * .83f);
            case Act.Bind:
                return ("C_Start", t * .75f);
            case Act.Fall:
                return (lastRite ? "C_Die" : "B_Die", t);
            default:
                if (exposed) return (idle, t * .55f);
                if (t < 48) return (Unbound ? "B_Skill_Begin" : "A_Skill_Begin", t * 1.25f);
                if (t < Duration - 24) return (Unbound ? "B_Skill_Loop" : "A_Skill_Loop", (t - 48) * .68f);
                return (Unbound ? "B_Skill_End" : "A_Skill_End", (t - Duration + 24) * (Unbound ? .83f : .62f));
        }
    }

    public void PrepareActor(int cell)
    {
        if (Serial == 0 || !NPC.active) return;
        rig ??= new AdvancedRig("FurnaceAmiya");
        var (clip, t) = Pose();
        var animation = rig.Find(clip);
        if (!clip.EndsWith("_Loop", StringComparison.Ordinal) && !clip.EndsWith("_Idle", StringComparison.Ordinal)
            && !clip.EndsWith("_Move", StringComparison.Ordinal))
            t = Math.Min(t, animation.Frames.Length - 1);
        Vector2 scale = new(Scale * Facing, Scale);
        rig.Prepare(cell, animation, t, scale, 0);
        // Sample the same animation as the mesh. Muzzle stays authoritative
        // on the server and is still the exact point of release.
        handOffset = animation.Anchor(t % animation.Frames.Length) * scale;
    }

    // The client observes the replicated action after NPC AI. All timings
    // here are presentation only, including the remaining exposure arc.
    internal void ObserveCast()
    {
        if (!exposed || Action != Act.Relay) openingTick = -1;
        else if (openingTick < 0)
        {
            openingTick = Tick;
            FinaleArt.Accent(NPC.Center, -Vector2.UnitY, 4.2f);
            SoundEngine.PlaySound(SoundID.Item27 with { Volume = .57f, Pitch = -.58f }, NPC.Center);
        }
        if (Action == Act.Turn && Tick == 81)
            FinaleArt.Accent(NPC.Center, Vector2.UnitY, 6.4f);
        if (Action == Act.Fall && Tick == DeathTicks - 22)
        {
            FinaleArt.Accent(NPC.Center, -Vector2.UnitY, 4.5f);
            SoundEngine.PlaySound(SoundID.Item10 with { Volume = .50f, Pitch = -.54f }, NPC.Center);
        }
    }

    private void CastCue()
    {
        if (Action == Act.Open && Tick == 1 || Action == Act.Turn && Tick == 80)
            SoundEngine.PlaySound(SoundID.Item29 with { Volume = .62f, Pitch = -.45f }, NPC.Center);
        else if (Action == Act.Quills && Tick % 90 == 45 || Action == Act.Seven && Tick == 24)
            SoundEngine.PlaySound(SoundID.Item72 with { Volume = .48f, Pitch = -.28f }, Muzzle);
        else if (Action == Act.Ravens && Tick is 40 or 110 or 180)
            SoundEngine.PlaySound(SoundID.Item8 with { Volume = .48f, Pitch = -.64f }, NPC.Center);
    }

    public override void HitEffect(NPC.HitInfo hit)
    {
        if (!Main.dedServ && NPC.life <= 0 && Action != Act.Fall) FinaleArt.Splinters(NPC.Center, 24);
    }

    public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
    {
        if (NPC.IsABestiaryIconDummy) return true;
        if (rig == null || Serial == 0) return false;
        float opacity = 1 - Math.Clamp(retreat / 88f, 0, 1);
        if (Action == Act.Open) opacity *= Math.Min(1, Tick / 27f);
        if (Action == Act.Fall) opacity *= Math.Clamp((DeathTicks - Tick) / 19f, 0, 1);
        int t = Math.Max(0, Tick - 1);
        Vector2 center = NPC.Center;
        float turn = Action == Act.Turn ? MathF.Sin(t / 160f * MathHelper.Pi) : 0;
        float halo = Action == Act.Fall ? 1 - MathHelper.SmoothStep(0, 1, Tick / (float)(DeathTicks - 22))
            : Action == Act.Relay && exposed ? .35f : 1;
        FinaleArt.Aura(center, ground, Unbound, opacity * halo, turn);
        if (Action == Act.Open) FinaleArt.Arrival(center, t, opacity);
        if (Action == Act.Turn) FinaleArt.Reforge(center, t, opacity);
        if (Action == Act.Bind) FinaleArt.Coronation(center, t, opacity);
        if (Action == Act.Seven) FinaleArt.SevenLights(center, t, opacity);
        if (Action == Act.Relay)
        {
            if (exposed)
            {
                int elapsed = openingTick < 0 ? 0 : Math.Max(0, Tick - openingTick);
                int remaining = Math.Max(0, Duration - Tick);
                FinaleArt.BrokenCrown(center, elapsed, remaining, opacity);
            }
            else FinaleArt.Tethers(NPC, Serial, side, center, opacity);
        }

        rig.Draw(Root - screenPos, Color.Lerp(drawColor, Color.White, .91f) * opacity);

        if (Action == Act.Fall) FinaleArt.Farewell(center, Tick, DeathTicks);

        int lead = Action switch {
            Act.Quills or Act.Verdict => 45 - t % 90,
            Act.Seven => 24 - t,
            Act.Bind => 200 - t,
            Act.Redaction => (t < 70 ? 34 : 116) - t,
            Act.Relay when !exposed => 46 - t,
            _ => int.MaxValue
        };
        if (lead is >= -12 and <= 30)
        {
            Vector2 focus = Action switch {
                Act.Bind => Root + handOffset,
                Act.Relay or Act.Redaction => Muzzle,
                _ when lead > 0 => Root + handOffset,
                _ => Muzzle
            };
            FinaleArt.CastFocus(focus, Facing, lead, Unbound, opacity);
        }
        return false;
    }
}
