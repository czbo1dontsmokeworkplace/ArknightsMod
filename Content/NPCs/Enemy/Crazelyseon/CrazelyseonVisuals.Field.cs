using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace ArknightsMod.Content.NPCs.Enemy.Crazelyseon;

public sealed partial class CrazelyseonVisuals
{
    private static readonly Color Cyan = new(72, 255, 235);
    private const string TextRoot = "Mods.ArknightsMod.EchoField.";
    private int lastSerial, lastOpen;

    private static void DrawField(SpriteBatch batch, Crazelyseon boss, float time)
    {
        if (!boss.PermitsHazards || boss.Attack == Crazelyseon.Move.Death) return;
        Vector2 eye = boss.NPC.Center;
        float pulse = boss.FoldPulse;
        float rupture = Crazelyseon.Smooth((boss.Stable - Crazelyseon.Window + 42) / 42f);
        float intensity = Math.Max(Math.Max(rupture, pulse), boss.Curtain);
        Color tone = boss.Stable > 0 ? Cyan : PhaseTone(boss);
        // Counter-rotating caustics travel through the playfield on each fold.
        if (intensity > .01f)
        {
            Vector2 focus = pulse > 0 ? boss.FoldDestination : eye;
            for (int i = 0; i < 3; i++)
            {
                float radius = .18f + (1f - intensity) * .49f + .098f * i;
                Layer(batch, focus, new Vector2(2240, 980 + i * 262), time * .27f + i * 1.05f,
                    Material.Ring, time, i == 1 ? Iris : tone, intensity * .44f, radius, time * 1.6f, .19f);
            }
            Layer(batch, focus, new Vector2(138, 842), time * .21f, Material.Rift, time, tone, pulse * .83f);
        }
        if (boss.CanStabilize)
        {
            if (boss.Stable == 0)
            {
                Layer(batch, eye, new Vector2(168), time * .41f, Material.Mandorla, time,
                    Lilac, .84f, .72f, time * -.8f, 8);
                Layer(batch, eye, new Vector2(174), 0, Material.Ring, time, Iris, .88f, .74f, time, .14f);
            }
            else
            {
                Layer(batch, eye, new Vector2(172 + 478 * (1 - rupture)), 0, Material.Ring, time,
                    Cyan, rupture, .83f, -time, .32f);
                Layer(batch, eye, new Vector2(131), 0, Material.Ring, time, Cyan, .96f, .82f,
                    -MathHelper.PiOver2, MathHelper.PiOver2 * (1f - boss.Stable / (float)Crazelyseon.Window));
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
                Layer(batch, d.Center, new Vector2(960), 0, Material.Ring, time,
                    Cyan, rupture, .875f * (1 - rupture));
            }
            if (!InView(d.Center, 146)) continue;
            Color tint = ready ? Cyan : linked ? Iris : new Color(113, 125, 176);
            float alpha = ready || linked ? 1f : .5f;
            if (ready)
                Layer(batch, d.Center, new Vector2(194), 0, Material.Ring, time, tint, .71f,
                    Crazelyseon.UseRadius / 97f, time);
            Layer(batch, d.Center, new Vector2(46, 94), 0, Material.Core, time, tint, alpha);
            Layer(batch, d.Center, new Vector2(93), MathHelper.PiOver4, Material.Mandorla, time,
                tint, alpha, .72f, time * .45f, 4);
            for (int j = 0; j < 2; j++)
                Layer(batch, d.Center, new Vector2(122, 38), (j == 0 ? 1 : -1) * (.45f + .19f * MathF.Sin(time * 3)),
                    Material.Ring, time, tint, alpha, .77f, time);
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
        if (id < 0 || p.dead || Main.npc[id].ModNPC is not Crazelyseon { PermitsHazards: true } boss ||
            boss.Attack == Crazelyseon.Move.Death || p.DistanceSQ(boss.NPC.Center) > Crazelyseon.DisengageRange * Crazelyseon.DisengageRange) return;
        if (lastSerial != boss.Serial) { lastSerial = boss.Serial; lastOpen = 0; }
        if (boss.Stable > lastOpen && boss.Stable >= Crazelyseon.Window - 16)
            Crazelyseon.Play(SoundID.Item4 with { Pitch = -.44f, Volume = .88f }, p.Center);
        lastOpen = boss.Stable;
        int soonest = int.MaxValue;
        float nearest = float.MaxValue;
        Vector2 route = default;
        foreach (var d in boss.Devices)
        {
            float dist = p.DistanceSQ(d.Center);
            if (d.Cooldown > soonest || (d.Cooldown == soonest && dist >= nearest)) continue;
            soonest = d.Cooldown;
            nearest = dist;
            route = d.Center - p.Center;
        }
        bool open = boss.Stable > 0;
        string key = !boss.CanStabilize ? "Reform" : open ? "Open" : soonest > 0 ? "Cooldown" : "Shield";
        string label = Language.GetTextValue(TextRoot + key, ((open ? boss.Stable : soonest) + 59) / 60);
        Vector2 pos = new(Main.screenWidth / Main.UIScale * .5f, Main.screenHeight / Main.UIScale * .16f);
        Utils.DrawBorderString(spriteBatch, label, pos, open ? Lilac : Cyan, .96f, .5f, .5f);
        if (p.GetModPlayer<NurseryExposure>().Exposed)
            Utils.DrawBorderString(spriteBatch, Language.GetTextValue(TextRoot + "Exposed"),
                pos + Vector2.UnitY * 26, Lilac, .87f, .5f, .5f);
        if (!boss.CanStabilize || open || soonest > 0 || nearest < 120 * 120) return;
        Vector2 axis = route.SafeNormalize(Vector2.UnitX);
        Vector2 tip = Vector2.Transform(p.Center - Main.screenPosition, Main.GameViewMatrix.ZoomMatrix) / Main.UIScale + axis * 78;
        for (int side = -1; side <= 1; side += 2)
            spriteBatch.Draw(Terraria.GameContent.TextureAssets.MagicPixel.Value, tip, new Rectangle(0, 0, 1, 1),
                Cyan, axis.ToRotation() + side * .56f, new Vector2(1, .5f), new Vector2(15, 3), SpriteEffects.None, 0);
    }
}
