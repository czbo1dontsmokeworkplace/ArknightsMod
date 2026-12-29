using System;
using System.Collections.Generic;
using ContourMask = ArknightsMod.Content.NPCs.Enemy.Isharmla.IsharmlaDragonRim;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.GameContent;
using Terraria.Graphics.Effects;
using Terraria.Graphics.Shaders;
using Terraria.ModLoader;

namespace ArknightsMod.Content.NPCs.Enemy.Crazelyseon;

[Autoload(Side = ModSide.Client)]
public sealed partial class CrazelyseonVisuals : ModSystem
{
    private const string Root = "Assets/Effects/Crazelyseon/";
    private const string FilterKey = "ArknightsMod:CrazelyseonVortex";
    // Persistent light comes from the two cold bands of the disk. Reserve
    // the red end of the spectrum for the short release, never the wind-up.
    private static readonly Color Lilac = new(168, 158, 255);
    private static readonly Color Ice = new(57, 173, 255);
    private static readonly Color Violet = new(142, 53, 255);
    private static readonly Color Ion = new(3, 3, 11);
    private static readonly Color BlueRim = new(65, 98, 233);
    private static readonly Color ArcBlue = new(42, 100, 255);
    private static readonly Color Iris = new(176, 102, 255);
    private static readonly Color BurstRed = new(255, 24, 8);

    private static Color BurstTone(Color resting, float age, float duration = 8f) =>
        age < 0 || age >= duration ? resting :
        Color.Lerp(BurstRed, resting, Crazelyseon.Smooth((age / duration - .24f) / .76f));

    // Pass order in EchoMatter.fx.
    private enum Material { Core, Ring, Knot, Shard, Crescent, Orb, Echo, Warning, Rift, Fracture, Mandorla, Orbit, SpiralMap, Silhouette, Cut, Rupture, Splinter, Infall, ShockFront, DeviceGuide }
    private static Effect disk, matter;
    private static Texture2D noise, blank, bloom;
    private static Filter lens;
    private static readonly List<CrazelyseonHazard> hazards = new(192);
    private float lensPower;
    private CrazelyseonOrrery orrery;
    public override void ModifySunLightColor(ref Color tileColor, ref Color backgroundColor)
    {
        if (orrery?.MoonVisible != true || Main.dayTime) return;
        // Provide a cool floor to outdoor light. Leave brighter lighting alone.
        float gain = orrery.Visibility;
        Vector3 floor = new(.35f + .09f * gain, .44f + .10f * gain, .65f + .12f * gain);
        tileColor = new Color(Vector3.Max(tileColor.ToVector3(), floor));
        backgroundColor = new Color(Vector3.Max(backgroundColor.ToVector3(), new Vector3(.036f, .057f, .119f)));
    }

    public override void Load()
    {
        if (Main.dedServ) return;
        var effect = ModContent.Request<Effect>("ArknightsMod/" + Root + "DarkPlasmaVortex", AssetRequestMode.ImmediateLoad);
        lens = new Filter(new ScreenShaderData(effect, "Pass1"), EffectPriority.Medium);
        Filters.Scene[FilterKey] = lens;
        lens.Load();
        orrery = new CrazelyseonOrrery(Mod);
        On_TimeLogger.DetailedDrawTime += DrawAfterLens;
    }
    public override void OnWorldUnload()
    {
        heartSerial = 0;
        guidedDevice = -1;
        ResetLens();
        ResetImpacts();
        orrery?.Reset();
        motes.Clear();
        hazards.Clear();
    }
    public override void Unload()
    {
        On_TimeLogger.DetailedDrawTime -= DrawAfterLens;
        OnWorldUnload();
        orrery?.Dispose();
        orrery = null;
        lens = null;
        Effect d = disk, m = matter;
        Texture2D solid = blank;
        disk = matter = null;
        noise = blank = bloom = null;
        Main.QueueMainThreadAction(() => { d?.Dispose(); m?.Dispose(); solid?.Dispose(); });
    }
    private void ResetLens()
    {
        lensReady = false;
        lensPower = 0;
        if (lens != null && lens.IsActive())
        {
            lens.GetShader().Shader.Parameters["echoForce"].SetValue(0f);
            lens.GetShader().Shader.Parameters["echoPulse"].SetValue(0f);
            lens.GetShader().Shader.Parameters["echoShock"].SetValue(Vector4.Zero);
            lens.GetShader().Shader.Parameters["echoDraw"].SetValue(Vector3.Zero);
            lens.Deactivate();
        }
    }
    public override void PostUpdateEverything()
    {
        UpdateMotes();
        if (Main.gameMenu || !Main.LocalPlayer.active || Main.LocalPlayer.dead || lens == null)
        { ResetLens(); ResetImpacts(); orrery?.Reset(); return; }
        CrazelyseonHazard knot = null, sun = null, blade = null, incoming = null;
        float nearestSkyfall = float.MaxValue;
        foreach (Projectile p in Main.ActiveProjectiles)
        {
            if (p.ModProjectile is not CrazelyseonHazard { Parent: not null } h)
                continue;
            if (h.Kind is HazardKind.MirrorGate or HazardKind.ConvergenceKnot)
                incoming = h;
            if (h.Kind == HazardKind.BlackSun) { sun = h; break; }
            if (h.Kind == HazardKind.FinaleCut) { blade = h; break; }
            if (h.Kind == HazardKind.Knot)
            { knot = h; break; }
            if (h.Kind == HazardKind.Spiral && h.Live)
            {
                knot = h; // The central refuge is fixed through both sweeps.
                break;
            }
            if (h.Kind != HazardKind.SkyfallKnot || h.Age < Crazelyseon.SkyfallWarning)
                continue;
            float distance = Vector2.DistanceSquared(h.DisplayCenter, Main.LocalPlayer.Center);
            if (distance < nearestSkyfall)
            {
                nearestSkyfall = distance;
                knot = h;
            }
        }
        int bossIndex = NPC.FindFirstNPC(ModContent.NPCType<Crazelyseon>());
        Crazelyseon finale = bossIndex >= 0 && Main.npc[bossIndex].ModNPC is Crazelyseon
            { Ready: true, Attack: Crazelyseon.Move.Death } active ? active : null;
        var body = bossIndex < 0 ? null : Main.npc[bossIndex].ModNPC as Crazelyseon;
        UpdateDeviceGuide(body);
        body?.FlushSounds();
        if (finale != null) HeartCues(finale);
        UpdateImpacts(body, blade ?? sun ?? incoming ?? knot);
        orrery?.Update(body, blade);
        bool field = finale == null && knot == null;
        if (field && body is not { PermitsHazards: true }) { ResetLens(); return; }
        bool spiral = knot?.Kind == HazardKind.Spiral && finale == null;
        Vector2 focus = field ? (body.FoldPulse > 0 ? body.FoldDestination : body.NPC.Center) :
            finale != null ? VisualCenter(finale) : knot.Projectile.Center;
        float pulse = field ? Math.Max(Math.Max(body.FoldPulse, body.Curtain), Math.Max(body.ChargeGlow, body.DashGlow)) :
            finale != null ? finale.Curtain * (.34f + .58f * finale.ChargeGlow) : spiral ?
            Crazelyseon.Smooth(knot.FlightAge / 12f) *
            Crazelyseon.Smooth((CrazelyseonHazard.SpiralTravel - knot.FlightAge) / 12f) : knot.Fade;
        float radius = field ? 630f + 440f * pulse : finale != null ? 1370f : spiral ? 1080f : 389f;
        if (blade != null)
        {
            focus = blade.Projectile.Center;
            pulse = Math.Max(pulse, FinaleBlade.Focus(blade, Main.LocalPlayer.Center));
            radius = 880f;
        }
        if (field && sun != null)
        {
            // Carry the lens from the fold to the crossing. Both impacts pull
            // scenery inward, leaving the player, hit guides and HUD untouched.
            float age = sun.SampleTime;
            float impact = Math.Min(Math.Abs(age - BlackSun.First), Math.Abs(age - BlackSun.Second));
            float weight = Crazelyseon.Smooth(age / 32f) * Crazelyseon.Smooth((sun.Lifetime - age) / 19f);
            focus = Vector2.Lerp(focus, sun.Projectile.Center, weight);
            pulse = Math.Max(pulse, Crazelyseon.Smooth(1 - impact / 23f));
            radius = MathHelper.Lerp(radius, 1290f + pulse * 175f, weight);
        }
        if (!InView(focus, radius) && drawIn == 0 && (impact.Power == 0 || impactAge >= 18)) { ResetLens(); return; }
        float strength = field ? .14f + .027f * body.Phase + .32f * pulse :
            pulse * (finale != null ? .64f : spiral ? .38f : .48f);
        // The lens also attenuates the background. Expose the newly unfolding
        // plates during a transition; keep the stronger pull on actual cuts.
        if (body?.Attack == Crazelyseon.Move.Rebirth && orrery != null)
            strength *= 1 - .72f * orrery.Visibility;
        lensPower = MathHelper.Lerp(lensPower, MathHelper.Clamp(strength, 0, 1), .055f);

        // Use dedicated uniforms so ScreenShaderData cannot overwrite zoomed positions.
        lensRadius = radius;
        if (!lens.IsActive()) Filters.Scene.Activate(FilterKey, focus);
        var lensParams = lens.GetShader().Shader.Parameters;
        lensParams["echoViewport"].SetValue(new Vector2(Main.screenWidth, Main.screenHeight));
        lensFocus = focus;
        lensReady = true;
        PositionLens();
        lensParams["echoForce"].SetValue(lensPower);
        lensParams["echoPulse"].SetValue(pulse);
        lensParams["echoClock"].SetValue(Main.GlobalTimeWrappedHourly);
    }
    private void Prepare(GraphicsDevice device)
    {
        if (blank != null) return;
        noise = ModContent.Request<Texture2D>("ArknightsMod/" + Root + "AccretionNoise", AssetRequestMode.ImmediateLoad).Value;
        bloom = ModContent.Request<Texture2D>("ArknightsMod/Common/Particle/DefaultParticle", AssetRequestMode.ImmediateLoad).Value;
        disk = new Effect(device, Mod.GetFileBytes(Root + "FranSingularityBody.fxc"));
        matter = new Effect(device, Mod.GetFileBytes(Root + "EchoMatter.fxc"));
        blank = new Texture2D(device, 2, 2);
        blank.SetData(new[] { Color.White, Color.White, Color.White, Color.White });
    }
    private void DrawAfterLens(On_TimeLogger.orig_DetailedDrawTime orig, int drawType)
    {
        // Keep every hitbox guide in world coordinates after the scenery is refracted.
        if (drawType == 36) DrawEncounter();
        orig(drawType);
    }
    private void DrawEncounter()
    {
        if (Main.dedServ || Main.gameMenu) return;
        int bossId = NPC.FindFirstNPC(ModContent.NPCType<Crazelyseon>());
        if (bossId < 0 || Main.npc[bossId].ModNPC is not Crazelyseon { Ready: true } boss) return;

        hazards.Clear();
        CrazelyseonHazard sun = null, rimA = null, rimB = null, exitA = null, exitB = null, blade = null;
        foreach (Projectile projectile in Main.ActiveProjectiles)
        {
            if (projectile.ModProjectile is not CrazelyseonHazard hazard || hazard.Parent != boss) continue;
            if (hazard.Kind == HazardKind.ShadeContact) continue;
            if (hazard.Kind == HazardKind.FinaleCut) blade = hazard;
            if (hazard.Kind == HazardKind.BlackSun)
            {
                sun = hazard;
                continue;
            }
            if (hazard.Kind == HazardKind.Breach)
            {
                if (exitA == null) exitA = hazard;
                else exitB = hazard;
                continue;
            }
            if (hazard.Kind == HazardKind.Perimeter)
            {
                if (rimA == null) rimA = hazard;
                else rimB = hazard;
                continue;
            }
            float margin = hazard.Kind switch
            {
                HazardKind.FinaleCut => FinaleBlade.Reach + 140,
                HazardKind.FinaleClock => FinaleBlade.ClockOuter + 140,
                HazardKind.Seam => CrazelyseonHazard.SeamHalf + 230f,
                HazardKind.MirrorGate or HazardKind.MirrorShade => CrazelyseonHazard.MirrorRange + 220f,
                HazardKind.Spiral => CrazelyseonHazard.SpiralOuter + 100f,
                HazardKind.Resonance => CrazelyseonHazard.ResonanceOuter + 110f,
                HazardKind.Thorn => hazard.Turn + 180,
                HazardKind.Cage => hazard.Radius + 86f,
                HazardKind.ConvergenceKnot => Crazelyseon.ConvergenceStartDistance + 110f,
                HazardKind.SkyfallKnot => Crazelyseon.SkyfallDistance + 110f,
                HazardKind.FinaleInfall => Crazelyseon.FinaleOuterRadius,
                HazardKind.Echo => hazard.FlightAge < 12 ? projectile.velocity.Length() * CrazelyseonHazard.EchoTravel + 48f : 132f,
                _ when hazard.Moving && hazard.FlightAge < 64 => 925f,
                _ => 144f
            };
            if (InView(hazard.DisplayCenter, margin))
                hazards.Add(hazard);
        }

        GraphicsDevice device = Main.instance.GraphicsDevice;
        Prepare(device);
        var batch = Main.spriteBatch;
        if (boss.Attack == Crazelyseon.Move.Death || hazards.Count > 0 || rimA != null || exitA != null || blade != null)
        {
            batch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp, DepthStencilState.None,
                RasterizerState.CullNone, null, Main.GameViewMatrix.TransformationMatrix);
            try
            {
                if (boss.Attack == Crazelyseon.Move.Death) DrawOuterStars(batch, boss);
                if (rimA != null) DrawRim(batch, rimA);
                if (rimB != null) DrawRim(batch, rimB);
                if (exitA != null) DrawBreach(batch, exitA);
                if (exitB != null) DrawBreach(batch, exitB);
                if (blade != null) DrawTimeShear(batch, blade);
                foreach (var h in hazards)
                    if (h.Moving) DrawTrajectory(batch, h);
            }
            finally { batch.End(); }
        }
        Texture previous = device.Textures[1];
        SamplerState sampler = device.SamplerStates[1];
        float time = Main.GlobalTimeWrappedHourly;
        batch.Begin(SpriteSortMode.Immediate, BlendState.AlphaBlend, SamplerState.LinearClamp, DepthStencilState.None,
            RasterizerState.CullNone, null, Main.GameViewMatrix.TransformationMatrix);
        try
        {
            device.Textures[1] = noise;
            device.SamplerStates[1] = SamplerState.LinearWrap;
            DrawImpactWave(batch);
            // Place the broad disk behind the device and trajectory marks.
            DrawSingularity(batch, boss, time, blade != null);
            if (boss.Merging) DrawFinalBreak(batch, boss);
            if (sun != null) DrawBlackSun(batch, sun, time);
            DrawField(batch, boss, time, orrery?.MirrorOpacity ?? 0);
            DrawSpiralMap(batch, hazards, time);
            DrawPhaseCrown(batch, boss, time);
            foreach (CrazelyseonHazard hazard in hazards)
                if (!hazard.Moving) DrawHazard(batch, hazard, time);

            if (boss.ShadeOpacity > .001f) DrawCompanion(batch, boss, time);
            if (boss.SightOpacity > 0f && boss.Sight.LengthSquared() > .5f)
                DrawDashLock(batch, boss, time);

            foreach (CrazelyseonHazard hazard in hazards)
                if (hazard.Moving) DrawHazard(batch, hazard, time);
        }
        finally
        {
            batch.End();
            device.Textures[1] = previous;
            device.SamplerStates[1] = sampler;
        }

        batch.Begin(SpriteSortMode.Immediate, BlendState.AlphaBlend, SamplerState.PointClamp, DepthStencilState.None,
            RasterizerState.CullNone, null, Main.GameViewMatrix.TransformationMatrix);
        try
        {
            matter.CurrentTechnique.Passes[(int)Material.Silhouette].Apply();
            Texture2D sprite = TextureAssets.Npc[boss.Type].Value;
            if (blade != null)
            {
                DrawCutQueue(batch, boss, blade, sprite);
                if (blade.FlightAge >= 0) DrawCutEchoes(batch, blade, sprite);
            }
            foreach (CrazelyseonHazard h in hazards)
                if (h.Kind == HazardKind.MirrorShade && !boss.ShadePresent)
                    DrawMirrorSprite(batch, h, sprite);
            if (boss.ShadeOpacity > .001f) DrawShadeBody(batch, VisualCenter(boss, true), sprite, boss.ShadeOpacity);
            DrawBossSprite(batch, boss, sprite);
        }
        finally { batch.End(); }

        batch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp, DepthStencilState.None,
            RasterizerState.CullNone, null, Main.GameViewMatrix.TransformationMatrix);
        try
        {
            if (boss.ShadeOpacity > .001f) DrawShadeWake(batch, boss);
            DrawCoreEye(batch, boss, time);
            float wakeOpacity = hazards.Count > 64 ? .72f : 1f;
            foreach (CrazelyseonHazard hazard in hazards)
                DrawWake(batch, hazard, wakeOpacity);
            DrawMotes(batch);
            if (blade != null) DrawCutLight(batch, blade);
            DrawDeviceLabels(batch, boss);
        }
        finally { batch.End(); }
    }

    // During the finale only the fixed rails deal damage. Keep the visible
    // body, its companion and both disks on the same contact clock.
    private static Vector2 VisualCenter(Crazelyseon boss, bool shade = false)
    {
        Vector2 at = shade ? boss.ShadeCenter : boss.NPC.Center;
        if (cutting is { FlightTime: >= -10f and <= 10f } cut && cut.Parent == boss &&
            (shade == boss.ShadeCut || FinaleBlade.Count(cut) == 2))
        {
            Vector2 axis = shade && !boss.ShadeCut ? FinaleBlade.Mirror(cut.Axis) : cut.Axis;
            return cut.Projectile.Center + axis * CutDistance(cut.FlightTime);
        }
        if (!boss.Merging) return at;
        float t = MathHelper.Clamp((boss.Tick - Crazelyseon.FinalBreak + 11) / 12f, 0, 1);
        return Vector2.Lerp(at, boss.BreakCenter, t * t * t * t);
    }

    // A single sheet of interleaved streams replaces the concentric curtain
    // and the three tilted outlines that used to cross the playfield.
    private static void Infall(SpriteBatch batch, Vector2 center, float diameter, float time,
        Color color, float opacity, float strength, float angle)
    {
        if (opacity <= .002f || !InView(center, diameter * .5f)) return;
        matter.Parameters["uObserver"].SetValue(new Vector4(Main.LocalPlayer.Center - center,
            diameter * .5f, diameter * .5f));
        Layer(batch, center, new Vector2(diameter), 0, Material.Infall, time,
            color, opacity, strength, angle);
    }

    private void DrawSingularity(SpriteBatch batch, Crazelyseon boss, float time, bool cutting)
    {
        Vector2 center = VisualCenter(boss);
        if (boss.Curtain > .001f)
        {
            bool finale = boss.Attack == Crazelyseon.Move.Death;
            float amount = boss.Curtain;
            float power = Math.Max(amount, boss.ChargeGlow);
            float opacity = amount * (cutting ? .14f : finale ? .29f : .80f) * (1 - (orrery?.MirrorOpacity ?? 0));
            Vector2 focus = boss.Collapsing && !boss.Merging ? boss.ConvergenceAnchor : center;
            Infall(batch, focus, finale ? 1820 : 1480, time, Color.Lerp(Ice, Iris, .38f),
                opacity, power, .52f * (boss.Phase - 1) + .27f * power);
        }
        float surge = Math.Max(Math.Max(boss.ChargeGlow, boss.DashGlow), boss.Curtain);
        float body = Math.Max(boss.Disk, surge * .88f) * boss.FoldVisibility;
        if (boss.Merging)
            body *= Crazelyseon.Smooth((Crazelyseon.FinalBreak + 1 - boss.Tick) / 2.6f);
        if (body > 0)
        {
            float rotation = boss.NPC.rotation * .35f;
            float span = ((boss.Merging ? 790 : 342) + surge * 176) * Crazelyseon.Smooth(body) + 48;
            disk.Parameters["globalTime"].SetValue(time);
            disk.Parameters["energy"].SetValue(surge);
            disk.Parameters["burst"].SetValue(BurstStrength);
            disk.Parameters["observer"].SetValue((Main.LocalPlayer.Center - center).RotatedBy(-rotation));
            disk.Parameters["halfSpan"].SetValue(span * .5f);
            disk.Parameters["tilt"].SetValue(boss.NPC.rotation * .54f + .11f * MathF.Sin(time * .85f));
            disk.CurrentTechnique.Passes[0].Apply();
            DrawQuad(batch, center, new Vector2(span), rotation,
                Color.White * (body * (.74f + .21f * surge)));
        }
    }

    private static float BossOpacity(Crazelyseon boss) => boss.Attack switch
    {
        Crazelyseon.Move.Arrival => Crazelyseon.Smooth(boss.Tick / 52f),
        Crazelyseon.Move.Death => Crazelyseon.Smooth((Crazelyseon.FinalBreak + 1 - boss.Tick) / 10f),
        _ => boss.FoldVisibility
    };

    private static float AttackPulse(Crazelyseon boss)
    {
        float energy = Math.Max(boss.ChargeGlow, Math.Max(boss.DashGlow, boss.SightOpacity * .72f));
        return MathHelper.Clamp(energy, 0f, 1f) * (.76f + .24f * MathF.Cos(boss.Tick * .34f));
    }

    private static void DrawBossSprite(SpriteBatch batch, Crazelyseon boss, Texture2D sprite)
    {
        float opacity = BossOpacity(boss);
        if (opacity <= .002f) return;
        // The bright eye is the pivot so the contact hitbox remains centered on it.
        Vector2 eye = sprite.Size() * new Vector2(104f / 204f, 138f / 218f);
        Vector2 at = VisualCenter(boss) - Main.screenPosition;
        float scale = boss.NPC.width * 1.46f / sprite.Width;
        float attack = AttackPulse(boss);
        Texture2D outline = ContourMask.Mask(sprite);
        Color rim = Color.Lerp(BlueRim, Ice, attack * .74f);
        batch.Draw(outline, at, null, rim * (opacity * (.52f + attack * .44f)), boss.NPC.rotation,
            eye + new Vector2(ContourMask.Pad), scale, SpriteEffects.None, 0f);
        batch.Draw(sprite, at, null, Color.White * opacity, boss.NPC.rotation,
            eye, scale, SpriteEffects.None, 0f);
    }

    private static void DrawCoreEye(SpriteBatch batch, Crazelyseon boss, float time)
    {
        Vector2 eye = VisualCenter(boss);
        if (!InView(eye, 275f)) return; // Within the screen-edge flare reach, even if the body is offscreen.
        float opacity = BossOpacity(boss);
        if (opacity <= .002f) return;
        float energy = AttackPulse(boss);
        Color radiance = Ice with { A = 0 };
        Color glint = new(208, 202, 255, 0);
        // Two staggered expanding glows and a slowly rotating thin diffraction pair.
        float phase = time * (1.55f + .65f * energy);
        for (int i = 0; i < 2; i++)
        {
            float wave = (phase + i * .5f) % 1f;
            DrawBloom(batch, eye, new Vector2(34f + wave * (104f + 35f * energy)), 0f,
                radiance * (opacity * (1f - wave) * (.16f + .21f * energy)));
        }
        float rotation = time * .75f + boss.NPC.rotation;
        DrawBloom(batch, eye, new Vector2(186f + energy * 295f, 8f), rotation,
            radiance * (opacity * (.34f + .43f * energy)));
        DrawBloom(batch, eye, new Vector2(100f + energy * 106f, 6f), rotation + MathHelper.PiOver2,
            glint * (opacity * (.21f + .32f * energy)));
        DrawBloom(batch, eye, new Vector2(36f + energy * 8f), 0f, glint * (opacity * .77f));
    }

    private static void DrawHazard(SpriteBatch batch, CrazelyseonHazard h, float time)
    {
        if (h.Kind is HazardKind.FinaleCut or HazardKind.FinaleClock)
        {
            DrawFinaleBlade(batch, h, time);
            return;
        }
        if (h.Kind is HazardKind.Nursery or HazardKind.Thorn)
        {
            DrawGarden(batch, h, time);
            return;
        }
        if (h.IsRitualHazard)
        {
            DrawRitualHazard(batch, h, time);
            return;
        }
        Vector2 pos = h.DisplayCenter;
        Vector2 velocity = h.Projectile.velocity;
        Color tint = Hue(h.Kind);
        switch (h.Kind)
        {
            case HazardKind.Cage:
                float radius = h.Radius;
                Layer(batch, pos, new Vector2(2f * (radius + 69f)), 0, Material.Ring, time, tint, h.Fade,
                    radius / (radius + 69f), h.Gate, h.GateHalf, h.Live ? 1 : 0);
                return;
            case HazardKind.SkyfallKnot:
                if (h.Parent is { } skyfall)
                {
                    Vector2 route = h.SkyfallRouteStart(skyfall);
                    Guide(batch, route, Vector2.UnitY, Crazelyseon.SkyfallDistance,
                        (CrazelyseonHazard.KnotRadius + 15f) * 2f, time, ArcBlue,
                        (.52f + .38f * Crazelyseon.Smooth(h.Age / (float)Crazelyseon.SkyfallWarning)) *
                        GuideStrength(h.SampleTime - Crazelyseon.SkyfallWarning, Crazelyseon.SkyfallTravel));
                }
                goto case HazardKind.Knot;
            case HazardKind.ConvergenceKnot:
                if (h.Parent is { } conductor)
                {
                    Vector2 route = h.ConvergenceRouteStart(conductor);
                    Vector2 direction = h.ConvergenceAxis * -h.ConvergenceSide;
                    Guide(batch, route, direction, Crazelyseon.ConvergenceStartDistance - Crazelyseon.ConvergenceStopDistance,
                        CrazelyseonHazard.KnotRadius * 2f, time, ArcBlue, h.Fade * .74f *
                        GuideStrength(h.SampleTime - Crazelyseon.ConvergenceWarning, Crazelyseon.ConvergenceTravel));
                }
                goto case HazardKind.Knot;
            case HazardKind.Knot:
                Infall(batch, pos, 254f, time, ArcBlue, h.Fade * (h.Live ? .74f : .39f),
                    h.Live ? 1f : .25f, h.Projectile.identity * 1.3f);
                Layer(batch, pos, new Vector2(CrazelyseonHazard.KnotRadius * 4.65f), 0, Material.Knot, time, tint, h.Fade, live: h.Live ? 1 : 0);
                return;
            case HazardKind.Mine:
                tint = BurstTone(tint, h.FlightTime, 9f);
                float opacity = h.FlightAge < 0 ? Crazelyseon.Smooth(h.Age / 20f) * .78f : Crazelyseon.Smooth((32 - h.FlightAge) / 25f);
                const float halfWidth = CrazelyseonHazard.MineRadius + 21f;
                Layer(batch, pos, new Vector2(2 * halfWidth), 0, Material.Ring, time, tint, opacity,
                    CrazelyseonHazard.MineRadius / halfWidth, live: h.Live ? 1 : .12f);
                if (h.FlightAge >= 0)
                {
                    Layer(batch, pos, new Vector2(150f), time * .4f, Material.Orb, time, tint, opacity * .57f);
                    if (h.Parent?.Attack == Crazelyseon.Move.Death)
                        Rupture(batch, pos, h.Projectile.identity * 2.4f, 161, 1, h.FlightTime / 14,
                            Violet, .86f, h.Projectile.identity, true);
                }
                return;
            case HazardKind.Rift:
                float charge = Crazelyseon.Smooth((h.FlightAge + 17f) / 17f) * Crazelyseon.Smooth((20f - h.FlightAge) / 9f);
                Layer(batch, pos, new Vector2(67f + charge * 18f, 119f), velocity.ToRotation(), Material.Rift,
                    time, tint, h.Fade * .91f, live: charge);
                if (h.FlightAge < 0)
                    Guide(batch, pos, velocity.SafeNormalize(Vector2.UnitX), 115f, 28f, time, tint, h.Fade * (.27f + charge * .30f));
                return;
        }

        bool waiting = h.FlightAge < 0;
        Vector2 axis = velocity.SafeNormalize(Vector2.UnitX);
        if (h.Kind == HazardKind.FinaleInfall && h.FlightAge >= Crazelyseon.FinaleTravel)
        {
            // The star breaks tangentially at the lip of the refuge, after
            // its damage ends. Leave the open sectors and the center dark.
            Rupture(batch, pos, axis.ToRotation() + MathHelper.PiOver2, 128, .45f,
                (h.FlightTime - Crazelyseon.FinaleTravel) / 13f, Iris, .77f, h.Projectile.identity);
        }
        // Give the route the first few frames on its own.
        if (waiting && h.SampleTime < Math.Min(6f, h.Parameter * .4f)) return;
        (Vector2 size, Material material) = ShotShape(h.Kind);
        float brightness = waiting ? h.Fade * .65f : h.Live ? 1f : h.Fade * .62f;
        if (h.Kind != HazardKind.Echo) size *= 1.16f;
        if (h.Kind == HazardKind.Echo && !waiting)
            brightness *= Crazelyseon.Smooth((h.Lifetime - h.Age) / 9f);
        if (waiting)
            size *= .62f + .22f * Crazelyseon.Smooth((h.FlightAge + 14f) / 14f);
        else if (h.Kind == HazardKind.Echo)
            pos -= axis * 17f;
        // Stay dark in the center: increase the existing luminous shader edge first,
        // then add a narrow, faint glow near the head in the shared linear pass.
        Color luminousTint = h.Live ? Color.Lerp(tint, Color.White, Main.dayTime ? .09f : .16f) : tint;
        Layer(batch, pos, size, axis.ToRotation(), material, time, luminousTint, brightness,
            angle: (h.Projectile.identity % 23) * .09f, live: h.Live ? 1 : 0);
    }

    private static (Vector2 Size, Material Material) ShotShape(HazardKind kind) => kind switch
    {
        HazardKind.FinaleInfall => (new Vector2(54f, 34f), Material.Shard),
        HazardKind.Wavelet => (new Vector2(50f, 43f), Material.Crescent),
        HazardKind.Crescent => (new Vector2(53f, 54f), Material.Crescent),
        HazardKind.Boomerang => (new Vector2(61f, 39f), Material.Crescent),
        HazardKind.Satellite => (new Vector2(50f, 50f), Material.Orb),
        HazardKind.Seed => (new Vector2(43f, 43f), Material.Orb),
        HazardKind.Echo => (new Vector2(122f, 66f), Material.Echo),
        _ => (new Vector2(56f, 36f), Material.Shard)
    };

    private static Color Hue(HazardKind kind) => kind switch
    {
        HazardKind.Wavelet or HazardKind.Crescent => Ice,
        HazardKind.FinaleInfall => ArcBlue,
        HazardKind.Seed or HazardKind.Boomerang or HazardKind.Mine => Violet,
        HazardKind.Rift or HazardKind.Echo => Ice,
        _ => Lilac
    };

    private static void Guide(SpriteBatch batch, Vector2 start, Vector2 axis, float reach, float width, float time, Color color, float opacity)
    {
        if (reach < 1) return;
        Layer(batch, start + axis * (reach * .5f), new Vector2(reach, width), axis.ToRotation(), Material.Warning, time, color, opacity);
    }

    private static void Layer(SpriteBatch batch, Vector2 center, Vector2 size, float rotation, Material material, float time,
        Color color, float opacity, float radius = 0f, float angle = 0f, float gap = 0f, float live = 1f)
    {
        if (opacity <= .002f) return;
        var p = matter.Parameters;
        if (material is Material.Ring or Material.SpiralMap or Material.Warning or Material.DeviceGuide)
            p["uHalfSpan"].SetValue(size.X * .5f);
        if (material is Material.Fracture or Material.Cut)
        {
            // Feather the material past both endpoints. The collision segment
            // stays in place and is still visible across its entire length.
            float pad = MathF.Min(size.X * .115f, 185f);
            size.X += pad * 2;
            p["uFeather"].SetValue(2 * pad / MathF.Max(size.X, 1));
        }
        p["uTime"].SetValue(time);
        p["uColor"].SetValue(color.ToVector3());
        p["uOpacity"].SetValue(opacity);
        p["uRadius"].SetValue(radius);
        p["uAngle"].SetValue(angle);
        p["uGap"].SetValue(gap);
        p["uLive"].SetValue(live);
        matter.CurrentTechnique.Passes[(int)material].Apply();
        DrawQuad(batch, center, size, rotation, Color.White);
    }

    private static void DrawQuad(SpriteBatch batch, Vector2 world, Vector2 size, float rotation, Color color) =>
        batch.Draw(blank, world - Main.screenPosition, null, color, rotation, Vector2.One, size / 2f, SpriteEffects.None, 0);

    private static bool InView(Vector2 world, float margin)
    {
        Vector2 screen = world - Main.screenPosition;
        return screen.X >= -margin && screen.X <= Main.screenWidth + margin &&
            screen.Y >= -margin && screen.Y <= Main.screenHeight + margin;
    }

    private static void DrawWake(SpriteBatch batch, CrazelyseonHazard h, float opacity)
    {
        if (h.IsRitualHazard)
        {
            DrawRitualWake(batch, h);
            return;
        }
        if (!h.Moving) return;
        Projectile p = h.Projectile;
        Color tint = Hue(h.Kind);
        if (h.FlightAge < 0) return;
        if (h.Live)
        {
            Vector2 axis = p.velocity.SafeNormalize(Vector2.UnitX);
            Vector2 tip = h.DisplayCenter + axis * (h.Kind == HazardKind.Echo ? 9f : 3f);
            float light = Main.dayTime ? .25f : .45f;
            DrawBloom(batch, tip, new Vector2(27f, 10f), axis.ToRotation(),
                (Color.Lerp(tint, Color.White, .32f) with { A = 0 }) * (light * opacity));
        }
        if (h.FlightAge < 2) return;
        int stride = h.Kind == HazardKind.Echo ? 1 : 2;
        float fade = h.Live ? 1f : h.Fade * .5f;
        for (int i = 5; i >= 1; i--)
        {
            float offset = i * stride / (2 * h.StepTime);
            int index = (int)offset;
            if (h.FlightAge < i * stride || index < 1 || index + 1 >= p.oldPos.Length || p.oldPos[index + 1] == Vector2.Zero) continue;
            Vector2 center = Vector2.Lerp(p.oldPos[index], p.oldPos[index + 1], offset - index) + p.Size * .5f;
            float retention = 1 - i * .15f;
            float size = 17f + 17f * retention;
            float brightness = opacity * fade * retention;
            Vector2 motion = p.oldPos[index - 1] - p.oldPos[index];
            DrawBloom(batch, center, new Vector2(size * 1.37f, size), motion.ToRotation(), Ion * (brightness * .55f));
            DrawBloom(batch, center, new Vector2(size * 1.25f, size * .52f), motion.ToRotation(),
                (tint with { A = 0 }) * (brightness * .29f));
        }
    }

    private static float GuideStrength(float flight, float duration) =>
        1f - Crazelyseon.Smooth((flight / duration - .20f) / .16f);

    // Draw the route under the shots. Overlapping ends keep it continuous
    // even on a tight turn. No gaps or traveling dashes.
    private static void TraceSegment(SpriteBatch batch, Vector2 a, Vector2 b, Color tint, float strength)
    {
        Vector2 diff = b - a;
        float length = diff.Length();
        if (length < .1f || strength <= .001f) return;
        Vector2 center = (a + b) * .5f;
        float angle = diff.ToRotation();
        DrawQuad(batch, center, new Vector2(length + 1, 4.5f), angle, (tint with { A = 0 }) * (.26f * strength));
        DrawQuad(batch, center, new Vector2(length + .6f, 1.65f), angle,
            (Color.Lerp(tint, Color.White, .56f) with { A = 0 }) * strength);
    }

    private static void DrawTrajectory(SpriteBatch batch, CrazelyseonHazard h)
    {
        float duration = h.Kind switch
        {
            HazardKind.Echo => CrazelyseonHazard.EchoTravel,
            HazardKind.FinaleInfall => Crazelyseon.FinaleTravel,
            HazardKind.Seed => 72,
            _ => h.Lifetime - h.Parameter - 16
        };
        float opacity = GuideStrength(h.FlightTime, duration) * Crazelyseon.Smooth((h.SampleTime + 1) / 6f);
        if (opacity <= .001f) return;
        Vector2 start = h.Projectile.Center;
        Vector2 velocity = h.Projectile.velocity;
        Color tint = Hue(h.Kind);
        if (h.Kind == HazardKind.FinaleInfall)
        {
            if (h.Parent is { } boss)
                TraceSegment(batch, start, boss.ConvergenceAnchor - h.Axis * Crazelyseon.FinaleInnerRadius, tint, opacity * .75f);
            return;
        }
        float step = h.StepTime;
        float t = h.FlightTime < 0 ? 0 : h.FlightTime + step;
        float dt = h.FlightTime < 0 ? (MathF.Ceiling(h.Parameter / step) + 1) * step - h.Parameter : step;
        bool echo = h.Kind == HazardKind.Echo;
        int pieces = echo ? 1 : 16;
        Vector2 pos = start;
        float begin = t, end = Math.Min(duration, t + 48);
        for (int i = 1; i <= pieces; i++)
        {
            float until = MathHelper.Lerp(begin, end, i / (float)pieces);
            while (t < until)
            {
                pos += h.FlightStep(ref velocity, t, dt);
                t += dt;
                dt = step;
            }
            float fade = echo ? .88f : .64f * (1 - Crazelyseon.Smooth((i - 10f) / 7f));
            TraceSegment(batch, start, pos, tint, opacity * fade);
            start = pos;
        }
    }

    private struct Mote
    {
        internal Vector2 Center, Velocity;
        internal Vector2? Sink;
        internal Color Hue;
        internal float Size;
        internal int Age, Lifetime;
        internal bool Dark;
    }

    private const int MoteCapacity = 384;
    private static readonly List<Mote> motes = new(MoteCapacity);
    private static ulong moteTick;
    private static int emittedThisTick;

    internal static void EmitMotes(CrazelyseonHazard h)
    {
        Vector2 center = h.DisplayCenter;
        if (Main.gameMenu || !InView(center, h.Kind == HazardKind.Cage ? h.Radius + 86f : 128f)) return;
        int run = h.FlightAge;
        Color tone = Hue(h.Kind);
        if (h.Kind == HazardKind.Nursery)
        {
            if (run >= 88 || (run != 0 && h.Age % 3 != 0)) return;
            for (int i = 0; i < (run == 0 ? 10 : 1); i++)
            {
                Vector2 petal = (h.Age * 1.31f * h.Turn + i * .62832f).ToRotationVector2();
                Vector2 spin = new(-petal.Y, petal.X);
                AddMote(center + petal * (run < 0 ? 79 : 45),
                    spin * h.Turn * 1.7f + petal * (run < 0 ? -2.5f : run == 0 ? 4 : 1),
                    run == 0 ? 16 : 9, 19, run < 0 ? Lilac : Iris, i % 3 == 1);
            }
        }
        else if (run == 0 && h.Kind is HazardKind.Mine or HazardKind.Rift)
        {
            Vector2 axis = h.Projectile.velocity.SafeNormalize(Vector2.UnitX);
            if (h.Kind == HazardKind.Mine && h.Parent?.Attack == Crazelyseon.Move.Death)
                StrikeDust(center, axis, 6, Violet, 0);
            for (int i = 0; i < 10; i++)
            {
                Vector2 v = Main.rand.NextVector2Unit() * Main.rand.NextFloat(2f, 5.6f);
                if (h.Kind == HazardKind.Rift) v += axis * 2.4f;
                AddMote(center, v, i % 3 == 0 ? 19f : 6f, 19 + i % 5, tone, i % 3 == 0);
            }
        }
        else if (h.Kind is HazardKind.Cage or HazardKind.Knot or HazardKind.ConvergenceKnot or HazardKind.SkyfallKnot)
        {
            if (!h.Live || h.Age % 3 != 0) return;
            float angle = Main.rand.NextFloat(MathHelper.TwoPi);
            if (h.Kind == HazardKind.Cage && h.SafeAngle(angle)) return;
            float radius = h.Kind == HazardKind.Cage ? h.Radius : CrazelyseonHazard.KnotRadius;
            Vector2 radial = angle.ToRotationVector2();
            Vector2 tangent = radial.RotatedBy(MathHelper.PiOver2);
            Vector2 edge = center + radial * radius;
            AddMote(edge, tangent * 2.4f + radial * .38f, 16f, 23, tone, true);
            AddMote(edge, tangent * 3.8f, 6f, 15, tone, false);
            if (h.Kind is HazardKind.Knot or HazardKind.ConvergenceKnot or HazardKind.SkyfallKnot)
            {
                // Reuse the shared per-tick and global particle budget.
                AddMote(center + radial * (radius * 1.55f), tangent * 4.3f - radial * 1.7f,
                    8.5f, 24, ArcBlue, false);
                if (h.Age % 6 == 0)
                    AddMote(center + radial * (radius * 2.02f), tangent * 2.8f - radial * 2.1f,
                        5.5f, 19, Iris, false);
            }
        }
        else if (h.Moving && (h.Live || (h.Kind == HazardKind.Satellite && run < 0)))
        {
            int cue = h.Age + h.Projectile.identity;
            if (cue % 7 != 0) return;
            Vector2 v = h.Projectile.velocity;
            Vector2 jitter = Main.rand.NextVector2Circular(6f, 6f);
            bool dark = cue % 2 == 0;
            AddMote(center + jitter, -v * (dark ? .12f : .045f) + jitter * .20f,
                dark ? 14f : 5.5f, dark ? 17 : 13, tone, dark);
        }
    }

    internal static void EmitFinaleInfall(Vector2 center, int tick, float effect)
    {
        if (effect < .05f || tick % 2 != 0 || !InView(center, Crazelyseon.FinaleOuterRadius + 72f)) return;
        for (int i = 0; i < 7; i++)
        {
            Vector2 radial = Main.rand.NextVector2Unit();
            float radius = Main.rand.NextFloat(Crazelyseon.FinaleInnerRadius, Crazelyseon.FinaleOuterRadius);
            // Broad streaks curl inward. The straight blue spokes remain the damage cue.
            AddMote(center + radial * radius, -radial * 9f, (i % 3 == 0 ? 10f : 5f) * effect, 66,
                i % 3 == 0 ? Ice : Lilac, false, sink: center);
        }
    }

    private static void AddMote(Vector2 center, Vector2 velocity, float size, int life, Color hue, bool dark, Vector2? sink = null)
    {
        if (moteTick != Main.GameUpdateCount)
        {
            moteTick = Main.GameUpdateCount;
            emittedThisTick = 0;
        }
        if (emittedThisTick >= 28 || motes.Count >= MoteCapacity) return;
        emittedThisTick++;
        motes.Add(new Mote { Center = center, Velocity = velocity, Size = size, Lifetime = life, Hue = hue, Dark = dark, Sink = sink });
    }

    private static void UpdateMotes()
    {
        for (int i = motes.Count - 1; i >= 0; i--)
        {
            Mote mote = motes[i];
            if (++mote.Age >= mote.Lifetime || mote.Sink is { } sink && Vector2.DistanceSquared(mote.Center, sink) < 22f * 22f)
            {
                motes[i] = motes[^1];
                motes.RemoveAt(motes.Count - 1);
                continue;
            }
            if (mote.Sink is { } focus)
            {
                Vector2 toCenter = focus - mote.Center;
                float distance = toCenter.Length();
                Vector2 inward = toCenter / distance;
                Vector2 tangent = new(-inward.Y, inward.X);
                float speed = Math.Min(distance, 9f + .55f * mote.Age);
                float turn = Math.Min(distance * .10f, 4f + .26f * mote.Age);
                mote.Velocity = inward * speed + tangent * turn;
            }
            mote.Center += mote.Velocity;
            if (!mote.Sink.HasValue) mote.Velocity *= .92f;
            motes[i] = mote;
        }
    }

    private static void DrawMotes(SpriteBatch batch)
    {
        foreach (Mote mote in motes)
        {
            float fade = 1f - mote.Age / (float)mote.Lifetime;
            float rotation = mote.Velocity.ToRotation();
            if (mote.Sink is { } focus)
            {
                // Fade before the core, and stretch the tail behind the actual sample.
                float alpha = Crazelyseon.Smooth(mote.Age / 6f) *
                    Crazelyseon.Smooth((Vector2.Distance(focus, mote.Center) - 45f) / 205f);
                float length = mote.Velocity.Length();
                Vector2 size = new(length * 2.55f, mote.Size);
                Vector2 trail = mote.Center - mote.Velocity * .76f;
                DrawBloom(batch, trail, size * 1.5f, rotation, Ion * (alpha * .52f));
                DrawBloom(batch, trail, size, rotation, (mote.Hue with { A = 0 }) * (alpha * .44f));
            }
            else if (mote.Dark)
            {
                float size = mote.Size * (1.25f - fade * .25f);
                DrawBloom(batch, mote.Center, new Vector2(size * 1.55f, size), rotation, Ion * (fade * .75f));
                DrawBloom(batch, mote.Center, new Vector2(size), rotation, (mote.Hue with { A = 0 }) * (fade * .18f));
            }
            else
            {
                Vector2 size = new Vector2(2.06f, 1f) * (mote.Size * (.55f + fade * .45f));
                DrawBloom(batch, mote.Center, size * 1.7f, rotation, (mote.Hue with { A = 0 }) * (fade * .49f));
                DrawBloom(batch, mote.Center, size * .65f, rotation, (Color.Lerp(mote.Hue, Color.White, .38f) with { A = 0 }) * (fade * .81f));
            }
        }
    }

    private static void DrawBloom(SpriteBatch batch, Vector2 position, Vector2 size, float rotation, Color color) =>
        batch.Draw(bloom, position - Main.screenPosition, null, color, rotation, bloom.Size() * .5f, size / bloom.Size(), SpriteEffects.None, 0);
}
