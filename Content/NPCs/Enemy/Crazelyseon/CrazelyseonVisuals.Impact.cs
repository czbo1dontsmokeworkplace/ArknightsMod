using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.Graphics;

namespace ArknightsMod.Content.NPCs.Enemy.Crazelyseon;

public sealed partial class CrazelyseonVisuals
{
    // Cues arrive during NPC / projectile AI. Commit one per world update,
    // independent of extraUpdates, the player's draw rate and the number of lanes.
    private readonly record struct Impact(Vector2 Origin, Vector2 Direction, float Power, float Stretch);
    private static Impact pendingImpact;
    private Impact impact;
    private int impactAge;
    private bool dashing, folded;
    private int encounter;
    private Vector2 cameraKick, lensFocus;
    private bool lensReady;
    private float lensRadius, kickZoom, drawIn;
    private Vector2 drawCenter;
    private static CrazelyseonHazard cutting;

    private static void Strike(Vector2 origin, Vector2 direction, float power, float stretch = 1f)
    {
        Player player = Main.LocalPlayer;
        if (Main.gameMenu || !player.active || player.dead || player.ghost) return;
        float attenuation = Crazelyseon.Smooth((1650f - player.Distance(origin)) / 1050f);
        power *= attenuation;
        if (power < .45f || power < pendingImpact.Power) return;
        if (power == pendingImpact.Power && player.DistanceSQ(origin) >= player.DistanceSQ(pendingImpact.Origin)) return;
        pendingImpact = new(origin, direction.SafeNormalize(Vector2.UnitY), power, stretch);
    }

    private const int SkyfallContact = Crazelyseon.SkyfallWarning + 32;
    private const int ConvergenceContact = Crazelyseon.ConvergenceWarning + Crazelyseon.ConvergenceTravel;
    private const int MirrorContact = CrazelyseonHazard.MirrorTravel / 2;
    private static Vector2 SkyfallPoint(CrazelyseonHazard h, Crazelyseon parent) =>
        parent.ConvergenceAnchor + new Vector2(h.Parameter, 0);

    internal static void ProjectileImpact(CrazelyseonHazard h, Crazelyseon parent)
    {
        Vector2 at = h.Projectile.Center;
        int run = h.FlightAge;
        switch (h.Kind)
        {
            case HazardKind.FinaleCut when run == FinaleBlade.Crossing:
                bool twin = FinaleBlade.Count(h) > 1;
                parent.Cue(EchoCue.Sever, at);
                Strike(at, twin ? Vector2.UnitY : h.Axis.RotatedBy(MathHelper.PiOver2),
                    twin ? 7.8f : 5.6f, twin ? 1f : 1.48f);
                break;
            case HazardKind.FinaleClock when run == 0:
                parent.Cue(EchoCue.Spiral, at);
                Strike(at, h.Axis, 4.2f);
                break;
            case HazardKind.BlackSun when h.Age is BlackSun.First or BlackSun.Second:
                bool second = h.Age == BlackSun.Second;
                parent.Cue(EchoCue.BlackSun, at);
                Strike(at, BlackSun.Axis(h, second).RotatedBy(MathHelper.PiOver2), second ? 6f : 4.6f, 1.35f);
                break;
            case HazardKind.Seam when run == 0:
                // Project the origin onto the actual cut, even near a distant tip.
                Vector2 axis = h.Axis;
                float along = Vector2.Dot(Main.LocalPlayer.Center - at, axis);
                at += axis * Math.Clamp(along, -CrazelyseonHazard.SeamHalf, CrazelyseonHazard.SeamHalf);
                parent.Cue(EchoCue.Sever, at);
                Strike(at, axis.RotatedBy(MathHelper.PiOver2), 3.5f, 1.5f);
                break;
            case HazardKind.SkyfallKnot when h.Age == SkyfallContact:
                parent.Cue(EchoCue.Skyfall, SkyfallPoint(h, parent));
                Strike(SkyfallPoint(h, parent), Vector2.UnitY, 4.2f, 1.26f);
                break;
            case HazardKind.ConvergenceKnot when h.Age == ConvergenceContact:
                parent.Cue(EchoCue.Crush, parent.ConvergenceAnchor);
                Strike(parent.ConvergenceAnchor, h.ConvergenceAxis, 4.4f, 1.32f);
                break;
            case HazardKind.FinaleInfall when run == Crazelyseon.FinaleTravel - 1:
                parent.Cue(EchoCue.Crush, parent.ConvergenceAnchor);
                Strike(parent.ConvergenceAnchor, Vector2.UnitY, 4.9f);
                break;
            case HazardKind.MirrorGate when run == MirrorContact:
                parent.Cue(EchoCue.Mirror, at);
                Strike(at, h.Axis, 4.8f, 1.28f);
                break;
            case HazardKind.Resonance or HazardKind.Spiral when run == 0:
                parent.Cue(EchoCue.Spiral, at);
                Strike(at, Main.LocalPlayer.Center - at, 3.3f);
                break;
            case HazardKind.Mine when run == 0:
                parent.Cue(EchoCue.Mine, at);
                Strike(at, Main.LocalPlayer.Center - at, 2.4f);
                break;
            case HazardKind.Thorn when run == 0:
                parent.Cue(EchoCue.Bloom, at);
                Strike(at + h.Axis * (h.Turn * .5f), h.Axis, 2.7f, 1.25f);
                break;
            case HazardKind.Echo when run == 0:
                parent.Cue(EchoCue.Echo, at);
                Strike(at, h.Axis, 2.1f, 1.24f);
                break;
            case HazardKind.Knot when h.Age is 72 or 148 or 224:
                parent.Cue(EchoCue.Mine, at);
                Strike(at, Vector2.UnitY, 2.7f);
                break;
            case HazardKind.Cage when h.Age == 64 + Crazelyseon.CageDelay:
                parent.Cue(EchoCue.Pressure, at);
                Strike(at, Vector2.UnitY, 3f);
                break;
        }
    }

    private void ResetImpacts()
    {
        pendingImpact = impact = default;
        cameraKick = Vector2.Zero;
        kickZoom = drawIn = 0;
        cutting = null;
        encounter = impactAge = 0;
        dashing = folded = false;
    }

    private void UpdateImpacts(Crazelyseon boss, CrazelyseonHazard cue)
    {
        if (boss is not { PermitsHazards: true } || Main.LocalPlayer.ghost)
        {
            ResetImpacts();
            return;
        }
        if (encounter != boss.Serial)
        {
            encounter = boss.Serial;
            impact = default;
            dashing = folded = false;
        }
        bool dash = boss.NPC.damage > 0 && boss.DashGlow > 0;
        bool fold = boss.FoldPulse >= 1f;
        if (dash && !dashing)
            Strike(boss.NPC.Center, -boss.NPC.velocity, boss.Attack == Crazelyseon.Move.Duet ? 4.1f : 3.1f, 1.27f);
        if (fold && !folded) Strike(boss.FoldDestination, Vector2.UnitY, 3.6f);
        dashing = dash;
        folded = fold;

        // A staggered barrage must not restart the same kick on every pellet.
        // A stronger blow can interrupt it. Minor accents never stack.
        impactAge++;
        if (pendingImpact.Power > 0 && (impactAge >= 14 || pendingImpact.Power > impact.Power * 1.22f))
        {
            impact = pendingImpact;
            impactAge = 0;
        }
        pendingImpact = default;
        cutting = cue?.Kind == HazardKind.FinaleCut ? cue : null;
        cameraKick = Vector2.Zero;
        kickZoom = drawIn = 0;

        Anticipate(boss, cue);
        if (impact.Power <= 0 || impactAge >= 17) return;
        float weight = Weight;
        float time = impactAge * MathHelper.Lerp(1.55f, 1f, weight);
        if (time >= 17f) return;

        // A fast compression, a short loaded pause, then a hard reverse and
        // a much slower return. The second peak is deliberately off-axis.
        float release = Crazelyseon.Smooth((time - 1.12f) / 2.7f);
        float rebound = Crazelyseon.Smooth((time - 3.82f) / 3.34f);
        float settle = Crazelyseon.Smooth((time - 7.16f) / 4.05f);
        float tail = Crazelyseon.Smooth((time - 11.21f) / 5.79f);
        float along = .88f + .12f * Math.Min(time, 1) - 1.61f * release
            + .89f * rebound - .37f * settle + .09f * tail;
        float across = -.25f * release + .45f * rebound - .25f * settle + .05f * tail;
        Vector2 side = new(-impact.Direction.Y, impact.Direction.X);
        float force = impact.Power * (1.46f + .82f * weight);
        cameraKick += (impact.Direction * along + side * across) * force;
        float snap = (1f - release) + .21f * (rebound - settle);
        kickZoom += (.002f + .010f * weight) * snap * Math.Min(1f, impact.Power * .28f);
    }

    // Anticipation follows the rendered clock. Only one cue can pull on the
    // view, including when an entire row of skyfall knots arrives together.
    private void Anticipate(Crazelyseon boss, CrazelyseonHazard cue)
    {
        if (boss.Merging)
        {
            Brace(boss.BreakCenter, -Vector2.UnitY, Crazelyseon.FinalBreak + 1 - boss.Tick, 1.18f);
            return;
        }
        switch (cue?.Kind)
        {
            case HazardKind.FinaleCut:
                bool twin = FinaleBlade.Count(cue) == 2;
                Brace(cue.Projectile.Center, twin ? Vector2.UnitY : cue.Axis.RotatedBy(MathHelper.PiOver2),
                    FinaleBlade.Crossing - cue.FlightTime, twin ? 1f : .78f);
                break;
            case HazardKind.BlackSun:
                bool second = cue.SampleTime >= BlackSun.First;
                Brace(cue.Projectile.Center, BlackSun.Axis(cue, second).RotatedBy(MathHelper.PiOver2),
                    (second ? BlackSun.Second : BlackSun.First) - cue.SampleTime, second ? .8f : .63f);
                break;
            case HazardKind.MirrorGate:
                Brace(cue.Projectile.Center, cue.Axis, MirrorContact - cue.FlightTime, .51f, 7);
                break;
            case HazardKind.SkyfallKnot:
                Brace(SkyfallPoint(cue, boss), Vector2.UnitY, SkyfallContact - cue.SampleTime, .44f, 6);
                break;
            case HazardKind.ConvergenceKnot:
                Brace(boss.ConvergenceAnchor, cue.ConvergenceAxis, ConvergenceContact - cue.SampleTime, .49f, 7);
                break;
            default:
                if (boss.SightOpacity > 0f && boss.ChargeGlow > .8f)
                    Brace(boss.NPC.Center, -boss.Sight, 1.001f - boss.ChargeGlow, .28f, .2f);
                break;
        }
    }

    private void Brace(Vector2 center, Vector2 axis, float remaining, float strength, float lead = 10f)
    {
        if (remaining <= 0 || remaining >= lead) return;
        drawCenter = center;
        float t = 1f - remaining / lead;
        drawIn = strength * t * t * (2f - t) *
            Crazelyseon.Smooth((1650f - center.Distance(Main.LocalPlayer.Center)) / 1050f);
        cameraKick -= axis * (6.5f * drawIn);
        kickZoom = .005f * drawIn;
    }

    private static bool CameraActive => !Main.gameMenu && !Main.mapFullscreen && Main.LocalPlayer.active &&
        !Main.LocalPlayer.dead && !Main.LocalPlayer.ghost && !Main.gamePaused;

    public override void ModifyScreenPosition()
    {
        if (!CameraActive || cameraKick == Vector2.Zero) return;
        float scale = MathHelper.Clamp(Main.screenHeight / 840f, 1f, 1.5f);
        Vector2 offset = cameraKick * (scale / Math.Max(1f, Main.GameViewMatrix.Zoom.X));
        if (Math.Abs(offset.X) < .1f) offset.X = 0;
        if (Math.Abs(offset.Y) < .1f) offset.Y = 0;
        Main.screenPosition += offset;
    }

    public override void ModifyTransformMatrix(ref SpriteViewMatrix transform)
    {
        // Only the current world view. Never change the user's zoom setting,
        // input clock, projectile simulation, or UI scale.
        if (!lensReady) return;
        if (CameraActive && kickZoom > 0f) transform.Zoom *= 1f + kickZoom;
        PositionLens();
    }

    // Reproject after the camera modifiers. The wave is fixed in the world,
    // independent from the moving vortex and the direction of the recoil.
    private void PositionLens()
    {
        var zoom = Main.GameViewMatrix;
        var parameters = lens.GetShader().Shader.Parameters;
        Vector2 Screen(Vector2 p) => Vector2.Transform(p - Main.screenPosition, zoom.ZoomMatrix);
        parameters["echoZoom"].SetValue(zoom.Zoom.X);
        parameters["echoRadius"].SetValue(lensRadius * zoom.Zoom.X);
        parameters["echoDraw"].SetValue(new Vector3(Screen(drawCenter), .34f * drawIn));
        parameters["echoCenter"].SetValue(Screen(lensFocus));
        parameters["echoPlayer"].SetValue(Screen(Main.LocalPlayer.Center));
        parameters["echoMoon"].SetValue(orrery.MoonMask);
        parameters["echoShock"].SetValue(new Vector4(Screen(impact.Origin), WaveRadius, .42f * WavePower));
        parameters["echoShape"].SetValue(new Vector4(impact.Direction, impact.Stretch, WaveProgress));
    }

    private float Weight => Crazelyseon.Smooth((impact.Power - 2.6f) / 6f);
    // Contact and recoil use the same local clock even when the attack has
    // multiple lanes. Let the blue-violet wake outlive the red leading edge.
    private float BurstStrength => Math.Min(1f, impact.Power / 4.6f) *
        (1f - Crazelyseon.Smooth((impactAge - 4f) / 5f));

    private float WaveProgress => Math.Min(1f, impactAge / (12f + 5f * Weight));
    private float WavePower => Math.Min(1.16f, impact.Power / 6.6f) *
        (1f - Crazelyseon.Smooth((WaveProgress - .13f) / .87f));
    private float WaveRadius
    {
        get
        {
            // Keep pressure on the cut for the contact frames. The front
            // breaks free with the recoil, then coasts as it loses energy.
            float hold = Weight * 1.52f;
            float t = Math.Max(0, impactAge - hold);
            float release = 1f - MathF.Exp(-.20f * t * t / (1f + .38f * t));
            return 62f + 32f * Math.Min(impactAge, 1) + (235f + 67f * impact.Power) * release;
        }
    }

    // This front also works in lighting modes that skip scene filters.
    // Use the same elliptical coordinates as the displacement pass and draw
    // below every hazard and warning. It has no collision of its own.
    private void DrawImpactWave(SpriteBatch batch)
    {
        float power = WavePower;
        if (power < .01f) return;
        float half = WaveRadius + 88f;
        if (!InView(impact.Origin, half * impact.Stretch)) return;
        Vector2 bounds = new(half, half * impact.Stretch);
        float angle = impact.Direction.ToRotation();
        Vector2 local = (Main.LocalPlayer.Center - impact.Origin).RotatedBy(-angle);
        matter.Parameters["uObserver"].SetValue(new Vector4(local.X, local.Y, bounds.X, bounds.Y));
        Layer(batch, impact.Origin, bounds * 2f, angle, Material.ShockFront, WaveProgress,
            Color.Lerp(Ice, BurstRed, BurstStrength), power, WaveRadius, live: Weight);
    }

    // All the large debris is analytic. A late joiner sees the same broken
    // fan at the current age, with nothing to spawn or clean up on a wipe.
    private static void Rupture(SpriteBatch batch, Vector2 center, float angle, float span, float aspect,
        float age, Color hue, float strength, float seed, bool hotEdge = false)
    {
        if (age is < 0 or >= 1 || !InView(center, span * .5f)) return;
        float opacity = strength * Crazelyseon.Smooth((1 - age) / .68f);
        Vector2 local = (Main.LocalPlayer.Center - center).RotatedBy(-angle);
        matter.Parameters["uObserver"].SetValue(new Vector4(local, span * .5f, span * aspect * .5f));
        Layer(batch, center, new Vector2(span, span * aspect), angle, Material.Rupture, 0,
            BurstTone(hue, age, hotEdge ? .68f : .48f), opacity, age, seed * .187f, live: hotEdge ? 1 : 0);
    }

    private static void DrawSplinters(SpriteBatch batch, Vector2 center, float angle, float age,
        int count, float reach, float seed, bool radial = false)
    {
        if (age is < 0 or >= 1 || !InView(center, reach + 72)) return;
        matter.CurrentTechnique.Passes[(int)Material.Splinter].Apply();
        Vector2 along = angle.ToRotationVector2();
        for (int i = 0; i < count; i++)
        {
            // Keep the leading edge sharp for two frames, then let different
            // sizes peel away at different speeds. Never reroll on draw.
            float a = (i * .618034f + seed * .718f) % 1f;
            float b = (i * .414214f + seed * .329f) % 1f;
            float c = (i * .754878f + seed * .183f) % 1f;
            float t = (age - .12f * b * b) / (.53f + .35f * c);
            if (t is < 0 or >= 1) continue;
            float trail = 1 - t;
            float spread = 1 - trail * trail * trail;
            float direction = angle + (radial ? MathHelper.TwoPi * a :
                (i % 2 == 0 ? 1 : -1) * (.38f + 2.32f * a));
            float drift = (c - .5f) * .62f * t;
            Vector2 origin = radial ? center : center + along * ((a - .5f) * reach * .85f);
            Vector2 pos = origin + (direction + drift).ToRotationVector2() *
                ((.047f + .95f * spread) * reach * (.37f + .63f * b));
            float length = (16 + 53 * c * c) * (.21f + .79f * trail * trail);
            float thickness = (3 + 9 * a * a) * (.54f + trail * .46f);
            Color tint = i % 3 == 0 ? BurstTone(Iris, age, .58f) : i % 2 == 0 ? Ice : Lilac;
            float clearance = Vector2.Distance(pos, Main.LocalPlayer.Center) - length * .5f;
            tint.A = (byte)(255 * Crazelyseon.Smooth(trail * 1.85f) * Crazelyseon.Smooth((clearance - 22) / 49));
            if (tint.A == 0) continue;
            DrawQuad(batch, pos, new Vector2(length, thickness), direction + drift * 4, tint);
        }
    }

    private static void StrikeDust(Vector2 at, Vector2 axis, int count, Color color, float force)
    {
        if (Main.gameMenu || !InView(at, 400f)) return;
        Vector2 normal = new(-axis.Y, axis.X);
        for (int i = 0; i < count; i++)
        {
            Vector2 velocity = normal.RotatedByRandom(1.28f) * (i % 2 == 0 ? 1 : -1);
            Vector2 start = at + axis * Main.rand.NextFloat(-.7f, .7f) * count;
            float speed = Main.rand.NextFloat(3, 10) * (force > 5 ? 1.54f : 1);
            Color tint = i % 6 == 0 ? Iris : Color.Lerp(color, Color.White, i % 4 * .18f);
            Dust fleck = Dust.NewDustPerfect(start, DustID.RainbowMk2, velocity * speed, 0, tint,
                Main.rand.NextFloat(.72f, 1.31f));
            fleck.noGravity = fleck.noLight = true;
        }
    }

    internal static void EmitFinalBreak(Vector2 at)
    {
        Strike(at, -Vector2.UnitY, 9.6f);
        StrikeDust(at, Vector2.UnitX, 52, BurstRed, 6.2f);
    }

    private static void DrawFinalBreak(SpriteBatch batch, Crazelyseon boss)
    {
        Vector2 at = boss.BreakCenter;
        int elapsed = boss.Tick - 1 - Crazelyseon.FinalBreak;
        if (elapsed < 0)
        {
            // Pinch the last glint between the two approaching bodies.
            float squeeze = Crazelyseon.Smooth((elapsed + 16) / 14f);
            Layer(batch, at, new Vector2(84 - 62 * squeeze, 290 * squeeze), 0, Material.Rift,
                boss.Tick * .012f, Iris, squeeze, live: 1);
            return;
        }
        float age = elapsed / (float)(Crazelyseon.FinaleLength - Crazelyseon.FinalBreak);
        Rupture(batch, at, -.07f, 1130, .64f, age, Iris, 1, 8, true);
        Rupture(batch, at, 1.67f, 764, .46f, age, Ice, .8f, 4);
        DrawSplinters(batch, at, -.07f, age, 74, 490, 7, true);
    }
}
