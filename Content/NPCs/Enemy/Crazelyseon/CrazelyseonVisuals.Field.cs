using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Localization;
using Terraria.ModLoader;

namespace ArknightsMod.Content.NPCs.Enemy.Crazelyseon;

public sealed partial class CrazelyseonVisuals
{
    private static readonly Color Cyan = new(72, 255, 235);
    private const string TextRoot = "Mods.ArknightsMod.EchoField.";

    private int guidedDevice = -1;

    // A local route to one usable device. Hold the choice near a bisector
    // so a few pixels of wing movement cannot flip the whole path.
    private void UpdateDeviceGuide(Crazelyseon boss)
    {
        Player p = Main.LocalPlayer;
        int previous = guidedDevice;
        guidedDevice = -1;
        if (boss is not { CanStabilize: true, Stable: 0 } || !p.active || p.dead || p.ghost ||
            p.DistanceSQ(boss.NPC.Center) > Crazelyseon.DisengageRange * Crazelyseon.DisengageRange) return;
        float best = float.MaxValue;
        for (int i = 0; i < boss.Devices.Length; i++)
        {
            var d = boss.Devices[i];
            if (d.Cooldown > 0 || d.Center == Vector2.Zero) continue;
            float distance = p.Distance(d.Center);
            if (distance <= Crazelyseon.UseRadius)
            {
                guidedDevice = i;
                return;
            }
            float cost = distance - (i == previous ? 48f : 0f);
            if (cost >= best) continue;
            guidedDevice = i;
            best = cost;
        }
    }

    private void DrawField(SpriteBatch batch, Crazelyseon boss, float time, float mirror)
    {
        if (!boss.PermitsHazards || boss.Attack == Crazelyseon.Move.Death) return;
        Vector2 eye = boss.NPC.Center;
        float pulse = boss.FoldPulse;
        float rupture = Crazelyseon.Smooth((boss.Stable - Crazelyseon.Window + 42) / 42f);
        if (pulse > .01f)
        {
            Color tone = boss.Stable > 0 ? Cyan : PhaseTone(boss);
            Vector2 focus = boss.FoldDestination;
            Infall(batch, focus, 1140, time, tone, pulse * .77f * (1 - mirror), pulse, 1.18f);
            Layer(batch, focus, new Vector2(138, 842), time * .21f, Material.Rift, time, tone, pulse * .83f);
        }
        if (boss.CanStabilize)
        {
            if (boss.Stable == 0)
            {
                Layer(batch, eye, new Vector2(168), time * .41f, Material.Mandorla, time,
                    Lilac, .84f, .72f, time * -.8f, 8);
            }
            else
            {
                // A shrinking cyan crown and the numeric timer communicate
                // the open window without implying a passage through the body.
                float remaining = boss.Stable / (float)Crazelyseon.Window;
                Infall(batch, eye, 730, time, Cyan, rupture * .76f, rupture, -.63f);
                Layer(batch, eye, new Vector2(138 + 36 * remaining), 0, Material.Mandorla, time,
                    Cyan, .65f + .34f * remaining, .64f, time * .77f, 6, remaining);
            }
        }

        foreach (var soil in boss.Soil)
        {
            if (soil.Center == Vector2.Zero || !InView(soil.Center, 144)) continue;
            float open = 1 - soil.Delay / (float)Crazelyseon.BloomDelay;
            Color petals = soil.Delay == 0 ? Violet : Lilac;
            Layer(batch, soil.Center, new Vector2(208), 0, Material.Ring, time,
                petals, .95f, Crazelyseon.SoilRadius / 104f, time, 0, open);
            Layer(batch, soil.Center, new Vector2(170), 0, Material.Knot, time, Violet, .42f * open);
            Layer(batch, soil.Center, new Vector2(64 + 138 * open), -.42f * time, Material.Mandorla,
                time, petals, .8f, .55f, time * .38f, 9, open);
            if (soil.Delay > 0)
                Layer(batch, soil.Center, new Vector2(208), 0, Material.Ring, time, Iris, .86f, .84f * open);
        }

        // Draw beneath the device, attack telegraphs and projectiles. The
        // same world transform keeps the endpoints fixed through camera kicks.
        if (guidedDevice >= 0 && boss.CanStabilize && boss.Stable == 0)
        {
            Vector2 start = Main.LocalPlayer.Center;
            var target = boss.Devices[guidedDevice];
            Vector2 delta = target.Center - start;
            float span = delta.Length();
            if (target.Cooldown == 0 && span > Crazelyseon.UseRadius)
                Layer(batch, start + delta * .5f, new Vector2(span, 72f), delta.ToRotation(),
                    Material.DeviceGuide, time, Cyan, Crazelyseon.Smooth((span - Crazelyseon.UseRadius) / 46f));
        }
        for (int i = 0; i < boss.Devices.Length; i++)
        {
            var d = boss.Devices[i];
            bool ready = d.Cooldown == 0 && boss.CanStabilize && boss.Stable == 0;
            bool linked = boss.Stable > 0 && boss.LastDevice == i;
            if (linked && rupture > 0)
            {
                Vector2 delta = eye - d.Center;
                Layer(batch, (d.Center + eye) * .5f, new Vector2(delta.Length(), 51), delta.ToRotation(),
                    Material.Fracture, time, Cyan, rupture * .7f, .08f, 0, live: 1);
                Infall(batch, d.Center, 820, time, Cyan, rupture, rupture, 1.44f);
            }
            if (!InView(d.Center, 146)) continue;
            Color tint = ready ? Cyan : linked ? Iris : new Color(113, 125, 176);
            float alpha = ready || linked ? 1f : .5f * (1 - mirror);
            if (ready)
                Layer(batch, d.Center, new Vector2(194), 0, Material.Ring, time, tint, i == guidedDevice ? 1f : .71f,
                    Crazelyseon.UseRadius / 97f, time);
            Layer(batch, d.Center, new Vector2(46, 94), 0, Material.Core, time, tint, alpha);
            Layer(batch, d.Center, new Vector2(93), MathHelper.PiOver4, Material.Mandorla, time,
                tint, alpha, .72f, time * .45f, 4);
            if (d.Charge > 0)
                Layer(batch, d.Center, new Vector2(194), 0, Material.Ring, time, Color.White, 1,
                    .845f * (1f - d.Charge / (float)Crazelyseon.Attune));
        }
    }

    private static void DrawDeviceLabels(SpriteBatch batch, Crazelyseon boss)
    {
        if (!boss.CanStabilize) return;
        foreach (var d in boss.Devices)
            if (d.Cooldown > 0 && InView(d.Center, 110))
                Utils.DrawBorderString(batch, ((d.Cooldown + 59) / 60).ToString(),
                    d.Center - Main.screenPosition - Vector2.UnitY * 61f, Ice, .74f, .5f, .5f);
    }

    public override void PostDrawInterface(SpriteBatch spriteBatch)
    {
        int id = NPC.FindFirstNPC(ModContent.NPCType<Crazelyseon>());
        Player p = Main.LocalPlayer;
        if (id < 0 || p.dead || p.ghost || Main.npc[id].ModNPC is not Crazelyseon { PermitsHazards: true } boss ||
            p.DistanceSQ(boss.NPC.Center) > Crazelyseon.DisengageRange * Crazelyseon.DisengageRange) return;
        // Keep the rule where the device hint was. Leave the first blade's
        // actual aim point and the space vacated by the hearts unobstructed.
        float width = Main.screenWidth / Main.UIScale, height = Main.screenHeight / Main.UIScale;
        Vector2 pos = new(width * .5f, width >= 1220 ? Math.Max(24, height * .04f) : Math.Max(86, height * .10f));
        if (boss.Attack == Crazelyseon.Move.Death)
        {
            if (boss.HeartBeat < Crazelyseon.HeartBreak || Crazelyseon.FinaleFor(p) != boss) return;
            int left = (int)MathF.Ceiling((Crazelyseon.FinaleLength - boss.Tick) / (float)Crazelyseon.TicksPerSecond);
            float fade = Ease(boss.HeartBeat, Crazelyseon.HeartBreak, Crazelyseon.HeartBreak + 9);
            string warning = boss.Tick < 0 || boss.CutCount > 0 ? Language.GetTextValue(TextRoot + "FinaleWarningStart")
                : Language.GetTextValue(TextRoot + "FinaleWarning", left);
            Utils.DrawBorderString(spriteBatch, warning,
                pos, Color.Lerp(Color.White, Lilac, fade) * fade, 1.16f - .17f * fade, .5f, .5f);
            return;
        }
        // Keep arrival and the entire mirrored transition free of field text.
        if (!boss.CanStabilize) return;
        // While shielded the conveyor is the only navigation cue.
        if (boss.Stable > 0)
            Utils.DrawBorderString(spriteBatch, Language.GetTextValue(TextRoot + "Open", (boss.Stable + 59) / 60),
                pos, Lilac, .96f, .5f, .5f);
        if (p.GetModPlayer<NurseryExposure>().Exposed)
            Utils.DrawBorderString(spriteBatch, Language.GetTextValue(TextRoot + "Exposed"),
                pos + Vector2.UnitY * 26, Lilac, .87f, .5f, .5f);
    }
}
