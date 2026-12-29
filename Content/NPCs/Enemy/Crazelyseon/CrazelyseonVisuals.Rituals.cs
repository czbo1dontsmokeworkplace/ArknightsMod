using System;
using ContourMask = ArknightsMod.Content.NPCs.Enemy.Isharmla.IsharmlaDragonRim;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;

namespace ArknightsMod.Content.NPCs.Enemy.Crazelyseon;

public sealed partial class CrazelyseonVisuals
{
    private static Color PhaseTone(Crazelyseon boss) => boss.Phase switch
    {
        1 => Ice, 2 => Violet, 3 => ArcBlue, 4 => Iris, _ => Violet
    };

    private static void DrawSpiralMap(SpriteBatch batch, System.Collections.Generic.List<CrazelyseonHazard> shots, float time)
    {
        CrazelyseonHazard first = null;
        int count = 0;
        foreach (var h in shots)
        {
            if (h.Kind != HazardKind.Spiral) continue;
            first ??= h;
            count++;
        }
        // Missing lanes (network arrival, projectile cap) retain the per-core
        // cue instead of projecting hazards that may not exist.
        if (first?.Parent is not { } owner) return;
        int lanes = owner.Attack switch
        {
            Crazelyseon.Move.TidalLock => 7,
            Crazelyseon.Move.Eclipse => 8,
            Crazelyseon.Move.InwardSpiral when owner.Tick > 143 => 8,
            _ => 6
        };
        if (count != lanes) return;
        float progress = MathHelper.Clamp(first.FlightTime / (CrazelyseonHazard.SpiralTravel - 1f), 0, 1);
        float strength = Crazelyseon.Smooth(first.Age / 13f) * (1 - progress * .72f) *
            Crazelyseon.Smooth((first.Lifetime - first.Age) / 17f);
        Layer(batch, first.Projectile.Center, new Vector2((CrazelyseonHazard.SpiralOuter + 43f) * 2), 0, Material.SpiralMap, time,
            first.Turn > 0 ? Iris : Ice, strength * .75f,
            CrazelyseonHazard.SpiralRefuge, first.Turn, count, progress);
    }

    private static void DrawMirrorSprite(SpriteBatch batch, CrazelyseonHazard h, Texture2D sprite)
    {
        float fade = Crazelyseon.Smooth(h.Age / 22f) * Crazelyseon.Smooth((h.Lifetime-h.Age)/17f);
        DrawShadeBody(batch, h.MirrorAt(h.FlightTime), sprite, fade);
    }

    private static void DrawShadeBody(SpriteBatch batch, Vector2 center, Texture2D sprite, float fade)
    {
        Vector2 eye = sprite.Size() * new Vector2(100f / 204f, 138f / 218f);
        Vector2 at = center - Main.screenPosition;
        float scale = CrazelyseonHazard.MirrorRadius * 2.56f / sprite.Width;
        Texture2D silhouette = ContourMask.Mask(sprite);
        batch.Draw(silhouette, at, null, Violet * (.87f * fade), 0, eye + new Vector2(ContourMask.Pad),
            scale, SpriteEffects.FlipHorizontally, 0);
        batch.Draw(sprite, at, null, new Color(190, 159, 255) * (.84f * fade), 0,
            eye, scale, SpriteEffects.FlipHorizontally, 0);
    }

    private void DrawPhaseCrown(SpriteBatch batch, Crazelyseon boss, float time)
    {
        float fold = boss.Curtain;
        if (fold < .01f && !boss.IsRitual && !boss.IsGarden) return;
        float power = boss.ChargeGlow;
        float slip = 1 - boss.FoldVisibility;
        float open = Math.Max(fold, power);
        Vector2 center = VisualCenter(boss);
        Color tone = Color.Lerp(PhaseTone(boss), BurstRed, BurstStrength);
        if (slip > .001f)
            Layer(batch, center, new Vector2(128 + 36 * slip, 281), boss.NPC.rotation,
                Material.Rift, time, Ice, slip, live: slip);
        // The eye stays clear while petals split from the dark disk.
        float diameter = 185 + 40 * power + 136 * fold;
        Layer(batch, center, new Vector2(diameter, diameter * .87f), boss.NPC.rotation, Material.Mandorla,
            time, tone, .27f + .51f * open, .52f, -time * .49f, boss.Phase + 3, open);
        if (fold > .01f)
        {
            int count = 2 + boss.Phase;
            float spin = time * .88f + 1.47f * fold;
            float radius = 189 - fold * 78;
            for (int i = 0; i < count; i++)
            {
                float a = spin + i * MathHelper.TwoPi / count;
                Vector2 p = center + a.ToRotationVector2() * radius;
                Layer(batch, p, new Vector2(49, 93), a, Material.Rift, time + i * .13f,
                    i % 2 == 0 ? tone : Ice, .77f * fold, live: fold);
            }
        }
    }

    private static void DrawDashLock(SpriteBatch batch, Crazelyseon boss, float time)
    {
        Vector2 start = boss.NPC.Center;
        float reach = boss.SightReach;
        Vector2 mid = start + boss.Sight * (reach * .5f);
        Color tone = Color.Lerp(PhaseTone(boss), Iris, boss.ChargeGlow * .57f);
        Layer(batch, mid, new Vector2(reach, 148), boss.Sight.ToRotation(), Material.Fracture, time,
            tone, boss.SightOpacity, boss.NPC.width / 148f, boss.ChargeGlow, live: 0);
    }

    private static void DrawRitualHazard(SpriteBatch batch, CrazelyseonHazard h, float time)
    {
        Vector2 mid = h.Projectile.Center;
        float run = h.FlightTime;
        float near = Crazelyseon.Smooth((run + 40f) / 40f);
        float visible = Crazelyseon.Smooth((h.Age + 1) / 9f)
            * Crazelyseon.Smooth((h.Lifetime - h.Age) / 16f);
        Vector2 axis = h.Axis;
        float angle = axis.ToRotation();
        switch (h.Kind)
        {
            case HazardKind.Seam:
            {
                Color tint = BurstTone(Color.Lerp(Lilac, Violet, near), run, 6f);
                float afterglow = Crazelyseon.Smooth(1 - (run - CrazelyseonHazard.SeamActive) / 12f);
                float live = run < 0 ? 0 : afterglow;
                float width = CrazelyseonHazard.SeamWidth;
                float length = CrazelyseonHazard.SeamHalf;
                bool finale = h.Parent?.Attack == Crazelyseon.Move.Death;
                float flare = finale ? Crazelyseon.Smooth(1 - run / 9) : 0;
                float flowTime = finale ? time + h.Projectile.identity * .39f : time;
                Layer(batch, mid, new Vector2(2 * length, 108), angle, Material.Fracture, flowTime, tint,
                    visible * afterglow, width / 108f, near, flare, live);
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    Vector2 gate = mid + axis * (length * sign);
                    Layer(batch, gate, new Vector2(94, 117 + near * 46), angle, Material.Rift, time,
                        tint, visible * .95f, live: near);
                }
                return;
            }
            case HazardKind.MirrorGate:
            case HazardKind.MirrorShade:
            {
                bool twin = h.Kind == HazardKind.MirrorShade;
                Color tint = twin ? Violet : Ice;
                const float reach = CrazelyseonHazard.MirrorRange;
                if (run < 0)
                    Layer(batch, mid, new Vector2(2 * reach, 144), angle, Material.Fracture, time, tint,
                        visible, (twin ? CrazelyseonHazard.MirrorRadius : 40f) / 72f, near, live: 0);
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    Vector2 gate = mid + axis * (reach * sign);
                    float intensity = sign < 0 ? near : run < 0 ? .25f : Crazelyseon.Smooth(run / 28f);
                    Layer(batch, gate, new Vector2(98, 202 + 32 * intensity), angle,
                        Material.Rift, time, tint, visible * (.56f + .38f * intensity), live: intensity);
                }
                if (twin && h.Parent is not { ShadePresent: true })
                {
                    Vector2 shadow = h.MirrorAt(run);
                    float power = visible * (run >= 0 ? 1f : .53f + .34f * near);
                    float spin = h.Age * .087f + Math.Max(0, run + 16) * .112f;
                    DrawSaw(batch, shadow, time, spin, power, h.Live ? 1 : near * .48f);
                }
                return;
            }
            case HazardKind.Spiral:
            {
                Vector2 core = h.SpiralAt(run);
                Color tint = h.Turn > 0 ? Iris : Ice;
                float scale = CrazelyseonHazard.SpiralRadius * 4.65f;
                Layer(batch, core, new Vector2(scale), angle, Material.Knot, time, tint,
                    visible * (.63f + near * .37f), live: h.Live ? 1 : 0);
                Layer(batch, core, new Vector2(scale * .97f, scale * .86f), angle,
                    Material.Mandorla, time, tint, visible, .48f, time * h.Turn, 4f, h.Live ? 1 : near * .43f);
                return;
            }
            case HazardKind.Resonance:
            {
                // A queued imprint stays small until its own full warning.
                float lead = h.Parent?.Attack == Crazelyseon.Move.Palindrome ? Crazelyseon.ArcWarning(55) : h.Parameter;
                float warn = Crazelyseon.Smooth((run + lead) / 12f);
                near = Crazelyseon.Smooth((run + lead) / lead);
                if (run < 0)
                {
                    float contraction = MathHelper.Lerp(104, 31, near);
                    Layer(batch, mid, new Vector2(137), h.Turn, Material.Mandorla, time,
                        Violet, visible * (.47f + .4f * warn), .46f, time, 7, near);
                    Layer(batch, mid, new Vector2(contraction + 56f) * 2, 0, Material.Ring, time,
                        Violet, visible * warn, contraction / (contraction + 56f), h.Turn,
                        h.ResonanceGap, .56f);
                }
                if (warn > 0)
                {
                    float radius = run < 0 ? CrazelyseonHazard.ResonanceOuter : h.WaveRadius;
                    float half = radius + 58;
                    Layer(batch, mid, new Vector2(2*half), 0, Material.Orbit, time, run < 0 ? Lilac : Violet,
                        visible * warn * (run < 0 ? .54f : 1f), radius / half, h.Turn,
                        h.ResonanceGap, h.Live ? 1 : 0);
                }
                return;
            }
        }
    }

    private static void DrawRitualWake(SpriteBatch batch, CrazelyseonHazard h)
    {
        float run = h.FlightTime;
        float fade = Crazelyseon.Smooth((h.Age + 1) / 8f) * Crazelyseon.Smooth((h.Lifetime - h.Age) / 15f);
        Vector2 origin = h.Projectile.Center;
        if (h.Kind == HazardKind.Spiral)
        {
            Color hue = h.Turn > 0 ? Iris : Ice;
            if (run < 0)
            {
                for (int i = 2; i < CrazelyseonHazard.SpiralTravel; i += 5)
                {
                    Vector2 p = h.SpiralAt(i);
                    Vector2 tangent = h.SpiralAt(i+1) - p;
                    float beat = .41f + .26f * MathF.Cos(i * .32f - h.Age * .28f);
                    DrawBloom(batch, p, new Vector2(31, 13), tangent.ToRotation(), Ion * (.85f * fade));
                    DrawBloom(batch, p, new Vector2(28, 10), tangent.ToRotation(), (hue with { A = 0 }) * (beat * fade));
                }
            }
            else
                for (int i = 1; i < 10 && i <= run; i++)
                {
                    Vector2 p = h.SpiralAt(run - i);
                    float angle = (h.SpiralAt(run - i + 1) - p).ToRotation();
                    DrawBloom(batch, p, new Vector2(54, 27 - i), angle,
                        (hue with { A = 0 }) * (.32f * fade * (1 - i / 10f)));
                }
        }
        if (h.Kind is HazardKind.MirrorGate or HazardKind.MirrorShade && run > 0)
        {
            Color tint = h.Kind == HazardKind.MirrorGate ? Ice : Violet;
            for (int i = 1; i <= 7 && i <= run; i++)
            {
                Vector2 p = h.MirrorAt(run-i);
                float a = (1 - i / 8f) * fade;
                DrawBloom(batch, p, new Vector2(136, 67), h.Axis.ToRotation(), Ion * (.55f * a));
                DrawBloom(batch, p, new Vector2(119, 41), h.Axis.ToRotation(), (tint with { A = 0 }) * (.55f * a));
            }
        }
        if (h.Kind == HazardKind.Resonance && run < 0)
        {
            int number = 2 - Math.Sign(h.Turn);
            if (h.Parent?.Attack != Crazelyseon.Move.Palindrome) number = 1;
            for (int i = 0; i < number; i++)
            {
                Vector2 p = origin + new Vector2((i - .5f * (number-1)) * 11, 0);
                DrawBloom(batch, p, new Vector2(23, 47), .24f, Ion * fade);
                DrawBloom(batch, p, new Vector2(13, 33), .24f, (Iris with { A = 0 }) * fade);
            }
        }
    }

    internal static void EmitFold(Vector2 from, Vector2 to, Vector2 axis)
    {
        if (Main.gameMenu) return;
        for (int i = 0; i < 24; i++)
        {
            Vector2 spoke = (i * MathHelper.TwoPi / 24f).ToRotationVector2();
            AddMote(from + spoke * 152, -spoke * 7f, 14, 21, Lilac, i % 3 == 0, from);
            AddMote(to + spoke * 35, spoke * 8.6f + axis * 2.3f, 14, 24, Ice, i % 4 == 0);
        }
    }

    internal static void EmitRitualMotes(CrazelyseonHazard h)
    {
        if (!h.Live || Main.gameMenu) return;
        int run = h.FlightAge;
        Vector2 center = h.Projectile.Center;
        if (h.Kind == HazardKind.Seam && run % 3 == 0)
        {
            Vector2 normal = new(-h.Axis.Y,h.Axis.X);
            for (int i = 0; i < 5; i++)
                AddMote(center + h.Axis * Main.rand.NextFloat(-CrazelyseonHazard.SeamHalf, CrazelyseonHazard.SeamHalf), normal * Main.rand.NextFloat(-4f,4f),
                    9, 15, Violet, i % 3 == 0);
        }
        else if (h.Kind == HazardKind.Spiral && run % 3 == 0)
        {
            Vector2 p = h.SpiralAt(run), drift = (h.SpiralAt(run-1) - p) * .35f;
            AddMote(p, drift, 8, 15, h.Turn > 0 ? Iris : Ice, false);
        }
        else if (h.Kind == HazardKind.Resonance)
        {
            for (int i = 0; i < 6; i++)
            {
                Vector2 radial = Main.rand.NextVector2Unit();
                if (h.WaveOpening(radial)) continue;
                AddMote(center + radial * h.WaveRadius, radial * 2, i % 2 == 0 ? 12 : 8,
                    17, Violet, i % 2 == 0);
            }
        }
    }
}
